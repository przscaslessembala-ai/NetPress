using NetPress.Domain.Enums;

namespace NetPress.Domain.Entities;

// Tous les montants sont des entiers en FCFA (pas de centimes).
// Les fichiers (photos, PDF) restent sur le disque : on garde seulement le chemin.

public class Utilisateur
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;        // unique
    public string Telephone { get; set; } = string.Empty;    // unique
    public string MotDePasseHash { get; set; } = string.Empty; // BCrypt, jamais en clair
    public RoleUtilisateur Role { get; set; }
    public StatutCompte Statut { get; set; } = StatutCompte.Actif;
    public LangueUtilisateur LanguePreferee { get; set; } = LangueUtilisateur.Francais;
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
}

public class Client
{
    public int Id { get; set; }
    public int? UtilisateurId { get; set; }                  // null = client enregistré au comptoir
    public Utilisateur? Utilisateur { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;    // obligatoire, sans doublon
    public string? Email { get; set; }
    public string? Adresse { get; set; }
    public int PointsFidelite { get; set; }
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;

    public ICollection<Commande> Commandes { get; set; } = new List<Commande>();
}

public class Employe
{
    public int Id { get; set; }
    public int UtilisateurId { get; set; }
    public Utilisateur Utilisateur { get; set; } = null!;
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string Fonction { get; set; } = string.Empty;
    public long Salaire { get; set; }                        // FCFA
    public bool Actif { get; set; } = true;                  // on désactive, on ne supprime pas
}

public class CategorieVetement
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string? ImageChemin { get; set; }
}

public class Service
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Categorie { get; set; } = string.Empty;    // Pressing ou Atelier
    public long PrixBase { get; set; }                       // FCFA
    public bool EstCouture { get; set; }                     // déclenche une tâche d'atelier
    public bool Actif { get; set; } = true;
}

public class Commande
{
    public int Id { get; set; }
    public string Numero { get; set; } = string.Empty;       // NP-2026-00001, unique, jamais réutilisé
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public int EmployeId { get; set; }                       // créée par (réceptionniste)
    public Employe Employe { get; set; } = null!;
    public DateTime DateDepot { get; set; } = DateTime.UtcNow;
    public DateTime DateLivraisonPrevue { get; set; }
    public bool Urgent { get; set; }
    public StatutCommande Statut { get; set; } = StatutCommande.Recu;
    public long Remise { get; set; }                         // FCFA
    public long Total { get; set; }                          // FCFA

    public ICollection<ArticleCommande> Articles { get; set; } = new List<ArticleCommande>();
    public ICollection<Paiement> Paiements { get; set; } = new List<Paiement>();
    public Facture? Facture { get; set; }
}

public class ArticleCommande
{
    public int Id { get; set; }
    public int CommandeId { get; set; }
    public Commande Commande { get; set; } = null!;
    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    public int? CategorieVetementId { get; set; }
    public CategorieVetement? CategorieVetement { get; set; }
    public string Designation { get; set; } = string.Empty;
    public string? Couleur { get; set; }
    public string? Matiere { get; set; }
    public string? Taille { get; set; }
    public int Quantite { get; set; } = 1;
    public string? EtatReception { get; set; }
    public string? PhotoChemin { get; set; }
    public string? Observations { get; set; }
    public long PrixUnitaire { get; set; }                   // FCFA
    public StatutArticle Statut { get; set; } = StatutArticle.Receptionne;

    public TacheCouture? TacheCouture { get; set; }
}

public class HistoriqueStatut
{
    public int Id { get; set; }
    public int ArticleCommandeId { get; set; }
    public ArticleCommande ArticleCommande { get; set; } = null!;
    public StatutArticle AncienStatut { get; set; }
    public StatutArticle NouveauStatut { get; set; }
    public int EmployeId { get; set; }
    public Employe Employe { get; set; } = null!;
    public DateTime DateHeure { get; set; } = DateTime.UtcNow;
}

