namespace MotoManualAI.Services;

public sealed class ChromaServiceException : Exception
{
    public ChromaServiceException(string message) : base(message)
    {
    }

    public ChromaServiceException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
