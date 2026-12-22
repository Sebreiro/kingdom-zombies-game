using System.Collections.Generic;
using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Sound;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// The state of the in-run menu that frames.ndjson records as runMenu: the page and focus while it is open, the
/// volumes of this computer and the decibels each volume bus really has (null while it is muted). Area is the focused
/// control's place in the window as x, y, width and height, so a driver can click it.
/// </summary>
internal sealed record RunMenuObservation
{
    internal RunMenuObservation(RunMenuModel model, SoundSettings sound, IReadOnlyDictionary<string, double?> buses,
            int[]? area, RunMenuRole? role)
    {
        Open = model.Open;
        Page = model.Page?.ToString();
        Focused = model.Open ? model.Focused.ToString() : null;
        Master = sound.Current.Master;
        Effects = sound.Current.Effects;
        Ambience = sound.Current.Ambience;
        Music = sound.Current.Music;
        Muted = sound.Current.Muted;
        SaveFailed = sound.SaveFailed;
        Buses = buses;
        Area = area;
        Role = model.Open ? role?.ToString() : null;
    }

    [JsonInclude]
    internal bool Open { get; init; }
    [JsonInclude]
    internal string? Page { get; init; }
    [JsonInclude]
    internal string? Focused { get; init; }
    [JsonInclude]
    internal int[]? Area { get; init; }
    [JsonInclude]
    internal string? Role { get; init; }
    [JsonInclude]
    internal int Master { get; init; }
    [JsonInclude]
    internal int Effects { get; init; }
    [JsonInclude]
    internal int Ambience { get; init; }
    [JsonInclude]
    internal int Music { get; init; }
    [JsonInclude]
    internal bool Muted { get; init; }
    [JsonInclude]
    internal bool SaveFailed { get; init; }
    [JsonInclude]
    internal IReadOnlyDictionary<string, double?> Buses { get; init; }
}
