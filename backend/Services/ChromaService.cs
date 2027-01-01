using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MotoManualAI.Models;

namespace MotoManualAI.Services;

public sealed class ChromaService(
    HttpClient httpClient,
    IConfiguration configuration) : IChromaService
{
    private readonly string _tenant = configuration["Chroma:Tenant"] ?? "default_tenant";
    private readonly string _database = configuration["Chroma:Database"] ?? "default_database";
    private readonly int _topK = configuration.GetValue("Chroma:TopK", 3);

    public string CollectionName { get; } =
        configuration["Chroma:CollectionName"] ?? "moto_manual_chunks";

    public async Task UpsertAsync(
        IReadOnlyList<ManualChunkResponse> chunks,
        IReadOnlyList<float[]> embeddings,
        CancellationToken cancellationToken)
    {
        if (chunks.Count == 0 || chunks.Count != embeddings.Count)
        {
            throw new ArgumentException(
                "Each manual chunk must have exactly one embedding.",
                nameof(embeddings));
        }

        if (embeddings.Any(embedding => embedding.Length != embeddings[0].Length))
        {
            throw new ArgumentException("All embeddings must have the same number of dimensions.");
        }

        var collectionId = await GetOrCreateCollectionIdAsync(cancellationToken);
        var metadata = chunks
            .Select(chunk => (IReadOnlyDictionary<string, object>)new Dictionary<string, object>
            {
                ["bike"] = chunk.Bike,
                ["model"] = chunk.Model,
                ["manual"] = chunk.Manual,
                ["page"] = chunk.Page,
            })
            .ToArray();

        var request = new UpsertRequest(
            chunks.Select(chunk => chunk.Id).ToArray(),
            embeddings,
            chunks.Select(chunk => chunk.Text).ToArray(),
            metadata);

        using var response = await PostAsync(
            $"{CollectionPath}/{Uri.EscapeDataString(collectionId)}/upsert",
            request,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task<IReadOnlyList<ManualSearchResult>> QueryAsync(
        float[] queryEmbedding,
        string bike,
        string model,
        CancellationToken cancellationToken)
    {
        if (_topK <= 0)
        {
            throw new InvalidOperationException("Chroma:TopK must be greater than zero.");
        }

        var collectionId = await GetOrCreateCollectionIdAsync(cancellationToken);
        var where = new Dictionary<string, object>
        {
            ["$and"] = new object[]
            {
                new Dictionary<string, string> { ["bike"] = bike },
                new Dictionary<string, string> { ["model"] = model },
            },
        };
        var request = new QueryRequest(
            [queryEmbedding],
            _topK,
            where,
            ["documents", "metadatas", "distances"]);

        using var response = await PostAsync(
            $"{CollectionPath}/{Uri.EscapeDataString(collectionId)}/query",
            request,
            cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var result = await response.Content.ReadFromJsonAsync<QueryResponse>(cancellationToken);
        return ParseResults(result);
    }

    private string CollectionPath =>
        $"api/v2/tenants/{Uri.EscapeDataString(_tenant)}/databases/" +
        $"{Uri.EscapeDataString(_database)}/collections";

    private async Task<string> GetOrCreateCollectionIdAsync(CancellationToken cancellationToken)
    {
        var request = new CreateCollectionRequest(
            CollectionName,
            true,
            new Dictionary<string, string> { ["hnsw:space"] = "cosine" });

        using var response = await PostAsync(CollectionPath, request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var collection = await response.Content.ReadFromJsonAsync<CollectionResponse>(
            cancellationToken);
        if (string.IsNullOrWhiteSpace(collection?.Id))
        {
            throw new ChromaServiceException("ChromaDB did not return a collection ID.");
        }

        return collection.Id;
    }

    private async Task<HttpResponseMessage> PostAsync<TRequest>(
        string path,
        TRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient.PostAsJsonAsync(path, request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new ChromaServiceException(
                $"Could not reach ChromaDB at {httpClient.BaseAddress}. " +
                "Start the Docker engine and ChromaDB container, then retry.",
                exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ChromaServiceException(
                "ChromaDB did not finish the request before the timeout.",
                exception);
        }
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var details = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new ChromaServiceException(
            $"ChromaDB returned HTTP {(int)response.StatusCode}: {details}");
    }

    private static IReadOnlyList<ManualSearchResult> ParseResults(QueryResponse? response)
    {
        var ids = response?.Ids?.FirstOrDefault() ?? [];
        var documents = response?.Documents?.FirstOrDefault() ?? [];
        var metadatas = response?.Metadatas?.FirstOrDefault() ?? [];
        var distances = response?.Distances?.FirstOrDefault() ?? [];

        if (ids.Length != documents.Length ||
            ids.Length != metadatas.Length ||
            ids.Length != distances.Length)
        {
            throw new ChromaServiceException(
                "ChromaDB returned mismatched IDs, documents, metadata, or distances.");
        }

        var results = new List<ManualSearchResult>(ids.Length);
        for (var index = 0; index < ids.Length; index++)
        {
            var metadata = metadatas[index]
                ?? throw new ChromaServiceException("A ChromaDB result is missing its metadata.");
            var document = documents[index]
                ?? throw new ChromaServiceException("A ChromaDB result is missing its document text.");
            var distance = distances[index]
                ?? throw new ChromaServiceException("A ChromaDB result is missing its distance.");

            results.Add(new ManualSearchResult(
                ids[index],
                GetRequiredString(metadata, "manual"),
                GetRequiredInt32(metadata, "page"),
                document,
                distance));
        }

        return results;
    }

    private static string GetRequiredString(
        IReadOnlyDictionary<string, JsonElement> metadata,
        string propertyName)
    {
        if (!metadata.TryGetValue(propertyName, out var value) ||
            value.ValueKind != JsonValueKind.String ||
            value.GetString() is not { } stringValue)
        {
            throw new ChromaServiceException(
                $"A ChromaDB result is missing string metadata '{propertyName}'.");
        }

        return stringValue;
    }

    private static int GetRequiredInt32(
        IReadOnlyDictionary<string, JsonElement> metadata,
        string propertyName)
    {
        if (!metadata.TryGetValue(propertyName, out var value) ||
            !value.TryGetInt32(out var intValue))
        {
            throw new ChromaServiceException(
                $"A ChromaDB result is missing integer metadata '{propertyName}'.");
        }

        return intValue;
    }

    private sealed record CreateCollectionRequest(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("get_or_create")] bool GetOrCreate,
        [property: JsonPropertyName("metadata")] IReadOnlyDictionary<string, string> Metadata);

    private sealed record CollectionResponse(
        [property: JsonPropertyName("id")] string? Id);

    private sealed record UpsertRequest(
        [property: JsonPropertyName("ids")] IReadOnlyList<string> Ids,
        [property: JsonPropertyName("embeddings")] IReadOnlyList<float[]> Embeddings,
        [property: JsonPropertyName("documents")] IReadOnlyList<string> Documents,
        [property: JsonPropertyName("metadatas")] IReadOnlyList<IReadOnlyDictionary<string, object>> Metadatas);

    private sealed record QueryRequest(
        [property: JsonPropertyName("query_embeddings")] IReadOnlyList<float[]> QueryEmbeddings,
        [property: JsonPropertyName("n_results")] int NResults,
        [property: JsonPropertyName("where")] IReadOnlyDictionary<string, object> Where,
        [property: JsonPropertyName("include")] IReadOnlyList<string> Include);

    private sealed record QueryResponse(
        [property: JsonPropertyName("ids")] string[][]? Ids,
        [property: JsonPropertyName("distances")] float?[][]? Distances,
        [property: JsonPropertyName("documents")] string?[][]? Documents,
        [property: JsonPropertyName("metadatas")] Dictionary<string, JsonElement>?[][]? Metadatas);
}
