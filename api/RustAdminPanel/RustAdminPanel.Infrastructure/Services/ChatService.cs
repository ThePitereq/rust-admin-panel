using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RustAdminPanel.Application.DataTransferObjects;
using RustAdminPanel.Application.Interfaces;
using RustAdminPanel.Domain.Entities;
using RustAdminPanel.Domain.Enums;
using RustAdminPanel.Infrastructure.Persistence;

namespace RustAdminPanel.Infrastructure.Services;

public partial class ChatService(AppDbContext db) : IChatService
{
    private const int MessageCount = 100;
    private const int ConnectionCount = 30;
    private static readonly TimeSpan DeliveryWindow = TimeSpan.FromMinutes(1);

    public async Task IngestAsync(IngestChatRequest request, CancellationToken ct)
    {
        List<Guid> ids = request.Messages.Select(m => m.Id).ToList();
        HashSet<Guid> known = (await db.ChatMessages.Where(m => ids.Contains(m.Id)).Select(m => m.Id).ToListAsync(ct)).ToHashSet();
        foreach (IngestChatMessageDto dto in request.Messages)
        {
            string text = Clean(dto.Text);
            if (text.Length == 0 || !known.Add(dto.Id)) continue;
            db.ChatMessages.Add(new()
            {
                Id = dto.Id,
                WipeId = request.WipeId,
                SteamId = dto.SteamId,
                Name = dto.DisplayName,
                Text = text,
                SentAt = dto.SentAt,
            });
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<List<ChatEntryDto>> GetRecentAsync(CancellationToken ct)
    {
        long? wipeId = await CurrentWipeAsync(ct);
        if (wipeId is null) return [];
        List<ChatEntryDto> messages = await db.ChatMessages.AsNoTracking().Where(m => m.WipeId == wipeId).OrderByDescending(m => m.SentAt).Take(MessageCount).Select(m => new ChatEntryDto { Id = m.Id, Author = m.Name, Text = m.Text, SentAt = m.SentAt, FromWeb = m.FromWeb }).ToListAsync(ct);
        var connections = await db.PlayerEvents.AsNoTracking().Where(e => e.WipeId == wipeId && (e.Type == PlayerEventType.Connected || e.Type == PlayerEventType.Disconnected)).OrderByDescending(e => e.OccurredAt).Take(ConnectionCount).Select(e => new { e.Id, e.Type, e.Player.DisplayName, e.OccurredAt }).ToListAsync(ct);
        return messages.Concat(connections.Select(e => new ChatEntryDto { Id = e.Id, Type = e.Type.ToString(), Author = e.DisplayName, SentAt = e.OccurredAt })).OrderBy(e => e.SentAt).ToList();
    }

    public async Task<bool> SendFromWebAsync(long steamId, string text, CancellationToken ct)
    {
        text = Clean(text);
        long? wipeId = await CurrentWipeAsync(ct);
        string? name = await db.Players.Where(p => p.SteamId == steamId).Select(p => p.DisplayName).SingleOrDefaultAsync(ct);
        if (text.Length == 0 || wipeId is null || name is null) return false;
        db.ChatMessages.Add(new()
        {
            Id = Guid.CreateVersion7(),
            WipeId = wipeId.Value,
            SteamId = steamId,
            Name = name,
            Text = text,
            SentAt = DateTime.UtcNow,
            FromWeb = true,
        });
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<List<PendingChatDto>> TakePendingAsync(CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        DateTime oldest = now - DeliveryWindow;
        List<ChatMessage> pending = await db.ChatMessages.Where(m => m.FromWeb && m.DeliveredAt == null && m.SentAt > oldest).OrderBy(m => m.SentAt).ToListAsync(ct);
        foreach (ChatMessage message in pending) message.DeliveredAt = now;
        await db.SaveChangesAsync(ct);
        return pending.Select(m => new PendingChatDto
        {
            SteamId = m.SteamId.ToString(CultureInfo.InvariantCulture),
            Name = m.Name,
            Text = m.Text,
        }).ToList();
    }

    private async Task<long?> CurrentWipeAsync(CancellationToken ct) => await db.Wipes.OrderByDescending(w => w.StartedAt).Select(w => (long?)w.WipeId).FirstOrDefaultAsync(ct);

    private static string Clean(string text) => Tags().Replace(text, "").Replace("<", "").Replace(">", "").Trim();

    [GeneratedRegex("<[^<>]*>")]
    private static partial Regex Tags();
}
