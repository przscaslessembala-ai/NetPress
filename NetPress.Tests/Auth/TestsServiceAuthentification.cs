// ============================================================================
// MODULE 1 : IMPORTATIONS ET ESPACE DE NOMS
// ============================================================================
using System; // Fournit 'InvalidOperationException'.
using System.Threading.Tasks; // Fournit 'Task' pour les tests asynchrones.
using NetPress.Application.Auth; // Fournit 'AuthService', 'CompteAuthEnregistrement' et 'OptionsAuthentification'.
using NetPress.Shared.Auth; // Fournit 'AuthResultatDto', 'ConnexionRequest', 'FauxLoginTestRequest', 'Role' et 'StatutCompte'.

namespace NetPress.Tests.Auth; // Espace de noms des tests unitaires d'authentification.

// ============================================================================
// MODULE 2 : CLASSE DE TEST ET AIDES INTERNES (HASH & ASSERTION)
// ============================================================================
public sealed class AuthServiceTests // Classe de test publique et scellée ('sealed').
{
    // Génère un hash BCrypt salé pour simuler un mot de passe stocké en base.
    private static string CalculerHashTest(string motDePasse) // Fonction privée statique prenant 'motDePasse' ('string') et retournant un 'string'.
    {
        return BCrypt.Net.BCrypt.HashPassword(motDePasse); // Appelle 'BCrypt.HashPassword' pour produire le hash.
    }

    // Vérifie qu'une condition booléenne est vraie ; sinon lève 'InvalidOperationException'.
    private static void Affirmer(bool condition, string messageErreur) // Fonction privée statique sans retour ('void').
    {
        if (!condition) // Opérateur '!' : inverse 'condition' ; si faux, entre dans le bloc.
        {
            throw new InvalidOperationException(messageErreur); // Lève une exception avec 'messageErreur'.
        }
    }

    // ========================================================================
    // MODULE 3 : TEST 1 — CONNEXION D'UN COMPTE ACTIF AVEC LE BON MOT DE PASSE
    // ========================================================================
    [Fact] // Attribut xUnit marquant une méthode de test unitaire sans paramètres.
    public async Task ConnexionCompteActifAvecBonMotDePasse_DoitReussirAsync() // Méthode de test asynchrone ('async Task').
    {
        FauxCompteAuthStore store = new(); // Instancie le store de test en mémoire.

        store.AjouterCompte(new CompteAuthEnregistrement( // Ajoute un compte actif au store.
            1, // Identifiant numérique.
            "Joseph Bermis", // Nom complet.
            "joseph@netpress.local", // Identifiant de connexion.
            CalculerHashTest("Secret123!"), // Hash BCrypt du mot de passe.
            Role.Gerant, // Rôle attribué.
            StatutCompte.Actif // Statut actif autorisant la connexion.
        ));

        AuthService service = new(store); // Instancie 'AuthService' avec le store en mémoire.

        AuthResultatDto resultat = await service.ConnexionAsync( // 'await' attend la fin de 'ConnexionAsync'.
            new ConnexionRequest("joseph@netpress.local", "Secret123!", "fr")); // Requête de connexion avec langue "fr".

        Affirmer(resultat.Reussie, "La connexion d'un compte Actif avec le bon mot de passe doit réussir."); // Vérifie le succès.
        Affirmer(resultat.Session is not null, "La session utilisateur ne doit pas être nulle en cas de succès."); // Vérifie la présence de la session.
        Affirmer(!string.IsNullOrWhiteSpace(resultat.Session!.TokenJwt), "Le jeton JWT doit être renseigné."); // '!' indique que 'Session' n'est pas null ici ; vérifie 'TokenJwt'.
        Affirmer(resultat.Session.Role == Role.Gerant, "Le rôle de la session doit correspondre à Gerant."); // Vérifie le rôle.
    }

