using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace AgroVisionHub.Services.Email;

public sealed class SmtpEmailService(IOptions<EmailSettings> settings) : IEmailService
{
    private readonly EmailSettings _settings = settings.Value;

    public async Task SendAsync(string recipient, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(_settings.Host)
            || string.IsNullOrWhiteSpace(_settings.FromAddress))
        {
            throw new EmailNotConfiguredException(
                "Configure Email:Smtp:Host e Email:Smtp:FromAddress para habilitar o envio.");
        }

        if (_settings.Port is < 1 or > 65535)
        {
            throw new EmailNotConfiguredException("A porta SMTP configurada é inválida.");
        }

        if (!_settings.EnableSsl)
        {
            throw new EmailNotConfiguredException(
                "O SMTP deve usar TLS para proteger as mensagens e as credenciais.");
        }

        if (string.IsNullOrWhiteSpace(_settings.Username)
            != string.IsNullOrWhiteSpace(_settings.Password))
        {
            throw new EmailNotConfiguredException(
                "Configure usuário e senha SMTP juntos, ou deixe ambos vazios.");
        }

        MailAddress fromAddress;
        MailAddress toAddress;
        try
        {
            fromAddress = new MailAddress(_settings.FromAddress, _settings.FromName);
            toAddress = new MailAddress(recipient);
        }
        catch (FormatException exception)
        {
            throw new EmailNotConfiguredException(
                "O endereço de remetente ou destinatário configurado é inválido.",
                exception);
        }

        using var message = new MailMessage
        {
            From = fromAddress,
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(toAddress);

        using var client = new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = _settings.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false
        };

        if (!string.IsNullOrWhiteSpace(_settings.Username))
        {
            client.Credentials = new NetworkCredential(_settings.Username, _settings.Password);
        }

        await client.SendMailAsync(message);
    }
}
