using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Sleeptrack_SaaS.Services;

public interface IReportMailer
{
    /// <summary>Envoie le rapport en pièce jointe. Renvoie false si l'envoi a échoué.</summary>
    Task<bool> SendReportAsync(string email, string subject, string htmlBody,
        byte[] pdf, string fileName, CancellationToken ct = default);
}

/// <summary>
/// US-40 — envoi du rapport par courriel, via MailKit et SMTP.
///
/// Un service distinct de IAccountEmailSender : celui-là envoie des liens et des codes
/// de connexion, celui-ci une pièce jointe. Les mélanger aurait obligé à ajouter un
/// paramètre « pièce jointe » à toutes les méthodes de compte, qui n'en ont pas besoin.
/// </summary>
public sealed class SmtpReportMailer(IConfiguration configuration, ILogger<SmtpReportMailer> logger)
    : IReportMailer
{
    public async Task<bool> SendReportAsync(string email, string subject, string htmlBody,
        byte[] pdf, string fileName, CancellationToken ct = default)
    {
        var host = configuration["Email:SmtpHost"];
        var from = configuration["Email:From"];

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
        {
            logger.LogWarning("Email:SmtpHost ou Email:From manquant : rapport non envoyé à {Email}.", email);
            return false;
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(from));
            message.To.Add(MailboxAddress.Parse(email));
            message.Subject = subject;

            var corps = new BodyBuilder { HtmlBody = htmlBody };
            corps.Attachments.Add(fileName, pdf, new ContentType("application", "pdf"));
            message.Body = corps.ToMessageBody();

            // MailHog, en développement, n'écoute qu'en clair sur le port 1025 : d'où
            // SecureSocketOptions.None. Un vrai serveur utilisera StartTls.
            var chiffrement = configuration.GetValue("Email:EnableSsl", true)
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.None;

            using var client = new SmtpClient();
            await client.ConnectAsync(host, configuration.GetValue<int?>("Email:SmtpPort") ?? 587, chiffrement, ct);

            var utilisateur = configuration["Email:Username"];
            if (!string.IsNullOrWhiteSpace(utilisateur))
                // ?? string.Empty : la configuration renvoie un string? et
                // AuthenticateAsync attend un string non nul. Un mot de passe absent
                // alors qu'un utilisateur est déclaré est de toute façon une erreur de
                // configuration : le serveur refusera, et on tombera dans le catch.
                await client.AuthenticateAsync(utilisateur, configuration["Email:Password"] ?? string.Empty, ct);

            // MailKit 5.0 a remplacé SendAsync(MimeMessage, CancellationToken) par
            // SendAsync(ISendRequest, CancellationToken). SendRequest reprend
            // l'expéditeur et les destinataires depuis les en-têtes du message, donc le
            // comportement est identique à l'ancienne surcharge.
            await client.SendAsync(new SendRequest(message), ct);
            await client.DisconnectAsync(true, ct);
            return true;
        }
        catch (Exception ex)
        {
            // Un serveur SMTP injoignable ne doit pas renvoyer une page d'erreur : le
            // rapport existe toujours, seul l'envoi a échoué. Le contrôleur affiche un
            // message et l'utilisateur peut réessayer.
            logger.LogError(ex, "Échec de l'envoi du rapport à {Email}.", email);
            return false;
        }
    }
}

/// <summary>Repli de développement : le courriel est écrit dans le journal, rien n'est envoyé.</summary>
public sealed class DevelopmentReportMailer(ILogger<DevelopmentReportMailer> logger) : IReportMailer
{
    public Task<bool> SendReportAsync(string email, string subject, string htmlBody,
        byte[] pdf, string fileName, CancellationToken ct = default)
    {
        logger.LogInformation(
            "Courriel de développement pour {Email} : {Subject}. Pièce jointe {FileName}, {Size} octets.",
            email, subject, fileName, pdf.Length);
        return Task.FromResult(true);
    }
}
