// ============================================================================
// MODULE 1 : IMPORTATIONS ET ESPACE DE NOMS
// ============================================================================
using // Mot-clé 'using' : importe un espace de noms pour utiliser ses types sans préfixe complet.
NetPress.Application.Auth; // Espace de noms 'NetPress.Application.Auth' (fournit 'AuthService', 'ICompteAuthStore', 'OptionsAuthentification'). ';' : fin d'instruction.

using // Mot-clé 'using' : importe un second espace de noms.
NetPress.Shared.Auth; // Espace de noms 'NetPress.Shared.Auth' (fournit 'IAuthService' et l'énumération 'Role'). ';' : fin d'instruction.

namespace // Mot-clé 'namespace' : déclare l'espace de noms logique du fichier.
NetPress.Tests.Auth; // Nom de l'espace de noms 'NetPress.Tests.Auth' (déclaration file-scoped terminée par ';').

// ============================================================================
// MODULE 2 : CLASSE DE TEST ET FABRIQUE DE SERVICE ISOLÉ
// ============================================================================
public // Mot-clé 'public' : rend la classe accessible depuis l'extérieur.
sealed // Mot-clé 'sealed' : interdit à d'autres classes d'hériter de 'TestsAccesAdmin'.
class // Mot-clé 'class' : déclare un type référence (classe).
TestsAccesAdmin // Nom de la classe de test.
{ // Symbole '{' : ouvre le corps de 'TestsAccesAdmin'.

    private // Mot-clé 'private' : restreint la méthode à l'intérieur de 'TestsAccesAdmin'.
    static // Mot-clé 'static' : la méthode appartient à la classe elle-même, sans instancier 'TestsAccesAdmin'.
    IAuthService // Type de retour : interface 'IAuthService'.
    CreerAuthServiceTest // Nom de la méthode fabrique.
    ( // Symbole '(' : ouvre la liste des paramètres.
    ) // Symbole ')' : ferme la liste des paramètres (aucun paramètre).
    { // Symbole '{' : ouvre le corps de 'CreerAuthServiceTest'.

        OptionsAuthentification // Type 'OptionsAuthentification'.
        options // Nom de la variable locale 'options'.
        = // Symbole '=' : opérateur d'affectation.
        new // Mot-clé 'new' : instancie un nouvel objet.
        ( // Symbole '(' : début des arguments du constructeur.
        ) // Symbole ')' : fin des arguments du constructeur (type déduit par le compilateur : 'OptionsAuthentification').
        ; // Symbole ';' : fin d'instruction.

        ICompteAuthStore // Type d'interface 'ICompteAuthStore'.
        store // Nom de la variable locale 'store'.
        = // Symbole '=' : opérateur d'affectation.
        new // Mot-clé 'new' : instancie un nouvel objet.
        FauxCompteAuthStore // Type concret instancié : 'FauxCompteAuthStore' (implémente 'ICompteAuthStore').
        ( // Symbole '(' : début des arguments du constructeur.
        ) // Symbole ')' : fin des arguments du constructeur.
        ; // Symbole ';' : fin d'instruction.

        return // Mot-clé 'return' : renvoie l'instance créée à l'appelant.
        new // Mot-clé 'new' : instancie 'AuthService'.
        AuthService // Type concret 'AuthService' (implémente 'IAuthService').
        ( // Symbole '(' : ouvre les arguments du constructeur de 'AuthService'.
            store // Premier argument : magasin de comptes en mémoire ('ICompteAuthStore').
            , // Symbole ',' : sépare les arguments.
            options // Second argument : options d'authentification ('OptionsAuthentification').
        ) // Symbole ')' : ferme les arguments du constructeur.
        ; // Symbole ';' : fin d'instruction.

    } // Symbole '}' : ferme le corps de 'CreerAuthServiceTest'.

    // ========================================================================
    // MODULE 3 : SCÉNARIO 1 — GÉRANT AUTORISÉ SUR L'ESPACE "ADMIN"
    // ========================================================================
    public // Mot-clé 'public' : rend la méthode de test accessible.
    static // Mot-clé 'static' : méthode statique liée à la classe.
    void // Mot-clé 'void' : ne retourne aucune valeur.
    GerantEstAutoriseSurEspaceAdmin // Nom du scénario de test.
    ( // Symbole '(' : ouvre les paramètres.
    ) // Symbole ')' : ferme les paramètres.
    { // Symbole '{' : ouvre le corps du test.

        IAuthService // Type d'interface 'IAuthService'.
        authService // Variable locale 'authService'.
        = // Symbole '=' : affectation.
        CreerAuthServiceTest // Appel de la fonction/méthode 'CreerAuthServiceTest()'.
        ( // Symbole '(' : début des arguments.
        ) // Symbole ')' : fin des arguments.
        ; // Symbole ';' : fin d'instruction.

        bool // Mot-clé/type 'bool' : booléen ('true' ou 'false').
        autorise // Nom de la variable booléenne 'autorise'.
        = // Symbole '=' : affectation.
        authService // Instance de 'IAuthService'.
        . // Symbole '.' : accède à la méthode 'EstAutorisePourEspace'.
        EstAutorisePourEspace // Fonction/méthode : évalue si le rôle est autorisé pour l'espace donné.
        ( // Symbole '(' : ouvre les arguments.
            Role // Type énumération 'Role'.
            . // Symbole '.' : accède à la valeur d'énumération 'Gerant'.
            Gerant // Valeur 'Role.Gerant'.
            , // Symbole ',' : sépare les arguments.
            "Admin" // Chaîne littérale '"Admin"' (nom de l'espace cible).
        ) // Symbole ')' : ferme les arguments.
        ; // Symbole ';' : fin d'instruction.

        AssertionsAuthAdmin // Classe d'assertions de test 'AssertionsAuthAdmin'.
        . // Symbole '.' : accède à la méthode statique 'DoitEtreVrai'.
        DoitEtreVrai // Fonction/méthode d'assertion : vérifie que la condition est vraie ('true').
        ( // Symbole '(' : ouvre les arguments.
            autorise // Premier argument : booléen à vérifier.
            , // Symbole ',' : sépare les arguments.
            "Le rôle 'Gerant' doit être autorisé sur l'espace 'Admin'." // Second argument : message d'échec explicite.
        ) // Symbole ')' : ferme les arguments.
        ; // Symbole ';' : fin d'instruction.

    } // Symbole '}' : ferme 'GerantEstAutoriseSurEspaceAdmin'.

    // ========================================================================
    // MODULE 4 : SCÉNARIO 2 — CLIENT REFUSÉ SUR L'ESPACE "ADMIN"
    // ========================================================================
    public // Mot-clé 'public' : rend la méthode accessible.
    static // Mot-clé 'static' : méthode statique.
    void // Mot-clé 'void' : aucun retour.
    ClientEstRefuseSurEspaceAdmin // Nom du scénario de test.
    ( // Symbole '(' : ouvre les paramètres.
    ) // Symbole ')' : ferme les paramètres.
    { // Symbole '{' : ouvre le corps du test.

        IAuthService // Type 'IAuthService'.
        authService // Variable 'authService'.
        = // Symbole '=' : affectation.
        CreerAuthServiceTest // Appel de 'CreerAuthServiceTest()'.
        ( // Symbole '(' : début des arguments.
        ) // Symbole ')' : fin des arguments.
        ; // Symbole ';' : fin d'instruction.

        bool // Type booléen 'bool'.
        autorise // Variable 'autorise'.
        = // Symbole '=' : affectation.
        authService // Instance 'authService'.
        . // Symbole '.' : accède à 'EstAutorisePourEspace'.
        EstAutorisePourEspace // Fonction/méthode vérifiant l'autorisation d'un rôle sur un espace.
        ( // Symbole '(' : ouvre les arguments.
            Role // Enum 'Role'.
            . // Symbole '.' : accède à 'Client'.
            Client // Valeur 'Role.Client'.
            , // Symbole ',' : sépare les arguments.
            "Admin" // Chaîne littérale '"Admin"'.
        ) // Symbole ')' : ferme les arguments.
        ; // Symbole ';' : fin d'instruction.

        AssertionsAuthAdmin // Classe 'AssertionsAuthAdmin'.
        . // Symbole '.' : accède à la méthode statique 'DoitEtreFaux'.
        DoitEtreFaux // Fonction/méthode d'assertion : vérifie que la condition est fausse ('false').
        ( // Symbole '(' : ouvre les arguments.
            autorise // Premier argument : booléen à vérifier.
            , // Symbole ',' : sépare les arguments.
            "Le rôle 'Client' ne doit pas être autorisé sur l'espace 'Admin'." // Second argument : message d'échec explicite.
        ) // Symbole ')' : ferme les arguments.
        ; // Symbole ';' : fin d'instruction.

    } // Symbole '}' : ferme 'ClientEstRefuseSurEspaceAdmin'.

    // ========================================================================
    // MODULE 5 : SCÉNARIO 3 — ESPACE INCONNU REFUSÉ POUR LE GÉRANT
    // ========================================================================
    public // Mot-clé 'public' : rend la méthode accessible.
    static // Mot-clé 'static' : méthode statique.
    void // Mot-clé 'void' : aucun retour.
    EspaceInconnuEstRefusePourGerant // Nom du scénario de test.
    ( // Symbole '(' : ouvre les paramètres.
    ) // Symbole ')' : ferme les paramètres.
    { // Symbole '{' : ouvre le corps du test.

        IAuthService // Type 'IAuthService'.
        authService // Variable 'authService'.
        = // Symbole '=' : affectation.
        CreerAuthServiceTest // Appel de 'CreerAuthServiceTest()'.
        ( // Symbole '(' : début des arguments.
        ) // Symbole ')' : fin des arguments.
        ; // Symbole ';' : fin d'instruction.

        bool // Type booléen 'bool'.
        autorise // Variable 'autorise'.
        = // Symbole '=' : affectation.
        authService // Instance 'authService'.
        . // Symbole '.' : accède à 'EstAutorisePourEspace'.
        EstAutorisePourEspace // Fonction/méthode vérifiant l'autorisation d'un rôle sur un espace.
        ( // Symbole '(' : ouvre les arguments.
            Role // Enum 'Role'.
            . // Symbole '.' : accède à 'Gerant'.
            Gerant // Valeur 'Role.Gerant'.
            , // Symbole ',' : sépare les arguments.
            "EspaceInexistant" // Chaîne littérale '"EspaceInexistant"' (espace non reconnu).
        ) // Symbole ')' : ferme les arguments.
        ; // Symbole ';' : fin d'instruction.

        AssertionsAuthAdmin // Classe 'AssertionsAuthAdmin'.
        . // Symbole '.' : accède à 'DoitEtreFaux'.
        DoitEtreFaux // Fonction/méthode d'assertion : vérifie que la condition est fausse ('false').
        ( // Symbole '(' : ouvre les arguments.
            autorise // Premier argument : booléen à vérifier.
            , // Symbole ',' : sépare les arguments.
            "Un espace inconnu ne doit pas être autorisé." // Second argument : message d'échec explicite.
        ) // Symbole ')' : ferme les arguments.
        ; // Symbole ';' : fin d'instruction.

    } // Symbole '}' : ferme 'EspaceInconnuEstRefusePourGerant'.

} // Symbole '}' : ferme le corps de 'TestsAccesAdmin'.