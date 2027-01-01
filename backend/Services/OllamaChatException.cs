namespace MotoManualAI.Services;

public sealed class OllamaChatException : Exception
{
    public OllamaChatException(string message) : base(message)
    {
    }

    public OllamaChatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
