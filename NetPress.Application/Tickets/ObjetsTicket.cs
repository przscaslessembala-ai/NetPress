// Déclare le namespace 'NetPress.Application.Tickets' : regroupe les modèles de données liés aux tickets ; ';' termine la ligne.
namespace NetPress.Application.Tickets;

// Informations imprimables d'un ticket de dépôt : 'public sealed record' définit un modèle immuable non héritable.
public sealed record TicketCommande(
    // Identifiant technique unique de la commande : 'int' est un entier signé 32 bits.
    int CommandeId,

    // Code ou numéro imprimé sur le ticket (utilisé pour la recherche/scan) : 'string'.
    string NumeroCommande,

    // Nom complet du client : 'string'.
    string NomClient,

    // Date et heure de dépôt des articles : 'DateTime'.
    DateTime DateDepot,

    // Date et heure prévues pour le retrait / la livraison : 'DateTime'.
    DateTime DateLivraisonPrevue,

    // Libellé ou état courant de la commande : 'string'.
    string Statut,

    // Solde restant à payer sur la commande : 'long' (entier 64 bits pour les montants).
    long MontantRestant,

    // Code QR au format texte SVG prêt à être intégré ou imprimé : 'string'.
    string SvgQrCode);