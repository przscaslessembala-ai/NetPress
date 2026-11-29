using Microsoft.EntityFrameworkCore;
using NetPress.Domain.Interfaces;
using NetPress.Infrastructure.Data;

namespace NetPress.Infrastructure.Repositories;

public class Repository<T> : IRepository<T> where T : class
{
    protected readonly NetPressDbContext Db;

    public Repository(NetPressDbContext db) => Db = db;

    public async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => await Db.Set<T>().FindAsync(new object[] { id }, ct);

    public async Task<IReadOnlyList<T>> ListAsync(CancellationToken ct = default)
        => await Db.Set<T>().AsNoTracking().ToListAsync(ct);

    public async Task AddAsync(T entity, CancellationToken ct = default)
        => await Db.Set<T>().AddAsync(entity, ct);

    public void Update(T entity) => Db.Set<T>().Update(entity);

    public void Remove(T entity) => Db.Set<T>().Remove(entity);

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => Db.SaveChangesAsync(ct);
}
