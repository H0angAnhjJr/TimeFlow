using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using TimeFlow.Core.Entities;
using TimeFlow.Core.Interfaces;

namespace TimeFlow.Data.Services;

public class AuditService : IAuditService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _http;

    public AuditService(AppDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    public async Task LogAsync(string action, string? entityType = null, string? entityId = null, string? details = null)
    {
        var ctx = _http.HttpContext;
        var userId = ctx?.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var email = ctx?.User?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value
            ?? ctx?.User?.Identity?.Name;
        var ip = ctx?.Connection?.RemoteIpAddress?.ToString();

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            UserEmail = email,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details,
            IpAddress = ip
        });
        await _db.SaveChangesAsync();
    }

    public async Task<List<AuditLog>> GetRecentAsync(int take = 100) =>
        await _db.AuditLogs
            .OrderByDescending(a => a.CreatedAt)
            .Take(take)
            .ToListAsync();
}
