using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TimeFlow.Core.Entities;

namespace TimeFlow.Data.Services;

public class RefreshTokenService
{
    private readonly AppDbContext _db;
    public const int LifetimeDays = 30;

    public RefreshTokenService(AppDbContext db) => _db = db;

    public async Task<RefreshToken> IssueAsync(string userId)
    {
        var raw = new byte[48];
        RandomNumberGenerator.Fill(raw);
        var token = Convert.ToBase64String(raw).Replace("/", "_").Replace("+", "-").TrimEnd('=');

        var entity = new RefreshToken
        {
            UserId = userId,
            Token = token,
            ExpiresAt = DateTime.UtcNow.AddDays(LifetimeDays)
        };
        _db.RefreshTokens.Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task<RefreshToken?> FindActiveAsync(string token)
    {
        var entity = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == token);
        return entity is { RevokedAt: null } && DateTime.UtcNow < entity.ExpiresAt ? entity : null;
    }

    public async Task RevokeAsync(string token)
    {
        var entity = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == token);
        if (entity != null && entity.RevokedAt == null)
        {
            entity.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    public async Task RevokeAllForUserAsync(string userId)
    {
        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync();
        foreach (var t in tokens) t.RevokedAt = DateTime.UtcNow;
        if (tokens.Count > 0) await _db.SaveChangesAsync();
    }
}
