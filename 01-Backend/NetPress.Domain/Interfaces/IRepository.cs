namespace NetPress.Domain.Interfaces;

/// <summary>
/// Opérations de base sur une table : ajouter, modifier, supprimer, chercher par Id, lister.
/// Les écrans n'appellent jamais ce dépôt directement : ils passent par l'API,
/// qui appelle un service de NetPress.Application.
/// </summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> ListAsync(CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    void Remove(T entity);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
