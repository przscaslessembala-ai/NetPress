using Microsoft.EntityFrameworkCore;
using NetPress.Application.TableauDeBord;
using NetPress.Domain.Enums;
using NetPress.Infrastructure.Data;

namespace NetPress.Infrastructure.Donnees;

/// <summary>Calcule les statistiques détaillées clients et inventaire pour l'administrateur et l'assistant.</summary>
public sealed class ServiceStatistiquesDetailleesAdmin : IStatistiquesDetailleesAdmin
{
    private readonly NetPressDbContext _contexte;

    public ServiceStatistiquesDetailleesAdmin(NetPressDbContext contexte)
    {
        _contexte = contexte ?? throw new ArgumentNullException(nameof(contexte));
    }

    public async Task<StatistiquesClientsPeriode> ObtenirClientsParPeriodeAsync(
        DateTime maintenantUtc,
        CancellationToken cancellationToken = default)
    {
        DateTime refUtc = NormaliserUtc(maintenantUtc);
        DateTime debutAujourdhui = refUtc.Date;
        DateTime finAujourdhui = debutAujourdhui.AddDays(1);

        int decalageSemaine = ((int)debutAujourdhui.DayOfWeek + 6) % 7;
        DateTime debutSemaineCourante = debutAujourdhui.AddDays(-decalageSemaine);
        DateTime debutSemaineDerniere = debutSemaineCourante.AddDays(-7);

        DateTime debutMoisCourant = new(refUtc.Year, refUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime debutMoisDernier = debutMoisCourant.AddMonths(-1);

        int clientsAujourdhui = await _contexte.Commandes.AsNoTracking()
            .Where(c => c.DateDepot >= debutAujourdhui && c.DateDepot < finAujourdhui)
            .Select(c => c.ClientId)
            .Distinct()
            .CountAsync(cancellationToken);

        int clientsSemaineDerniere = await _contexte.Commandes.AsNoTracking()
            .Where(c => c.DateDepot >= debutSemaineDerniere && c.DateDepot < debutSemaineCourante)
            .Select(c => c.ClientId)
            .Distinct()
            .CountAsync(cancellationToken);

        int clientsMoisDernier = await _contexte.Commandes.AsNoTracking()
            .Where(c => c.DateDepot >= debutMoisDernier && c.DateDepot < debutMoisCourant)
            .Select(c => c.ClientId)
            .Distinct()
            .CountAsync(cancellationToken);

        return new StatistiquesClientsPeriode(
            clientsAujourdhui,
            clientsSemaineDerniere,
            clientsMoisDernier);
    }

    public async Task<InventairePressingDto> ObtenirInventaireAsync(
        DateTime maintenantUtc,
        CancellationToken cancellationToken = default)
    {
        DateTime refUtc = NormaliserUtc(maintenantUtc);

        var articlesActifs = await _contexte.ArticlesCommande.AsNoTracking()
            .Where(a => a.Commande.Statut != StatutCommande.Livre)
            .Select(a => new { a.Commande.Statut, a.Quantite })
            .ToListAsync(cancellationToken);

        int recus = articlesActifs
            .Where(a => a.Statut == StatutCommande.Recu)
            .Sum(a => a.Quantite);
        int enTraitement = articlesActifs
            .Where(a => a.Statut == StatutCommande.EnTraitement)
            .Sum(a => a.Quantite);
        int prets = articlesActifs
            .Where(a => a.Statut == StatutCommande.Pret)
            .Sum(a => a.Quantite);

        int commandesEnRetard = await _contexte.Commandes.AsNoTracking()
            .CountAsync(c => c.Statut != StatutCommande.Livre && c.DateLivraisonPrevue < refUtc, cancellationToken);

        return new InventairePressingDto(
            recus + enTraitement + prets,
            recus,
            enTraitement,
            prets,
            commandesEnRetard);
    }

    private static DateTime NormaliserUtc(DateTime date) =>
        date.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(date, DateTimeKind.Utc)
            : date.ToUniversalTime();
}
