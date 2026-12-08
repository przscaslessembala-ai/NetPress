// Déclare le namespace 'NetPress.Application.TableauDeBord' : regroupe les modèles de données du tableau de bord ; ';' termine la ligne.
namespace NetPress.Application.TableauDeBord;

// Indicateurs affichés au gérant dans le tableau de bord : 'public sealed record' définit un modèle immuable non héritable.
public sealed record IndicateursTableauDeBord(
    // Chiffre d'affaires confirmé du jour : 'long' est un entier signé 64 bits (adapté aux montants entiers).
    long ChiffreAffairesJour,

    // Chiffre d'affaires confirmé du mois courant : 'long'.
    long ChiffreAffairesMois,

    // Total des montants restant impayés : 'long'.
    long MontantImpaye,

    // Nombre de commandes dont l'échéance est dépassée : 'int' est un entier signé 32 bits.
    int NombreCommandesEnRetard,

    // Nombre de commandes actuellement en traitement : 'int'.
    int NombreCommandesEnCours,

    // Nombre total de clients enregistrés : 'int'.
    int NombreClients,

    // Série chronologique des revenus journaliers : 'IReadOnlyList<T>' expose une liste en lecture seule.
    IReadOnlyList<PointRevenuJournalier> RevenusParJour,

    // Classement des services par volume d'articles : 'IReadOnlyList<T>'.
    IReadOnlyList<ServicePopulaire> ServicesPopulaires);

// Revenu confirmé pour une journée précise : 'DateOnly' représente la date sans fuseau ni heure ; 'long' représente le montant.
public sealed record PointRevenuJournalier(DateOnly Date, long Montant);

// Service classé par quantité d'articles commandés : 'string' contient le nom du service ; 'int' contient la quantité.
public sealed record ServicePopulaire(string Nom, int Quantite);