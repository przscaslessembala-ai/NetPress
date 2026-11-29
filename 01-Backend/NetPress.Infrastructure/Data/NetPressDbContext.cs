using Microsoft.EntityFrameworkCore;
using NetPress.Domain.Entities;

namespace NetPress.Infrastructure.Data;

// « partial » : Gabrielle peut ajouter ": INetPressDbContext" dans un autre fichier
// (NetPressDbContext.Abstractions.cs) sans modifier celui-ci.
public partial class NetPressDbContext : DbContext
{
    public NetPressDbContext(DbContextOptions<NetPressDbContext> options) : base(options) { }

    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Employe> Employes => Set<Employe>();
    public DbSet<CategorieVetement> CategoriesVetements => Set<CategorieVetement>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Commande> Commandes => Set<Commande>();
    public DbSet<ArticleCommande> ArticlesCommande => Set<ArticleCommande>();
    public DbSet<HistoriqueStatut> HistoriquesStatut => Set<HistoriqueStatut>();
    public DbSet<TacheCouture> TachesCouture => Set<TacheCouture>();
    public DbSet<Facture> Factures => Set<Facture>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Depense> Depenses => Set<Depense>();
    public DbSet<Relance> Relances => Set<Relance>();
    public DbSet<MiseEnSolde> MisesEnSolde => Set<MiseEnSolde>();
    public DbSet<JournalAssistant> JournalAssistant => Set<JournalAssistant>();
    public DbSet<Parametre> Parametres => Set<Parametre>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // Unicité : un e-mail ou un téléphone = un seul compte
        b.Entity<Utilisateur>().HasIndex(x => x.Email).IsUnique();
        b.Entity<Utilisateur>().HasIndex(x => x.Telephone).IsUnique();
        b.Entity<Utilisateur>().Property(x => x.Email).HasMaxLength(190);
        b.Entity<Utilisateur>().Property(x => x.Telephone).HasMaxLength(30);

        // Clients : téléphone obligatoire et sans doublon
        b.Entity<Client>().HasIndex(x => x.Telephone).IsUnique();
        b.Entity<Client>().Property(x => x.Telephone).HasMaxLength(30);
        // E-mail du client : unique, mais facultatif (plusieurs clients sans e-mail = NULL, jamais "")
        b.Entity<Client>().HasIndex(x => x.Email).IsUnique();
        b.Entity<Client>().Property(x => x.Email).HasMaxLength(190);

        // Numéros de ticket et de facture uniques, jamais réutilisés
        b.Entity<Commande>().HasIndex(x => x.Numero).IsUnique();
        b.Entity<Commande>().Property(x => x.Numero).HasMaxLength(30);
        b.Entity<Facture>().HasIndex(x => x.Numero).IsUnique();
        b.Entity<Facture>().Property(x => x.Numero).HasMaxLength(30);
        b.Entity<Facture>().HasIndex(x => x.CommandeId).IsUnique(); // une facture par commande

        b.Entity<Parametre>().HasIndex(x => x.Cle).IsUnique();
        b.Entity<Parametre>().Property(x => x.Cle).HasMaxLength(100);

        // Une tâche de couture par article au maximum
        b.Entity<TacheCouture>().HasIndex(x => x.ArticleCommandeId).IsUnique();

        // Suppression : on désactive plutôt que de supprimer.
        // Par sécurité, aucune suppression en cascade, sauf les articles d'une commande.
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;

        b.Entity<ArticleCommande>()
            .HasOne(a => a.Commande)
            .WithMany(c => c.Articles)
            .HasForeignKey(a => a.CommandeId)
            .OnDelete(DeleteBehavior.Cascade);

        // Supprimer une commande doit être possible : ses articles, leur historique,
        // leurs tâches de couture et sa facture partent avec elle.
        // Les PAIEMENTS, eux, protègent la commande : tant qu'un paiement existe,
        // la base refuse la suppression (sécurité de la comptabilité).
        b.Entity<TacheCouture>()
            .HasOne(t => t.ArticleCommande)
            .WithOne(a => a.TacheCouture)
            .HasForeignKey<TacheCouture>(t => t.ArticleCommandeId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<HistoriqueStatut>()
            .HasOne(h => h.ArticleCommande)
            .WithMany()
            .HasForeignKey(h => h.ArticleCommandeId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<Facture>()
            .HasOne(f => f.Commande)
            .WithOne(c => c.Facture)
            .HasForeignKey<Facture>(f => f.CommandeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