public class TacheCouture
{
    public int Id { get; set; }
    public int ArticleCommandeId { get; set; }
    public ArticleCommande ArticleCommande { get; set; } = null!;
    public int? CouturiereId { get; set; }                   // obligatoire avant « En cours »
    public Employe? Couturiere { get; set; }
    public string? Mesures { get; set; }
    public string DescriptionRetouche { get; set; } = string.Empty;
    public string? PhotoChemin { get; set; }
    public DateTime DelaiPrevu { get; set; }
    public StatutCouture Statut { get; set; } = StatutCouture.AFaire;
}

public class Facture
{
    public int Id { get; set; }
    public int CommandeId { get; set; }
    public Commande Commande { get; set; } = null!;
    public string Numero { get; set; } = string.Empty;       // unique
    public DateTime DateEmission { get; set; } = DateTime.UtcNow;
    public long MontantTotal { get; set; }                   // FCFA
    public long ResteAPayer { get; set; }                    // FCFA
    public string? PdfChemin { get; set; }
}

public class Paiement
{
    public int Id { get; set; }
    public int CommandeId { get; set; }
    public Commande Commande { get; set; } = null!;
    public long Montant { get; set; }                        // FCFA, jamais supérieur au reste à payer
    public ModePaiement Mode { get; set; }
    public string? Reference { get; set; }                   // référence de transaction Mobile Money
    public DateTime DatePaiement { get; set; } = DateTime.UtcNow;
    public string StatutConfirmation { get; set; } = StatutsPaiement.Confirme;   // "Confirme", "EnAttente" ou "Refuse"
    public string? RecuChemin { get; set; }                  // un reçu PDF par paiement, jamais modifié
}

public class Notification
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public TypeNotification Type { get; set; }
    public CanalNotification Canal { get; set; }
    public string Contenu { get; set; } = string.Empty;
    public DateTime DateEnvoi { get; set; } = DateTime.UtcNow;
    public StatutNotification Statut { get; set; } = StatutNotification.EnAttente;
}

public class Depense   // dépenses du pressing, salaires, primes et avances
{
    public int Id { get; set; }
    public TypeDepense Type { get; set; }
    public string Libelle { get; set; } = string.Empty;
    public int? EmployeId { get; set; }                      // pour salaire, prime, avance
    public Employe? Employe { get; set; }
    public long Montant { get; set; }                        // FCFA
    public DateTime Date { get; set; } = DateTime.UtcNow;
}

public class Relance
{
    public int Id { get; set; }
    public int ArticleCommandeId { get; set; }
    public ArticleCommande ArticleCommande { get; set; } = null!;
    public TypeNotification Etape { get; set; }             // RetardRetrait ou DernierAvis
    public DateTime DateEnvoi { get; set; } = DateTime.UtcNow;
    public string Adresse { get; set; } = string.Empty;
    public string Contenu { get; set; } = string.Empty;
    public bool Succes { get; set; }                         // pas de mise en solde sans e-mail réellement envoyé
    public DateTime DateLimite { get; set; }                 // fin du délai de grâce
}

public class MiseEnSolde
{
    public int Id { get; set; }
    public int ArticleCommandeId { get; set; }
    public ArticleCommande ArticleCommande { get; set; } = null!;
    public long PrixSolde { get; set; }                      // FCFA
    public string? PhotoChemin { get; set; }
    public StatutMiseEnSolde Statut { get; set; } = StatutMiseEnSolde.Eligible;
    public int? ConfirmeParId { get; set; }                  // le gérant doit confirmer
    public Employe? ConfirmePar { get; set; }
    public DateTime? DateConfirmation { get; set; }
}

public class JournalAssistant
{
    public int Id { get; set; }
    public int UtilisateurId { get; set; }
    public Utilisateur Utilisateur { get; set; } = null!;
    public LangueUtilisateur Langue { get; set; }
    public string Demande { get; set; } = string.Empty;
    public string Intention { get; set; } = string.Empty;
    public StatutAssistant Statut { get; set; } = StatutAssistant.Propose;
    public DateTime DateHeure { get; set; } = DateTime.UtcNow;
}

public class Parametre
{
    public int Id { get; set; }
    public string Cle { get; set; } = string.Empty;          // ex. SupplementExpressPourcent, DelaiRetraitJours, DelaiGraceJours
    public string Valeur { get; set; } = string.Empty;
}
