using NetPress.Application.Abstractions;
using NetPress.Domain.Entities;
using NetPress.Shared;

namespace NetPress.Application.Email;

public interface INotificationEmailService
{
    Task<bool> EnvoyerAsync(int clientId, string type, string adresse, string sujet, string corps, string? pieceJointe = null);
}

public class NotificationEmailService : INotificationEmailService
{
    private readonly IEmailService _email;
    private readonly INetPressDbContext _db;

    public NotificationEmailService(IEmailService email, INetPressDbContext db)
    {
        _email = email;
        _db = db;
    }

    public async Task<bool> EnvoyerAsync(int clientId, string type, string adresse,
        string sujet, string corps, string? pieceJointe = null)
    {
        bool ok = await _email.EnvoyerAsync(adresse, sujet, corps, pieceJointe);

        _db.Notifications.Add(new Notification
        {
            ClientId = clientId,
            Type = type,
            Canal = CanalNotification.Email,
            Contenu = $"[{adresse}] {sujet}\n{corps}",
            DateEnvoi = DateTime.Now,
            Statut = ok ? "Envoye" : "Echec"
        });
        await _db.SaveChangesAsync();
        return ok;
    }
}