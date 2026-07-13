using Microsoft.EntityFrameworkCore;
using SecureEduApi.Application.Abstractions.Persistence;
using SecureEduApi.Data;
using SecureEduApi.Domain.Entities;

namespace SecureEduApi.Infrastructure.Persistence;

public sealed class ApplicationLogRepository : EfRepository<ApplicationLog>, IApplicationLogRepository
{
    public ApplicationLogRepository(SecureEduDbContext db) : base(db) { }

    public Task<IReadOnlyList<ApplicationLog>> SearchAsync(string? eventType, string? category, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct = default)
    {
        var query = Db.ApplicationLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(eventType)) query = query.Where(a => a.EventType == eventType);
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(a => a.Category.ToString() == category);
        if (from is not null) query = query.Where(a => a.OccurredAt >= from);
        if (to is not null) query = query.Where(a => a.OccurredAt <= to);
        return SearchAsyncCore(query, page, pageSize, ct);
    }

    private static async Task<IReadOnlyList<ApplicationLog>> SearchAsyncCore(IQueryable<ApplicationLog> query, int page, int pageSize, CancellationToken ct)
    {
        var items = await query.OrderByDescending(a => a.OccurredAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return items;
    }

    public Task<int> CountAsync(string? eventType, string? category, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = Db.ApplicationLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(eventType)) query = query.Where(a => a.EventType == eventType);
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(a => a.Category.ToString() == category);
        if (from is not null) query = query.Where(a => a.OccurredAt >= from);
        if (to is not null) query = query.Where(a => a.OccurredAt <= to);
        return query.CountAsync(ct);
    }
}
