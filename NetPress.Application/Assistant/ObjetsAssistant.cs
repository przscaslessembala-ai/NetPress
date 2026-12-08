using NetPress.Domain.Enums;
using NetPress.Shared.Auth;

namespace NetPress.Application.Assistant;

/// <summary>Exception métier levée lorsqu'un utilisateur demande une intention non autorisée pour son rôle.</summary>
public sealed class AccesIntentionRefuseException : Exception
{
    public Role RoleDemandeur { get; }
    public string IntentionDemandee { get; }

    public AccesIntentionRefuseException(Role roleDemandeur, string intentionDemandee, string message)
        : base(message)
    {
        RoleDemandeur = roleDemandeur;
        IntentionDemandee = intentionDemandee;
    }
}

/// <summary>Requête soumise au noyau de l'assistant (à la voix ou au clavier).</summary>
public sealed record RequeteAssistant(
    int UtilisateurId,
    Role RoleUtilisateur,
    string TexteDemande,
    string Langue = "fr"
);

/// <summary>Résultat brut produit par un gestionnaire d'intention lors de son exécution.</summary>
public sealed record ReponseExecutionIntention(
    string Message,
    object? Donnees = null,
    byte[]? FichierPdf = null,
    string? NomFichier = null
);

/// <summary>Réponse structurée retournée aux espaces Client, Employé ou Administrateur.</summary>
public sealed record ResultatAssistant(
    bool Succes,
    bool EnAttenteConfirmation,
    int? JournalId,
    string Intention,
    string Message,
    object? Donnees = null,
    byte[]? FichierPdf = null,
    string? NomFichier = null
);

/// <summary>Entrée persistée dans le journal d'audit de l'assistant.</summary>
public sealed record EntreeJournalAssistant(
    int Id,
    int UtilisateurId,
    string Langue,
    string Demande,
    string Intention,
    StatutAssistant Statut,
    DateTime DateHeureUtc
);
