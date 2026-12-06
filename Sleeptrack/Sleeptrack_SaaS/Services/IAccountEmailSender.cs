namespace Sleeptrack_SaaS.Services;

public interface IAccountEmailSender
{
    Task SendAsync(string email, string subject, string link);
    Task SendCodeAsync(string email, string subject, string code);
    Task SendNoticeAsync(string email, string subject, string htmlBody);
}

/// <summary>Development-only mail sink: links are written to the application log.</summary>
public sealed class DevelopmentAccountEmailSender(ILogger<DevelopmentAccountEmailSender> logger)
    : IAccountEmailSender
{
    public Task SendAsync(string email, string subject, string link)
    {
        logger.LogInformation("Development email for {Email}: {Subject}. Link: {Link}", email, subject, link);
        return Task.CompletedTask;
    }

    public Task SendCodeAsync(string email, string subject, string code)
    {
        logger.LogInformation("Development email for {Email}: {Subject}. Verification code: {Code}", email, subject, code);
        return Task.CompletedTask;
    }

    public Task SendNoticeAsync(string email, string subject, string htmlBody)
    {
        logger.LogInformation("Development email for {Email}: {Subject}. Body: {Body}", email, subject, htmlBody);
        return Task.CompletedTask;
    }
}

/// <summary>SMTP sender for non-development environments. Credentials come from environment configuration.</summary>
public sealed class SmtpAccountEmailSender(IConfiguration configuration) : IAccountEmailSender
{
    public async Task SendAsync(string email, string subject, string link)
    {
        await SendHtmlAsync(email, subject,
            $"<p>Pour continuer, ouvrez le lien suivant :</p><p><a href=\"{System.Net.WebUtility.HtmlEncode(link)}\">Continuer sur Sleeptrack</a></p>");
    }

    public async Task SendCodeAsync(string email, string subject, string code)
    {
        var safeCode = System.Net.WebUtility.HtmlEncode(code);
        await SendHtmlAsync(email, subject,
            $"<p>Votre code de vérification Sleeptrack est :</p><p style=\"font-size:28px;font-weight:bold;letter-spacing:6px\">{safeCode}</p><p>Ce code expire dans 10 minutes et ne peut être utilisé qu’une fois.</p>");
    }

    public Task SendNoticeAsync(string email, string subject, string htmlBody) => SendHtmlAsync(email, subject, htmlBody);

    private async Task SendHtmlAsync(string email, string subject, string body)
    {
        var host = configuration["Email:SmtpHost"];
        var from = configuration["Email:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
            throw new InvalidOperationException("Configure Email:SmtpHost and Email:From before sending account emails.");

        using var message = new System.Net.Mail.MailMessage(from, email)
        {
            Subject = subject,
            Body = body,
            IsBodyHtml = true
        };
        using var client = new System.Net.Mail.SmtpClient(host, configuration.GetValue<int?>("Email:SmtpPort") ?? 587)
        {
            EnableSsl = configuration.GetValue("Email:EnableSsl", true)
        };
        var username = configuration["Email:Username"];
        var password = configuration["Email:Password"];
        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new System.Net.NetworkCredential(username, password);
        await client.SendMailAsync(message);
    }
}
