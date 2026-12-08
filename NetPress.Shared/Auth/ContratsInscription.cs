using System.Threading;
using System.Threading.Tasks;

namespace NetPress.Shared.Auth;

/// <summary>Demande d'inscription autonome d'un client.</summary>
public sealed record InscriptionClientRequest(
    string Nom,
    string Prenom,
    string Email,
    string Telephone,
    string MotDePasse,
    string Langue = "fr"
);

/// <summary>Demande d'inscription d'un employé (compte EnAttente jusqu'à validation par le gérant).</summary>
public sealed record InscriptionEmployeRequest(
    string Nom,
    string Prenom,
    string Email,
    string Telephone,
    string MotDePasse,
    string Fonction,
    string Langue = "fr"
);

/// <summary>Demande de changement de langue préférée ("fr" ou "en").</summary>
public sealed record ChangementLangueRequest(string Langue);

/// <summary>Résumé du compte créé lors d'une inscription.</summary>
public sealed record CompteCreeDto(
    int UtilisateurId,
    string NomComplet,
    string Email,
    string Telephone,
    Role Role,
    StatutCompte Statut,
    string Langue
);

/// <summary>Résultat d'une opération d'inscription ou de mise à jour de langue.</summary>
public sealed record ResultatInscriptionDto(
    bool Reussie,
    string Message,
    CompteCreeDto? Compte = null
);

/// <summary>Contrat d'inscription client/employé et de gestion de la langue utilisateur.</summary>
public interface IInscriptionService
{
    Task<ResultatInscriptionDto> InscrireClientAsync(
        InscriptionClientRequest request,
        CancellationToken cancellationToken = default);

    Task<ResultatInscriptionDto> DemanderInscriptionEmployeAsync(
        InscriptionEmployeRequest request,
        CancellationToken cancellationToken = default);

    Task<ResultatInscriptionDto> ChangerLangueAsync(
        int utilisateurId,
        string langue,
        CancellationToken cancellationToken = default);
}
