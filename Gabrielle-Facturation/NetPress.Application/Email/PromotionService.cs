using Microsoft.EntityFrameworkCore;
using NetPress.Application.Abstractions;

namespace NetPress.Application.Email;

public class PromotionService
{
    private readonly INetPressDbContext _db;
    private readonly INotificationEmailService _emails;

    public PromotionService(INetPressDbContext db, INotificationEmailService emails)
    {
        _db = db;
        _emails = emails;
    }

    public async Task<(int envoyes, int echecs)> EnvoyerAsync(string sujet, string message)
    {
        var clients = await _db.Clients.Where(c => c.Email != null && c.Email != "").ToListAsync();
        int ok = 0, ko = 0;

        foreach (var c in clients)
        {
            bool envoye = await _emails.EnvoyerAsync(c.Id, "Promotion", c.Email!, sujet,
                $"Bonjour {c.Prenom},\n\n{message}\n\nClean · Care · Style");
            if (envoye) ok++; else ko++;
        }
        return (ok, ko);
    }
}