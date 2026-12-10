namespace RustAdminPanel.Application.Interfaces;

public interface ISteamAvatarService
{
    void Refresh(IReadOnlyCollection<long> steamIds);
}
