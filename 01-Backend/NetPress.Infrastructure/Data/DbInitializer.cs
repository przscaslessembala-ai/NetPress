using Microsoft.EntityFrameworkCore;
using NetPress.Domain.Entities;
using NetPress.Domain.Enums;

namespace NetPress.Infrastructure.Data;

/// <summary>
/// Données de départ. Elles ne s'ajoutent que si la base est vide.
///
/// TOUJOURS ajoutées (indispensables au fonctionnement) : paramètres, catégories de vêtements,
/// services avec prix d'exemple en FCFA (le gérant les modifie), compte du gérant.
///
/// AJOUTÉES SEULEMENT si "NetPress:DonneesDeTest" = true dans appsettings.Development.json :
/// faux clients, fausses commandes et faux comptes, pour tester sans rien saisir.
/// Par défaut c'est false : les clients et les commandes sont créés par les utilisateurs eux-mêmes.
/// </summary>
public static class DbInitializer
{
    // Comptes de TEST : à changer ou supprimer avant toute vraie utilisation.
    public const string MotDePasseGerant = "Admin@2026!";
    public const string MotDePasseReceptionniste = "Reception@2026!";
    public const string MotDePasseClient = "Client@2026!";

    public static async Task SeedAsync(NetPressDbContext db, bool avecDonneesDeTest = false)
    {
        if (!await db.Parametres.AnyAsync())
        {
            db.Parametres.AddRange(
                new Parametre { Cle = "SupplementExpressPourcent", Valeur = "25" },
                new Parametre { Cle = "DelaiRetraitJours", Valeur = "30" },
                new Parametre { Cle = "DelaiGraceJours", Valeur = "5" },
                new Parametre { Cle = "DepotsPourRemiseFidelite", Valeur = "10" },
                new Parametre { Cle = "RemiseFidelitePourcent", Valeur = "10" },
                new Parametre { Cle = "LangueParDefaut", Valeur = "fr" });
        }

        if (!await db.CategoriesVetements.AnyAsync())
        {
            string[] categories =
            {
                "Costumes et ensembles", "Chemises et blouses", "Robes et jupes",
                "Vestes et manteaux", "Pantalons et jeans", "Tenues traditionnelles",
                "Linge de maison", "Vêtements sportifs", "Accessoires"
            };
            db.CategoriesVetements.AddRange(categories.Select(n => new CategorieVetement { Nom = n }));
        }

        if (!await db.Services.AnyAsync())
        {
            db.Services.AddRange(
                new Service { Nom = "Nettoyage à sec", Categorie = "Pressing", PrixBase = 3000 },
                new Service { Nom = "Lavage", Categorie = "Pressing", PrixBase = 1000 },
                new Service { Nom = "Repassage", Categorie = "Pressing", PrixBase = 500 },
                new Service { Nom = "Détachage", Categorie = "Pressing", PrixBase = 500 },
                new Service { Nom = "Retouche", Categorie = "Atelier", PrixBase = 2000, EstCouture = true },
                new Service { Nom = "Ourlet", Categorie = "Atelier", PrixBase = 1500, EstCouture = true },
                new Service { Nom = "Fermeture éclair", Categorie = "Atelier", PrixBase = 2500, EstCouture = true },
                new Service { Nom = "Réparation", Categorie = "Atelier", PrixBase = 3000, EstCouture = true },
                new Service { Nom = "Confection", Categorie = "Atelier", PrixBase = 15000, EstCouture = true });
        }

        await db.SaveChangesAsync();

        // Le gérant : indispensable pour se connecter la première fois
        if (!await db.Utilisateurs.AnyAsync())
        {
            var gerantUser = new Utilisateur
            {
                Email = "admin@netpress.local", Telephone = "600000000",
                MotDePasseHash = BCrypt.Net.BCrypt.HashPassword(MotDePasseGerant),
                Role = RoleUtilisateur.Gerant, Statut = StatutCompte.Actif
            };
            db.Utilisateurs.Add(gerantUser);
            await db.SaveChangesAsync();

            db.Employes.Add(new Employe
            {
                UtilisateurId = gerantUser.Id, Nom = "Gérant", Prenom = "NetPress",
                Fonction = "Gérant", Salaire = 0
            });
            await db.SaveChangesAsync();
        }

        if (avecDonneesDeTest && !await db.Clients.AnyAsync())
            await AjouterDonneesDeTestAsync(db);
    }

