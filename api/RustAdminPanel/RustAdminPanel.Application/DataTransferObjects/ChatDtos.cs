using System.ComponentModel.DataAnnotations;

namespace RustAdminPanel.Application.DataTransferObjects;

public class IngestChatRequest
{
    [Range(1, long.MaxValue)]
    public long WipeId { get; set; }

    [Required, MaxLength(100)]
    public List<IngestChatMessageDto> Messages { get; set; } = [];
}

public class IngestChatMessageDto
{
    public Guid Id { get; set; }

    public long SteamId { get; set; }

    [Required, MaxLength(64)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string Text { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }
}

public class SendChatRequest
{
    [Required, MaxLength(128)]
    public string Text { get; set; } = string.Empty;
}

public class ChatEntryDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = "Message";
    public string Author { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool FromWeb { get; set; }
}

public class PendingChatDto
{
    public string SteamId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}
