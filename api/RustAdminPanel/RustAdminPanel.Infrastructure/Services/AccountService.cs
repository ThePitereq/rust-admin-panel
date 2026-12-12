using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public class AccountService(AppDbContext db, IAssetService? assets = null, ISteamAvatarService? avatars = null) : IAccountService
{
    public async Task<Account> SignInAsync(long steamId, AccountRole role, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        Account? account = await db.Accounts.SingleOrDefaultAsync(a => a.SteamId == steamId, ct);
        if (account is null)
        {
            account = new() { Id = Guid.CreateVersion7(), SteamId = steamId, CreatedAt = now };
            db.Accounts.Add(account);
        }
        account.Role = role;
        account.LastLoginAt = now;
        await db.SaveChangesAsync(ct);
        return account;
    }

    public async Task<AccountDto?> GetAsync(long steamId, CancellationToken ct)
    {
        AccountDto? account = await db.Accounts.AsNoTracking().Where(a => a.SteamId == steamId)
            .Select(a => new AccountDto
            {
                SteamId = a.SteamId.ToString(),
                Role = a.Role.ToString(),
                CreatedAt = a.CreatedAt,
                LastLoginAt = a.LastLoginAt
            }).SingleOrDefaultAsync(ct);
        if (account is null) return null;
        var player = await db.Players.AsNoTracking().Where(p => p.SteamId == steamId).Select(p => new { p.DisplayName, p.AvatarHash }).SingleOrDefaultAsync(ct);
        if (player is null) return account;
        account.DisplayName = player.DisplayName;
        if (player.AvatarHash is not null && assets?.Get(AssetKind.Avatar, player.AvatarHash) is not null)
            account.AvatarUrl = $"/api/assets/avatar/{player.AvatarHash}";
        avatars?.Refresh([steamId]);
        return account;
    }

    public async Task<bool> DeleteAsync(long steamId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        int accounts = await db.Accounts.Where(a => a.SteamId == steamId).ExecuteDeleteAsync(ct);
        await db.Players.Where(p => p.SteamId == steamId).ExecuteDeleteAsync(ct);
        await db.ChatMessages.Where(m => m.SteamId == steamId).ExecuteDeleteAsync(ct);
        string key = steamId.ToString(CultureInfo.InvariantCulture);
        await db.MapMarkers.Where(m => (m.Type == MarkerType.Player || m.Type == MarkerType.Sleeper) && m.Key == key).ExecuteDeleteAsync(ct);
        await transaction.CommitAsync(ct);
        return accounts > 0;
    }
}