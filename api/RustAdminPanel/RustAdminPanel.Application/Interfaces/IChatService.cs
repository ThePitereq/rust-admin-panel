using RustAdminPanel.Application.DataTransferObjects;

namespace RustAdminPanel.Application.Interfaces;

public interface IChatService
{
    Task IngestAsync(IngestChatRequest request, CancellationToken ct);

    Task<List<ChatEntryDto>> GetRecentAsync(CancellationToken ct);

    Task<bool> SendFromWebAsync(long steamId, string text, CancellationToken ct);

    Task<List<PendingChatDto>> TakePendingAsync(CancellationToken ct);
}
