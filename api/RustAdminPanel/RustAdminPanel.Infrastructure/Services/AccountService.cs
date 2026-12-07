using Microsoft.EntityFrameworkCore;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public class AccountService(AppDbContext db) : IAccountService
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
}