using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;

namespace RustAdminPanel.Application.Interfaces;

public interface IAccountService
{
    Task<Account> SignInAsync(long steamId, AccountRole role, CancellationToken ct);
    Task<AccountDto?> GetAsync(long steamId, CancellationToken ct);
    Task<bool> DeleteAsync(long steamId, CancellationToken ct);
}