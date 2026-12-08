using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using NetPress.Shared;

namespace NetPress.Application.Email;

public class SmtpEmailService : IEmailService
{
    private readonly SmtpOptions _o;
    public SmtpEmailService(SmtpOptions options) => _o = options;

    public async Task<bool> EnvoyerAsync(string adresse, string sujet, string corps, string? pieceJointe = null)
    {
        try
        {
            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress("NetPress", _o.Expediteur));
            msg.To.Add(MailboxAddress.Parse(adresse));
            msg.Subject = sujet;

            var body = new BodyBuilder { TextBody = corps };
            if (!string.IsNullOrEmpty(pieceJointe) && File.Exists(pieceJointe))
                body.Attachments.Add(pieceJointe);
            msg.Body = body.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(_o.Serveur, _o.Port, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_o.Utilisateur, _o.MotDePasse);
            await client.SendAsync(msg);
            await client.DisconnectAsync(true);
            return true;
        }
        catch
        {
            return false;
        }
    }
}