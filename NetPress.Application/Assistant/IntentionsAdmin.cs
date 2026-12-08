using NetPress.Application.Finances;
using NetPress.Application.TableauDeBord;
using NetPress.Shared.Auth;
using NetPress.Shared.Localisation;

namespace NetPress.Application.Assistant;

/// <summary>Intention Admin (consultation directe) : nombre de clients reçus aujourd'hui, la semaine dernière et le mois dernier.</summary>
public sealed class IntentionClientsPeriode : GestionnaireIntentionBase
{
    private readonly IStatistiquesDetailleesAdmin _statistiques;

    public IntentionClientsPeriode(IStatistiquesDetailleesAdmin statistiques)
        : base("ConsulterClientsPeriode", Role.Gerant)
    {
        _statistiques = statistiques ?? throw new ArgumentNullException(nameof(statistiques));
    }

    public override bool NecessiteConfirmation => false;

    public override bool PeutTraiter(string texteNormalise) =>
        (texteNormalise.Contains("client") || texteNormalise.Contains("customer"))
        && (texteNormalise.Contains("combien")
            || texteNormalise.Contains("how many")
            || texteNormalise.Contains("nombre")
            || texteNormalise.Contains("aujourd")
            || texteNormalise.Contains("today")
            || texteNormalise.Contains("semaine")
            || texteNormalise.Contains("week")
            || texteNormalise.Contains("mois")
            || texteNormalise.Contains("month"));

    public override string ConstruireResume(RequeteAssistant requete)
    {
        bool estAnglais = SelecteurLangue.Normaliser(requete.Langue) == "en";
        return estAnglais
            ? "Check customer counts for today, last week, and last month."
            : "Consulter le nombre de clients reçus aujourd'hui, la semaine dernière et le mois dernier.";
    }

    public override async Task<ReponseExecutionIntention> ExecuterAsync(
        RequeteAssistant requete,
        CancellationToken cancellationToken = default)
    {
        StatistiquesClientsPeriode stats = await _statistiques.ObtenirClientsParPeriodeAsync(DateTime.UtcNow, cancellationToken);
        bool estAnglais = SelecteurLangue.Normaliser(requete.Langue) == "en";

        string message = estAnglais
            ? $"Customers received: {stats.ClientsAujourdhui} today, {stats.ClientsSemaineDerniere} last week, and {stats.ClientsMoisDernier} last month."
            : $"Clients reçus : {stats.ClientsAujourdhui} aujourd'hui, {stats.ClientsSemaineDerniere} la semaine dernière et {stats.ClientsMoisDernier} le mois dernier.";

        return new ReponseExecutionIntention(message, stats);
    }
}

/// <summary>Intention Admin (consultation directe) : état de l'inventaire et des commandes en retard.</summary>
public sealed class IntentionInventaire : GestionnaireIntentionBase
{
    private readonly IStatistiquesDetailleesAdmin _statistiques;

    public IntentionInventaire(IStatistiquesDetailleesAdmin statistiques)
        : base("ConsulterInventaire", Role.Gerant)
    {
        _statistiques = statistiques ?? throw new ArgumentNullException(nameof(statistiques));
    }

    public override bool NecessiteConfirmation => false;

    public override bool PeutTraiter(string texteNormalise) =>
        texteNormalise.Contains("inventaire")
        || texteNormalise.Contains("inventory")
        || texteNormalise.Contains("retard")
        || texteNormalise.Contains("late")
        || texteNormalise.Contains("overdue");

    public override string ConstruireResume(RequeteAssistant requete)
    {
        bool estAnglais = SelecteurLangue.Normaliser(requete.Langue) == "en";
        return estAnglais
            ? "Display current laundry inventory and overdue orders."
            : "Afficher l'inventaire actuel du pressing et les commandes en retard.";
    }

    public override async Task<ReponseExecutionIntention> ExecuterAsync(
        RequeteAssistant requete,
        CancellationToken cancellationToken = default)
    {
        InventairePressingDto inventaire = await _statistiques.ObtenirInventaireAsync(DateTime.UtcNow, cancellationToken);
        bool estAnglais = SelecteurLangue.Normaliser(requete.Langue) == "en";

        string message = estAnglais
            ? $"Inventory: {inventaire.TotalArticlesPresents} items present ({inventaire.ArticlesRecus} received, {inventaire.ArticlesEnTraitement} in progress, {inventaire.ArticlesPrets} ready) and {inventaire.CommandesEnRetard} overdue orders."
            : $"Inventaire : {inventaire.TotalArticlesPresents} vêtements présents ({inventaire.ArticlesRecus} reçus, {inventaire.ArticlesEnTraitement} en traitement, {inventaire.ArticlesPrets} prêts) et {inventaire.CommandesEnRetard} commandes en retard.";

        return new ReponseExecutionIntention(message, inventaire);
    }
}

/// <summary>Intention Admin (avec confirmation) : génération du rapport financier mensuel en PDF.</summary>
public sealed class IntentionRapportMensuelPdf : GestionnaireIntentionBase
{
    private readonly IServiceFinancier _serviceFinancier;

    public IntentionRapportMensuelPdf(IServiceFinancier serviceFinancier)
        : base("GenererRapportMensuelPdf", Role.Gerant)
    {
        _serviceFinancier = serviceFinancier ?? throw new ArgumentNullException(nameof(serviceFinancier));
    }

    public override bool NecessiteConfirmation => true;

    public override bool PeutTraiter(string texteNormalise) =>
        (texteNormalise.Contains("rapport") || texteNormalise.Contains("report"))
        && (texteNormalise.Contains("pdf")
            || texteNormalise.Contains("mois")
            || texteNormalise.Contains("month")
            || texteNormalise.Contains("genere")
            || texteNormalise.Contains("generate"));

    public override string ConstruireResume(RequeteAssistant requete)
    {
        DateTime maintenant = DateTime.UtcNow;
        bool estAnglais = SelecteurLangue.Normaliser(requete.Langue) == "en";
        return estAnglais
            ? $"Confirm generation of the PDF financial report for {maintenant:yyyy-MM}?"
            : $"Confirmez-vous la génération du rapport financier du mois {maintenant:MM/yyyy} en PDF ?";
    }

    public override async Task<ReponseExecutionIntention> ExecuterAsync(
        RequeteAssistant requete,
        CancellationToken cancellationToken = default)
    {
        DateTime maintenant = DateTime.UtcNow;
        DateOnly debut = new(maintenant.Year, maintenant.Month, 1);
        DateOnly fin = debut.AddMonths(1).AddDays(-1);

        byte[] pdf = await _serviceFinancier.GenererRapportPdfAsync(debut, fin, cancellationToken);
        string nomFichier = $"rapport-financier-{debut:yyyyMM}.pdf";
        bool estAnglais = SelecteurLangue.Normaliser(requete.Langue) == "en";

        string message = estAnglais
            ? $"Monthly PDF report generated ({nomFichier}, {pdf.Length} bytes)."
            : $"Rapport mensuel PDF généré ({nomFichier}, {pdf.Length} octets).";

        return new ReponseExecutionIntention(message, null, pdf, nomFichier);
    }
}
