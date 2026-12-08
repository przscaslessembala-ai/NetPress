// Importe 'Microsoft.EntityFrameworkCore' : fournit 'AsNoTracking' et 'FirstOrDefaultAsync' pour les requêtes asynchrones EF Core.
using Microsoft.EntityFrameworkCore;

// Importe 'NetPress.Application.Auth' : fournit 'ICompteAuthStore' et 'CompteAuthEnregistrement'.
using NetPress.Application.Auth;

// Importe 'NetPress.Domain.Entities' : fournit les entités 'Utilisateur', 'Employe' et 'Client'.
using NetPress.Domain.Entities;

// Importe 'NetPress.Infrastructure.Data' : fournit 'NetPressDbContext'.
using NetPress.Infrastructure.Data;

// Alias de type pour éviter toute ambiguïté entre l'énumération de rôle du domaine et celle de 'NetPress.Shared.Auth'.
using RoleAuthentification = NetPress.Shared.Auth.Role;

// Alias de type pour le statut de compte partagé utilisé par la couche d'authentification.
using StatutAuthentification = NetPress.Shared.Auth.StatutCompte;

// Déclare le namespace 'NetPress.Infrastructure.Donnees' : regroupe les adaptateurs d'accès aux données d'infrastructure.
namespace NetPress.Infrastructure.Donnees;

// Classe publique scellée 'MagasinComptesAuthentificationMySQL' : implémente 'ICompteAuthStore' via EF Core / MySQL.
public sealed class MagasinComptesAuthentificationMySQL : ICompteAuthStore
{
    // Champ privé en lecture seule '_contexte' : référence le 'NetPressDbContext' injecté pour la requête courante.
    private readonly NetPressDbContext _contexte;

    // Constructeur : reçoit 'NetPressDbContext contexte' et lève 'ArgumentNullException' si null.
    public MagasinComptesAuthentificationMySQL(NetPressDbContext contexte)
    {
        _contexte = contexte ?? throw new ArgumentNullException(nameof(contexte));
    }

    // Recherche un compte par téléphone ou e-mail et retourne un 'CompteAuthEnregistrement' ou 'null' s'il n'existe pas.
    public async Task<CompteAuthEnregistrement?> TrouverParIdentifiantAsync(
        string identifiant,
        CancellationToken cancellationToken = default)
    {
        // Retourne 'null' immédiatement si l'identifiant est vide, null ou composé uniquement d'espaces.
        if (string.IsNullOrWhiteSpace(identifiant))
            return null;

        // Nettoie les espaces autour de l'identifiant et prépare une version en minuscules pour la comparaison d'e-mail.
        string identifiantNettoye = identifiant.Trim();
        string emailNormalise = identifiantNettoye.ToLowerInvariant();

        // Recherche l'utilisateur correspondant au numéro de téléphone ou à l'adresse e-mail sans suivi EF Core.
        Utilisateur? utilisateur = await _contexte.Utilisateurs
            .AsNoTracking()
            .FirstOrDefaultAsync(
                compte => compte.Telephone == identifiantNettoye
                    || compte.Email.ToLower() == emailNormalise,
                cancellationToken);

        // Aucun compte trouvé : laisse 'AuthService' retourner le message d'identifiants invalides.
        if (utilisateur is null)
            return null;

        // Recherche une fiche 'Employe' rattachée à cet utilisateur.
        Employe? employe = await _contexte.Employes
            .AsNoTracking()
            .FirstOrDefaultAsync(personne => personne.UtilisateurId == utilisateur.Id, cancellationToken);

        // Si ce n'est pas un employé, vérifie s'il existe une fiche 'Client' liée à cet utilisateur.
        Client? client = employe is null
            ? await _contexte.Clients
                .AsNoTracking()
                .FirstOrDefaultAsync(personne => personne.UtilisateurId == utilisateur.Id, cancellationToken)
            : null;

        // Détermine le nom complet à afficher selon le profil trouvé, avec repli sur l'e-mail du compte.
        string nomComplet = employe is not null
            ? $"{employe.Prenom} {employe.Nom}".Trim()
            : client is not null
                ? $"{client.Prenom} {client.Nom}".Trim()
                : utilisateur.Email;

        // Construit et retourne l'enregistrement attendu par 'AuthService'.
        return new CompteAuthEnregistrement(
            utilisateur.Id,
            nomComplet,
            identifiantNettoye,
            utilisateur.MotDePasseHash,
            Enum.Parse<RoleAuthentification>(utilisateur.Role.ToString()),
            Enum.Parse<StatutAuthentification>(utilisateur.Statut.ToString()));
    }
}