using NetPress.Domain.Enums;
using NetPress.Shared.Auth;

namespace NetPress.Application.Assistant;

/// <summary>Contrat de persistance du journal des commandes vocales et textuelles.</summary>
public interface IJournalAssistantStore
{
    Task<EntreeJournalAssistant> EnregistrerDemandeAsync(
        int utilisateurId,
        string langue,
        string demande,
        string intention,
        StatutAssistant statut,
        CancellationToken cancellationToken = default);

    Task<EntreeJournalAssistant?> ObtenirParIdAsync(
        int journalId,
        CancellationToken cancellationToken = default);

    Task MettreAJourStatutAsync(
        int journalId,
        StatutAssistant nouveauStatut,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EntreeJournalAssistant>> ListerParUtilisateurAsync(
        int utilisateurId,
        int limite = 20,
        CancellationToken cancellationToken = default);
}

/// <summary>Contrat principal du noyau de l'assistant utilisable dans les trois espaces.</summary>
public interface IAssistantNoyau
{
    Task<ResultatAssistant> TraiterDemandeAsync(
        RequeteAssistant requete,
        CancellationToken cancellationToken = default);

    Task<ResultatAssistant> EcouterEtTraiterAsync(
        int utilisateurId,
        Role roleUtilisateur,
        string langue = "fr",
        CancellationToken cancellationToken = default);

    Task<ResultatAssistant> ConfirmerDemandeAsync(
        int journalId,
        int utilisateurId,
        Role roleUtilisateur,
        CancellationToken cancellationToken = default);

    Task<ResultatAssistant> RefuserDemandeAsync(
        int journalId,
        int utilisateurId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Classe abstraite de base pour toute intention de l'assistant (Abstraction, Encapsulation, Héritage, Polymorphisme).
/// </summary>
public abstract class GestionnaireIntentionBase
{
    private readonly IReadOnlyCollection<Role> _rolesAutorises;

    protected GestionnaireIntentionBase(string nomIntention, params Role[] rolesAutorises)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomIntention);
        if (rolesAutorises is null || rolesAutorises.Length == 0)
        {
            throw new ArgumentException("Au moins un rôle autorisé doit être spécifié.", nameof(rolesAutorises));
        }

        NomIntention = nomIntention.Trim();
        _rolesAutorises = rolesAutorises.Distinct().ToArray();
    }

    public string NomIntention { get; }

    public IReadOnlyCollection<Role> RolesAutorises => _rolesAutorises;

    /// <summary>Par défaut, toute action qui crée, modifie ou génère exige une confirmation explicite.</summary>
    public virtual bool NecessiteConfirmation => true;

    /// <summary>Vérifie si le rôle donné a le droit d'exécuter cette intention.</summary>
    public bool EstAutorisePourRole(Role role) => _rolesAutorises.Contains(role);

    /// <summary>Indique si cette intention correspond au texte normalisé de la demande.</summary>
    public abstract bool PeutTraiter(string texteNormalise);

    /// <summary>Construit un résumé clair affiché à l'utilisateur avant confirmation.</summary>
    public abstract string ConstruireResume(RequeteAssistant requete);

    /// <summary>Exécute réellement l'action métier ou la consultation sur les données réelles.</summary>
    public abstract Task<ReponseExecutionIntention> ExecuterAsync(
        RequeteAssistant requete,
        CancellationToken cancellationToken = default);
}
