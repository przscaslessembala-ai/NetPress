using NetPress.Application.Assistant;
using NetPress.Application.Finances;
using NetPress.Application.TableauDeBord;
using NetPress.Domain.Enums;
using NetPress.Infrastructure.Finances;
using NetPress.Shared.Auth;

namespace NetPress.Tests.Assistant;

/// <summary>Vérifie le noyau de l'assistant vocal/textuel, le polymorphisme des intentions, les droits et le journal.</summary>
public sealed class TestsAssistantNoyau
{
    private sealed class FauxJournalAssistantStore : IJournalAssistantStore
    {
        private readonly List<EntreeJournalAssistant> _entrees = [];
        private int _prochainId = 1;

        public IReadOnlyList<EntreeJournalAssistant> Entrees => _entrees;

        public Task<EntreeJournalAssistant> EnregistrerDemandeAsync(
            int utilisateurId,
            string langue,
            string demande,
            string intention,
            StatutAssistant statut,
            CancellationToken cancellationToken = default)
        {
            EntreeJournalAssistant entree = new(
                _prochainId++,
                utilisateurId,
                langue,
                demande,
                intention,
                statut,
                DateTime.UtcNow);
            _entrees.Add(entree);
            return Task.FromResult(entree);
        }

        public Task<EntreeJournalAssistant?> ObtenirParIdAsync(int journalId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_entrees.FirstOrDefault(e => e.Id == journalId));

        public Task MettreAJourStatutAsync(int journalId, StatutAssistant nouveauStatut, CancellationToken cancellationToken = default)
        {
            int index = _entrees.FindIndex(e => e.Id == journalId);
            if (index >= 0)
            {
                _entrees[index] = _entrees[index] with { Statut = nouveauStatut };
            }
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<EntreeJournalAssistant>> ListerParUtilisateurAsync(
            int utilisateurId,
            int limite = 20,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<EntreeJournalAssistant>>(
                _entrees.Where(e => e.UtilisateurId == utilisateurId).Take(limite).ToArray());
    }

    private sealed class FauxStatsAdmin : IStatistiquesDetailleesAdmin
    {
        public Task<StatistiquesClientsPeriode> ObtenirClientsParPeriodeAsync(
            DateTime maintenantUtc,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new StatistiquesClientsPeriode(4, 18, 62));

        public Task<InventairePressingDto> ObtenirInventaireAsync(
            DateTime maintenantUtc,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new InventairePressingDto(25, 5, 12, 8, 3));
    }

    private sealed class FauxServiceFinancier : IServiceFinancier
    {
        public Task<RapportFinancier> ObtenirRapportAsync(DateOnly debut, DateOnly fin, CancellationToken cancellationToken = default) =>
            Task.FromResult(new RapportFinancier(
                debut,
                fin,
                150_000,
                50_000,
                0,
                0,
                10_000,
                50_000,
                [new EmployeFinancier(1, "Claire Ngono", 50_000)]));

        public Task AjouterDepenseAsync(NouvelleDepenseFinanciere demande, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public async Task<byte[]> GenererRapportPdfAsync(DateOnly debut, DateOnly fin, CancellationToken cancellationToken = default)
        {
            RapportFinancier rapport = await ObtenirRapportAsync(debut, fin, cancellationToken);
            return GenerateurRapportPdf.Generer(rapport);
        }
    }

    private static (AssistantNoyau Noyau, FauxJournalAssistantStore Journal, ReconnaissanceVocaleTexte Micro, SyntheseVocaleMemoire Voix)
        CreerAssistant()
    {
        var stats = new FauxStatsAdmin();
        var finances = new FauxServiceFinancier();
        var journal = new FauxJournalAssistantStore();
        var micro = new ReconnaissanceVocaleTexte();
        var voix = new SyntheseVocaleMemoire();

        GestionnaireIntentionBase[] gestionnaires =
        [
            new IntentionClientsPeriode(stats),
            new IntentionInventaire(stats),
            new IntentionRapportMensuelPdf(finances)
        ];

        var noyau = new AssistantNoyau(gestionnaires, journal, micro, voix);
        return (noyau, journal, micro, voix);
    }

    [Fact]
    public async Task GerantDemandeClients_RepondDirectementEtJournaliseAsync()
    {
        var (noyau, journal, micro, voix) = CreerAssistant();
        micro.EnregistrerPhrase("Combien de clients la semaine dernière ?");

        ResultatAssistant resultat = await noyau.EcouterEtTraiterAsync(1, Role.Gerant, "fr");

        Assert.True(resultat.Succes);
        Assert.False(resultat.EnAttenteConfirmation);
        Assert.Contains("4 aujourd'hui", resultat.Message);
        Assert.Contains("18 la semaine dernière", resultat.Message);
        Assert.Single(journal.Entrees);
        Assert.Equal(StatutAssistant.Confirme, journal.Entrees[0].Statut);
        Assert.Single(voix.MessagesPrononces);
    }

    [Fact]
    public async Task ClientDemandeInventaire_DoitEtreRefusePolimentEtJournaliseAsync()
    {
        var (noyau, journal, _, voix) = CreerAssistant();

        ResultatAssistant resultat = await noyau.TraiterDemandeAsync(
            new RequeteAssistant(10, Role.Client, "Show inventory please", "en"));

        Assert.False(resultat.Succes);
        Assert.Contains("not authorized", resultat.Message);
        Assert.Single(journal.Entrees);
        Assert.Equal(StatutAssistant.Refuse, journal.Entrees[0].Statut);
        Assert.Equal("en", voix.MessagesPrononces[0].Langue);
    }

    [Fact]
    public async Task GerantGenereRapportPdf_DoitDemanderConfirmationPuisProduirePdfAsync()
    {
        var (noyau, journal, _, _) = CreerAssistant();

        ResultatAssistant proposition = await noyau.TraiterDemandeAsync(
            new RequeteAssistant(1, Role.Gerant, "Génère le rapport du mois en PDF", "fr"));

        Assert.True(proposition.Succes);
        Assert.True(proposition.EnAttenteConfirmation);
        Assert.NotNull(proposition.JournalId);
        Assert.Equal(StatutAssistant.Propose, journal.Entrees[0].Statut);

        ResultatAssistant confirmation = await noyau.ConfirmerDemandeAsync(
            proposition.JournalId.Value,
            1,
            Role.Gerant);

        Assert.True(confirmation.Succes);
        Assert.False(confirmation.EnAttenteConfirmation);
        Assert.NotNull(confirmation.FichierPdf);
        Assert.True(confirmation.FichierPdf.Length > 100);
        Assert.Equal(StatutAssistant.Confirme, journal.Entrees[0].Statut);
    }
}
