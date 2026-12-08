// Déclare le namespace 'NetPress.Application.Auth' : regroupe les options d'authentification avec le service associé ; ';' termine la ligne.
namespace NetPress.Application.Auth;

// Déclare la classe publique scellée 'OptionsAuthentification' : 'public' rend la classe accessible ; 'sealed' interdit l'héritage ; 'class' définit un type référence contenant les paramètres d'authentification.
public sealed class OptionsAuthentification
{
    // Clé secrète utilisée pour signer les jetons : 'string' initialisé à une valeur par défaut de développement (à surcharger via configuration en production) ; ';' termine la ligne.
    public string CleSignatureJeton { get; init; } = "NetPress-Dev-Cle-Secrete-A-Remplacer-En-Prod-2026!";

    // Durée de validité du jeton en minutes : 'int' vaut 480 minutes (8 heures, une journée de travail) ; ';' termine la ligne.
    public int DureeValiditeMinutes { get; init; } = 480;

    // Active ou désactive le faux login de test : 'bool' vaut 'false' par défaut pour interdire l'accès test si non explicitement activé en dev/test ; ';' termine la ligne.
    public bool AutoriserFauxLoginTest { get; init; } = false;
}