    private static async Task AjouterDonneesDeTestAsync(NetPressDbContext db)
    {
        var gerant = await db.Employes.OrderBy(e => e.Id).FirstAsync();

        // ---- Comptes de test : réceptionniste et client ----
        var receptionUser = new Utilisateur
        {
            Email = "reception@netpress.local", Telephone = "611111111",
            MotDePasseHash = BCrypt.Net.BCrypt.HashPassword(MotDePasseReceptionniste),
            Role = RoleUtilisateur.Receptionniste, Statut = StatutCompte.Actif
        };
        var clientUser = new Utilisateur
        {
            Email = "paul.test@example.com", Telephone = "699001122",
            MotDePasseHash = BCrypt.Net.BCrypt.HashPassword(MotDePasseClient),
            Role = RoleUtilisateur.Client, Statut = StatutCompte.Actif
        };
        db.Utilisateurs.AddRange(receptionUser, clientUser);
        await db.SaveChangesAsync();

        var receptionniste = new Employe
        {
            UtilisateurId = receptionUser.Id, Nom = "Test", Prenom = "Réceptionniste",
            Fonction = "Réceptionniste", Salaire = 0
        };
        db.Employes.Add(receptionniste);

        // c1 : avec e-mail ET compte Client lié (UtilisateurId) ; c2 : avec e-mail ; c3 : SANS e-mail
        var c1 = new Client { Nom = "Mbarga", Prenom = "Paul", Telephone = "699001122",
            Email = "paul.test@example.com", Adresse = "Bastos", UtilisateurId = clientUser.Id };
        var c2 = new Client { Nom = "Ngono", Prenom = "Marie", Telephone = "677112233",
            Email = "marie.test@example.com", Adresse = "Akwa" };
        var c3 = new Client { Nom = "Fotso", Prenom = "Jean", Telephone = "655223344" };
        db.Clients.AddRange(c1, c2, c3);
        await db.SaveChangesAsync();

        var repassage = await db.Services.FirstAsync(s => s.Nom == "Repassage");
        var nettoyage = await db.Services.FirstAsync(s => s.Nom == "Nettoyage à sec");
        var now = DateTime.UtcNow;

        // 20 000 FCFA sans aucun paiement
        var sansPaiement = new Commande
        {
            Numero = "NP-2026-00004", ClientId = c1.Id, EmployeId = receptionniste.Id,
            DateDepot = now, DateLivraisonPrevue = now.AddDays(3),
            Statut = StatutCommande.Recu, Total = 20000,
            Articles =
            {
                new ArticleCommande { ServiceId = nettoyage.Id, Designation = "Ensemble traditionnel (kaba)",
                    Quantite = 1, PrixUnitaire = 20000 }
            }
        };
        // 20 000 FCFA avec 5 000 FCFA d'avance : reste à payer = 15 000 FCFA
        var avecAvance = new Commande
        {
            Numero = "NP-2026-00005", ClientId = c2.Id, EmployeId = receptionniste.Id,
            DateDepot = now, DateLivraisonPrevue = now.AddDays(3),
            Statut = StatutCommande.Recu, Total = 20000,
            Articles =
            {
                new ArticleCommande { ServiceId = nettoyage.Id, Designation = "Costume trois pièces",
                    Quantite = 1, PrixUnitaire = 20000 }
            },
            Paiements =
            {
                new Paiement { Montant = 5000, Mode = ModePaiement.Especes, DatePaiement = now,
                    StatutConfirmation = StatutsPaiement.Confirme }
            }
        };

        // Pour tester les soldes : commandes « prêtes » depuis 6, 11 et 63 jours
        Commande Prete(string num, Client c, int joursDepuisDepot, Service s, string design, long prix) => new()
        {
            Numero = num, ClientId = c.Id, EmployeId = gerant.Id,
            DateDepot = now.AddDays(-joursDepuisDepot),
            DateLivraisonPrevue = now.AddDays(-joursDepuisDepot + 3),
            Statut = StatutCommande.Pret, Total = prix,
            Articles =
            {
                new ArticleCommande
                {
                    ServiceId = s.Id, Designation = design, Quantite = 1,
                    PrixUnitaire = prix, Statut = StatutArticle.EnAttentePaiement
                }
            }
        };

        db.Commandes.AddRange(
            Prete("NP-2026-00001", c1, 6, repassage, "Chemise blanche", 500),
            Prete("NP-2026-00002", c2, 11, nettoyage, "Costume noir", 3000),
            Prete("NP-2026-00003", c3, 63, nettoyage, "Robe de soirée", 3000),
            sansPaiement, avecAvance);

        await db.SaveChangesAsync();
    }
}
