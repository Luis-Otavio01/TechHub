namespace AgroVisionHub.Services.Email;

public sealed class EmailNotConfiguredException : InvalidOperationException
{
    public EmailNotConfiguredException(string message) : base(message)
    {
    }

    public EmailNotConfiguredException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
