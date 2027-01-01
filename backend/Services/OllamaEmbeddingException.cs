namespace MotoManualAI.Services;

public sealed class OllamaEmbeddingException : Exception
{
    public OllamaEmbeddingException(string message) : base(message)
    {
    }

    public OllamaEmbeddingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
