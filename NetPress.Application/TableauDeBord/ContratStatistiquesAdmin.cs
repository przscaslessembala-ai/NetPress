namespace NetPress.Application.TableauDeBord;

/// <summary>Nombre de clients distincts ayant déposé sur aujourd'hui, la semaine dernière et le mois dernier.</summary>
public sealed record StatistiquesClientsPeriode(
    int ClientsAujourdhui,
    int ClientsSemaineDerniere,
    int ClientsMoisDernier
);

/// <summary>État de l'inventaire des vêtements présents dans le pressing par statut.</summary>
public sealed record InventairePressingDto(
    int TotalArticlesPresents,
    int ArticlesRecus,
    int ArticlesEnTraitement,
    int ArticlesPrets,
    int CommandesEnRetard
);

/// <summary>Contrat complémentaire fournissant les détails clients et inventaire du tableau de bord administrateur.</summary>
public interface IStatistiquesDetailleesAdmin
{
    Task<StatistiquesClientsPeriode> ObtenirClientsParPeriodeAsync(
        DateTime maintenantUtc,
        CancellationToken cancellationToken = default);

    Task<InventairePressingDto> ObtenirInventaireAsync(
        DateTime maintenantUtc,
        CancellationToken cancellationToken = default);
}
