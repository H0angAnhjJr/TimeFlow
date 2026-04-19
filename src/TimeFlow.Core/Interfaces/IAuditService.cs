using TimeFlow.Core.Entities;

namespace TimeFlow.Core.Interfaces;

public interface IAuditService
{
    Task LogAsync(string action, string? entityType = null, string? entityId = null, string? details = null);
    Task<List<AuditLog>> GetRecentAsync(int take = 100);
}
