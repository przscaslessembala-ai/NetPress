using Microsoft.EntityFrameworkCore;
using NetPress.Domain.Entities;

namespace NetPress.Application.Abstractions;

public interface INetPressDbContext
{
    DbSet<Commande> Commandes { get; }
    DbSet<ArticleCommande> ArticlesCommande { get; }
    DbSet<Facture> Factures { get; }
    DbSet<Paiement> Paiements { get; }
    DbSet<Client> Clients { get; }
    DbSet<Employe> Employes { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<Depense> Depenses { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}