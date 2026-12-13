using System.Text.Json.Serialization;

namespace AliceToolkit.Models;

public sealed record RoleBinding(
    [property: JsonRequired] NoteRegion Region,
    [property: JsonRequired] string Uid,
    [property: JsonRequired] string ServerId);

public sealed record PortableSettings(
    [property: JsonRequired] string Format,
    [property: JsonRequired] int Version,
    [property: JsonRequired] AppTheme Theme,
    [property: JsonRequired] GameLaunchMode Mode,
    [property: JsonRequired] bool PopupWindow,
    [property: JsonRequired] bool CustomResolution,
    [property: JsonRequired] string Width,
    [property: JsonRequired] string Height,
    [property: JsonRequired] NoteReminderSettings Reminder,
    [property: JsonRequired] AccountProfiles Profiles,
    [property: JsonRequired] RoleBinding[] Roles,
    [property: JsonRequired] RoleBinding? DefaultRole);
