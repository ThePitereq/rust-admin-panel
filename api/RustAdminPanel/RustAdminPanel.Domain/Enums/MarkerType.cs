using System.Text.Json.Serialization;

namespace RustAdminPanel.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<MarkerType>))]
public enum MarkerType
{
    Player,
    Sleeper,
    Waypoint,
    VirtualQuarry,
    MonumentMutation,
    RaidableBase,
    Monument,
    Cupboard,
}
