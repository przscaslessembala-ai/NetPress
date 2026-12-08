using NetPress.Admin.Auth;
using NetPress.Application.Assistant;
using NetPress.Shared.Localisation;

namespace NetPress.Admin.Components;

/// <summary>Composant C# pur pilotant l'assistant vocal et textuel dans l'espace Administrateur.</summary>
public sealed class PanneauAssistantAdmin
{
    private readonly IAssistantNoyau _assistant;
    private readonly EtatSessionAdmin _etatSession;
    private readonly SelecteurLangue _selecteurLangue;

    public PanneauAssistantAdmin(
        IAssistantNoyau assistant,
        EtatSessionAdmin etatSession,
        SelecteurLangue selecteurLangue)
    {
        _assistant = assistant ?? throw new ArgumentNullException(nameof(assistant));
        _etatSession = etatSession ?? throw new ArgumentNullException(nameof(etatSession));
        _selecteurLangue = selecteurLangue ?? throw new ArgumentNullException(nameof(selecteurLangue));
    }

    public ResultatAssistant? DernierResultat { get; private set; }

    public async Task<ResultatAssistant> EnvoyerDemandeAsync(
        string texteDemande,
        CancellationToken cancellationToken = default)
    {
        if (!_etatSession.EstConnecte || _etatSession.SessionActuelle is null)
        {
            DernierResultat = new ResultatAssistant(
                false,
                false,
                null,
                "NonAuthentifie",
                "Veuillez d'abord ouvrir une session administrateur.");
            return DernierResultat;
        }

        RequeteAssistant requete = new(
            _etatSession.SessionActuelle.UtilisateurId,
            _etatSession.SessionActuelle.Role,
            texteDemande,
            _selecteurLangue.LangueActive);

        DernierResultat = await _assistant.TraiterDemandeAsync(requete, cancellationToken);
        return DernierResultat;
    }

    public async Task<ResultatAssistant> ConfirmerDerniereDemandeAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_etatSession.EstConnecte
            || _etatSession.SessionActuelle is null
            || DernierResultat?.JournalId is not int journalId)
        {
            return new ResultatAssistant(false, false, null, "Introuvable", "Aucune demande en attente à confirmer.");
        }

        DernierResultat = await _assistant.ConfirmerDemandeAsync(
            journalId,
            _etatSession.SessionActuelle.UtilisateurId,
            _etatSession.SessionActuelle.Role,
            cancellationToken);

        return DernierResultat;
    }
}