    // ========================================================================
    // MODULE 4 : TEST 2 — REFUS DES COMPTES NON ACTIFS (EN ATTENTE / DÉSACTIVÉ)
    // ========================================================================
    [Fact] // Attribut de test xUnit.
    public async Task ConnexionCompteNonActif_DoitEtreRefuseeAsync() // Vérifie le rejet des comptes 'EnAttente' et 'Desactive'.
    {
        FauxCompteAuthStore store = new(); // Instancie le store en mémoire.

        store.AjouterCompte(new CompteAuthEnregistrement( // Ajoute un compte en attente.
            2,
            "Claire Reception",
            "claire@netpress.local",
            CalculerHashTest("Pass123!"),
            Role.Receptionniste,
            StatutCompte.EnAttente));

        store.AjouterCompte(new CompteAuthEnregistrement( // Ajoute un compte désactivé.
            3,
            "Marc Operateur",
            "marc@netpress.local",
            CalculerHashTest("Pass123!"),
            Role.Operateur,
            StatutCompte.Desactive));

        AuthService service = new(store); // Instancie 'AuthService'.

        AuthResultatDto resAttente = await service.ConnexionAsync( // Teste le compte 'EnAttente'.
            new ConnexionRequest("claire@netpress.local", "Pass123!", "fr"));
        Affirmer(!resAttente.Reussie && resAttente.Session is null, "Un compte EnAttente doit être refusé sans session."); // '&&' : ET logique.

        AuthResultatDto resDesactive = await service.ConnexionAsync( // Teste le compte 'Desactive'.
            new ConnexionRequest("marc@netpress.local", "Pass123!", "fr"));
        Affirmer(!resDesactive.Reussie && resDesactive.Session is null, "Un compte Desactive doit être refusé sans session.");
    }

    // ========================================================================
    // MODULE 5 : TEST 3 — CONTRÔLE D'ACCÈS PAR ESPACE (RBAC)
    // ========================================================================
    [Fact] // Attribut de test xUnit.
    public void ControleAccesParEspace_DoitRespecterLesRoles() // Méthode synchrone ('void') vérifiant les droits par espace.
    {
        AuthService service = new(new FauxCompteAuthStore()); // Instancie 'AuthService' avec un store vide.

        Affirmer(service.EstAutorisePourEspace(Role.Gerant, "Admin"), "Gerant doit avoir accès à l'espace Admin.");
        Affirmer(!service.EstAutorisePourEspace(Role.Client, "Admin"), "Client ne doit pas avoir accès à l'espace Admin.");

        Affirmer(service.EstAutorisePourEspace(Role.Couturiere, "Employee"), "Couturiere doit avoir accès à l'espace Employee.");
        Affirmer(!service.EstAutorisePourEspace(Role.Client, "Employee"), "Client ne doit pas avoir accès à l'espace Employee.");

        Affirmer(service.EstAutorisePourEspace(Role.Client, "Customer"), "Client doit avoir accès à l'espace Customer.");
    }

    // ========================================================================
    // MODULE 6 : TEST 4 — OPTION D'ACTIVATION DU FAUX LOGIN DE TEST
    // ========================================================================
    [Fact] // Attribut de test xUnit.
    public async Task FauxLoginTest_DoitRespecterLOptionDActivationAsync() // Vérifie 'AutoriserFauxLoginTest' (false puis true).
    {
        AuthService serviceBloque = new( // Service avec faux login désactivé.
            new FauxCompteAuthStore(),
            new OptionsAuthentification { AutoriserFauxLoginTest = false }); // Initialisation de propriété par nom.

        AuthResultatDto resBloque = await serviceBloque.ConnexionTestParRoleAsync( // Tente une connexion de test bloquée.
            new FauxLoginTestRequest(Role.Operateur, "fr"));
        Affirmer(!resBloque.Reussie, "Le faux login doit être refusé lorsque AutoriserFauxLoginTest est false.");

        AuthService serviceAutorise = new( // Service avec faux login activé.
            new FauxCompteAuthStore(),
            new OptionsAuthentification { AutoriserFauxLoginTest = true });

        AuthResultatDto resAutorise = await serviceAutorise.ConnexionTestParRoleAsync( // Tente une connexion de test autorisée.
            new FauxLoginTestRequest(Role.Couturiere, "fr"));
        Affirmer(
            resAutorise.Reussie && resAutorise.Session is not null && resAutorise.Session.EstSessionTest,
            "Le faux login doit ouvrir une session de test quand il est activé.");
    }
}