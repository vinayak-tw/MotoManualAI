namespace MotoManualAI.Services;

public sealed class ManualHasNoExtractableTextException : Exception
{
    public ManualHasNoExtractableTextException(string message) : base(message)
    {
    }
}
