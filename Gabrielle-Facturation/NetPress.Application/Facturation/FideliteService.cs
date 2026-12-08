using Microsoft.EntityFrameworkCore;
using NetPress.Application.Abstractions;

namespace NetPress.Application.Facturation;

public class FideliteService
{
    private readonly INetPressDbContext _db;
    public FideliteService(INetPressDbContext db) => _db = db;

    public const int SeuilDepots = 10;
    public const int PourcentageRemise = 10;

    // nbDepotsAvant = dépôts déjà enregistrés pour ce client
    public static long CalculerRemise(int nbDepotsAvant, long sousTotal)
        => (nbDepotsAvant + 1) % SeuilDepots == 0 ? sousTotal * PourcentageRemise / 100 : 0;

    // Jean l'appelle AVANT d'enregistrer le nouveau dépôt
    public async Task<long> RemiseClientAsync(int clientId, long sousTotal)
    {
        int nb = await _db.Commandes.CountAsync(c => c.ClientId == clientId);
        return CalculerRemise(nb, sousTotal);
    }
}