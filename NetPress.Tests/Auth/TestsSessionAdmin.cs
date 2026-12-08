// ============================================================================
// MODULE 1 : IMPORTATIONS ET ESPACE DE NOMS
// ============================================================================
using System; // Fournit 'InvalidOperationException' et les types de base.
using NetPress.Application.Auth; // Fournit 'AuthService', 'ICompteAuthStore' et 'OptionsAuthentification'.
using NetPress.Shared.Auth; // Fournit 'IAuthService' et l'énumération 'Role'.

namespace NetPress.Tests.Auth; // Déclare l'espace de noms 'NetPress.Tests.Auth' (syntaxe file-scoped terminée par ';').

// ============================================================================
// MODULE 2 : CLASSE DE TEST ET FABRIQUE DE SERVICE ISOLÉ
// ============================================================================
public sealed class TestsSessionAdmin // Classe publique scellée ('sealed') regroupant les vérifications d'accès admin.
{
    // Instancie un service d'authentification isolé en mémoire sans dépendance à MySQL.
    private static IAuthService CreerServiceAuthentification() // Méthode privée statique retournant 'IAuthService'.
    {
        OptionsAuthentification options = new(); // Crée les options d'authentification ('new()' déduit le type).
        ICompteAuthStore store = new FauxCompteAuthStore(); // Crée le magasin en mémoire sous l'interface 'ICompteAuthStore'.
        return new AuthService(store, options); // Instancie et retourne 'AuthService' exposé via 'IAuthService'.
    }

    // ========================================================================
    // MODULE 3 : VÉRIFICATION — RÔLE NON AUTORISÉ REFUSÉ SUR "ADMIN"
    // ========================================================================
    public static void RoleNonAutoriseEstRefuseSurAdmin() // Méthode publique statique sans retour ('void').
    {
        IAuthService authService = CreerServiceAuthentification(); // Récupère une instance isolée de 'IAuthService'.
        bool clientAutorise = authService.EstAutorisePourEspace(Role.Client, "Admin"); // Évalue l'accès de 'Role.Client' sur "Admin".

        if (clientAutorise) // Si 'clientAutorise' vaut 'true' à tort.
        {
            throw new InvalidOperationException("Le rôle 'Client' ne doit pas être autorisé sur l'espace 'Admin'."); // Lève une exception explicite.
        }
    }

    // ========================================================================
    // MODULE 4 : VÉRIFICATION — MATRICE DES RÔLES SUR "ADMIN"
    // ========================================================================
    public static void VerificationMatriceRolesAdmin() // Méthode publique statique vérifiant 'Gerant' vs 'Client' sur "Admin".
    {
        IAuthService authService = CreerServiceAuthentification(); // Récupère une instance isolée de 'IAuthService'.
        bool gerantAutorise = authService.EstAutorisePourEspace(Role.Gerant, "Admin"); // Vérifie si 'Role.Gerant' est autorisé sur "Admin".
        bool clientAutorise = authService.EstAutorisePourEspace(Role.Client, "Admin"); // Vérifie si 'Role.Client' est autorisé sur "Admin".

        if (!gerantAutorise || clientAutorise) // '!' : négation logique ; '||' : OU logique. Échoue si 'Gerant' est refusé ou 'Client' autorisé.
        {
            throw new InvalidOperationException("La règle RBAC de l'espace 'Admin' doit autoriser 'Gerant' et refuser 'Client'."); // Lève une exception explicite.
        }
    }
}