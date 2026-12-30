using System.Collections.Generic;
using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Sound;

namespace KingdomZombies.Foundation.Menu;

/// <summary>
/// The state of the in-run menu that frames.ndjson records as runMenu: the page and focus while it is open, the
/// volumes of the profile and the decibels each volume bus really has (null while it is muted). Area is the focused
/// control's place in the window as x, y, width and height, so a driver can click it. On the controls page Focused is
/// Binding for every field; BindingAction and BindingField say which one, and Listening whether it waits for a button.
/// Bindings has the two button codes of every action in use now. Blood and Shock are the switches of the picture page.
/// SaveLine is the text under Save game on the main page.
/// </summary>
internal sealed record RunMenuObservation
{
    internal RunMenuObservation(RunMenuModel model, SoundSettings sound, IReadOnlyDictionary<string, double?> buses,
            int[]? area, RunMenuRole? role)
    {
        Open = model.Open;
        Page = model.Page?.ToString();
        Focused = model.Entries.IsEmpty ? null : model.Focused.ToString();
        Master = sound.Current.Master;
        Effects = sound.Current.Effects;
        Ambience = sound.Current.Ambience;
        Music = sound.Current.Music;
        Muted = sound.Current.Muted;
        SaveFailed = sound.SaveFailed;
        Buses = buses;
        Area = area;
        Role = model.Open ? role?.ToString() : null;
        ControlsPageSpot? spot = model.Page is RunMenuPage.Controls ? model.Controls.Spot : null;
        BindingAction = spot?.Action?.ToString();
        BindingField = spot is { Action: not null } field ? field.Field.ToString() : null;
        Listening = model.Controls.Listening;
        Bindings = ControlBindingFile.Codes(bindings: model.Controls.Settings.Current);
        BindingsSaveFailed = model.Controls.Settings.SaveFailed;
        Blood = model.Picture.Current.Blood;
        Shock = model.Picture.Current.Shock;
        PictureSaveFailed = model.Picture.SaveFailed;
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
    internal string? SaveLine { get; init; }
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
    [JsonInclude]
    internal string? BindingAction { get; init; }
    [JsonInclude]
    internal string? BindingField { get; init; }
    [JsonInclude]
    internal bool Listening { get; init; }
    [JsonInclude]
    internal IReadOnlyDictionary<string, int?[]> Bindings { get; init; }
    [JsonInclude]
    internal bool BindingsSaveFailed { get; init; }
    [JsonInclude]
    internal bool Blood { get; init; }
    [JsonInclude]
    internal bool Shock { get; init; }
    [JsonInclude]
    internal bool PictureSaveFailed { get; init; }
}
