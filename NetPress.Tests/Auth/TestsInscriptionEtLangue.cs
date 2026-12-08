using NetPress.Application.Auth;
using NetPress.Shared.Auth;
using NetPress.Shared.Localisation;

namespace NetPress.Tests.Auth;

/// <summary>Vérifie l'inscription client, la demande d'inscription employé, le refus des doublons et la langue.</summary>
public sealed class TestsInscriptionEtLangue
{
    private sealed class FauxMagasinInscription : IMagasinInscription
    {
        private readonly List<CompteCreeDto> _comptes = [];
        private int _prochainId = 1;

        public Task<bool> EmailExisteAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult(_comptes.Any(c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)));

        public Task<bool> TelephoneExisteAsync(string telephone, CancellationToken cancellationToken = default) =>
            Task.FromResult(_comptes.Any(c => string.Equals(c.Telephone, telephone, StringComparison.Ordinal)));

        public Task<CompteCreeDto> CreerCompteAsync(NouvelleInscriptionDonnees donnees, CancellationToken cancellationToken = default)
        {
            CompteCreeDto cree = new(
                _prochainId++,
                $"{donnees.Prenom} {donnees.Nom}".Trim(),
                donnees.Email,
                donnees.Telephone,
                donnees.Role,
                donnees.Statut,
                donnees.Langue);

            _comptes.Add(cree);
            return Task.FromResult(cree);
        }

        public Task<bool> MettreAJourLangueAsync(int utilisateurId, string langue, CancellationToken cancellationToken = default)
        {
            int index = _comptes.FindIndex(c => c.UtilisateurId == utilisateurId);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            _comptes[index] = _comptes[index] with { Langue = langue };
            return Task.FromResult(true);
        }
    }

    [Fact]
    public async Task InscrireClient_DoitCreerUnCompteActifAvecRoleClientAsync()
    {
        var service = new ServiceInscription(new FauxMagasinInscription());

        ResultatInscriptionDto resultat = await service.InscrireClientAsync(
            new InscriptionClientRequest("Mbarga", "Paul", "paul@netpress.cm", "699001122", "Secret123!", "fr"));

        Assert.True(resultat.Reussie);
        Assert.NotNull(resultat.Compte);
        Assert.Equal(Role.Client, resultat.Compte.Role);
        Assert.Equal(StatutCompte.Actif, resultat.Compte.Statut);
    }

    [Fact]
    public async Task DemanderInscriptionEmploye_DoitCreerUnCompteEnAttenteAsync()
    {
        var service = new ServiceInscription(new FauxMagasinInscription());

        ResultatInscriptionDto resultat = await service.DemanderInscriptionEmployeAsync(
            new InscriptionEmployeRequest("Ngono", "Claire", "claire@netpress.cm", "677112233", "Secret123!", "Réceptionniste", "en"));

        Assert.True(resultat.Reussie);
        Assert.NotNull(resultat.Compte);
        Assert.Equal(StatutCompte.EnAttente, resultat.Compte.Statut);
        Assert.Equal("en", resultat.Compte.Langue);
    }

    [Fact]
    public async Task InscrireClient_AvecEmailOuTelephoneDejaUtilise_DoitRefuserAsync()
    {
        var service = new ServiceInscription(new FauxMagasinInscription());

        await service.InscrireClientAsync(
            new InscriptionClientRequest("Mbarga", "Paul", "paul@netpress.cm", "699001122", "Secret123!"));

        ResultatInscriptionDto doublonEmail = await service.InscrireClientAsync(
            new InscriptionClientRequest("Autre", "Jean", "PAUL@netpress.cm", "655000111", "Secret123!"));
        ResultatInscriptionDto doublonTel = await service.InscrireClientAsync(
            new InscriptionClientRequest("Autre", "Jean", "autre@netpress.cm", "699001122", "Secret123!"));

        Assert.False(doublonEmail.Reussie);
        Assert.False(doublonTel.Reussie);
    }

    [Fact]
    public void SelecteurLangue_DoitBasculerEntreFrancaisEtAnglais()
    {
        var selecteur = new SelecteurLangue();
        string? langueNotifiee = null;
        selecteur.LangueModifiee += lang => langueNotifiee = lang;

        Assert.Equal("Tableau de bord", selecteur.Traduire("TableauDeBord"));

        selecteur.ChoisirLangue("en");

        Assert.Equal("en", selecteur.LangueActive);
        Assert.Equal("en", langueNotifiee);
        Assert.Equal("Dashboard", selecteur.Traduire("TableauDeBord"));
    }
}
