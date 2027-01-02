using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Multiplayer.Abstractions;

namespace KingdomZombies.Foundation.Menu;

/// <summary>Publishes local identities only after exclusive atomic storage succeeds.</summary>
internal sealed class LocalProfileService : IIdentityService
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LocalProfileService"/> class. A new profile gets its first name
    /// from <paramref name="copy"/>. After that the name is data of the profile.
    /// </summary>
    public LocalProfileService(string directory, FoundationCampCopy copy, Action<string, string>? publish = null)
    {
        _copy = copy;
        _storage = new LocalProfileStorage(directory: directory, publish: publish);
    }

    public IReadOnlyList<PlayerProfile> Profiles => Array.AsReadOnly(array: _profiles);
    public PlayerProfile? Selected { get; private set; }
    public string FailureReason { get; private set; } = "";

    public bool Load()
    {
        return Execute(operation: "load", value: "");
    }

    public bool Create()
    {
        return Execute(operation: "create", value: "");
    }

    public bool Choose(string playerId)
    {
        return Execute(operation: "select", value: playerId);
    }

    /// <summary>
    /// Gives the present profile a name. A name of which nothing shows is refused like an empty one, because the file
    /// of the profiles is refused with such a name in it.
    /// </summary>
    public bool Rename(string displayName)
    {
        if (string.IsNullOrWhiteSpace(value: FoundationDisplay.Line(value: displayName)))
        {
            FailureReason = "menu.profile.name-needed";
            return false;
        }

        return Execute(operation: "rename", value: displayName);
    }

    /// <summary>
    /// Gets the folder of the settings of a profile, or null when the ID is not exactly 32 digits in small letters. No
    /// other text of the profile file may become a part of a path.
    /// </summary>
    internal static string? Folder(string directory, string playerId)
    {
        return playerId.Length == IdDigits && playerId.All(predicate: char.IsAsciiHexDigitLower)
                ? Path.Combine(path1: directory, path2: playerId) : null;
    }

    private const int IdDigits = 32;
    private readonly FoundationCampCopy _copy;
    private readonly LocalProfileStorage _storage;
    private PlayerProfile[] _profiles = [];

    private bool Execute(string operation, string value)
    {
        try
        {
            using FileStream writer = _storage.Lock();
            (PlayerProfile[] profiles, string selected) = Read(operation: operation);
            if (operation is "create" || profiles.Length == 0)
            {
                int ordinal = profiles.Length == 0 ? 1 : checked(profiles.Max(selector: p => p.Ordinal) + 1);
                var created = new PlayerProfile(playerId: Guid.NewGuid().ToString(format: "N"),
                        displayName: _copy.Format(id: "menu.profile.default", arguments:
                                CampCopyArgument.Integer(name: "number", value: ordinal)),
                        ordinal: ordinal);
                profiles = [.. profiles, created];
                selected = created.PlayerId;
            }

            selected = operation is "select" ? value : selected;
            PlayerProfile current = profiles.Single(predicate: p => StringComparer.Ordinal.Equals(
                    x: p.PlayerId, y: selected));
            if (operation is "rename")
            {
                current = new PlayerProfile(playerId: current.PlayerId, displayName: value, ordinal: current.Ordinal);
                profiles = [..profiles.Select(selector: p => StringComparer.Ordinal.Equals(x: p.PlayerId, y: selected)
                        ? current : p)];
            }

            if (operation is not "load" || !_storage.Exists)
            {
                _storage.Write(profiles: profiles, selected: selected);
            }

            _profiles = profiles;
            Selected = current;
            FailureReason = "";
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException
                or System.Text.Json.JsonException or InvalidOperationException or ArgumentException
                or KeyNotFoundException or FormatException)
        {
            FailureReason = operation is "load" ? "menu.profile.load-failed" : "menu.profile.save-failed";
            if (operation is "load")
            {
                Selected = null;
                _profiles = [];
            }

            return false;
        }
    }

    private (PlayerProfile[] Profiles, string Selected) Read(string operation)
    {
        try
        {
            return _storage.Read();
        }
        catch (Exception error) when (operation is "create" && error is (InvalidDataException
                or System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException
                or FormatException))
        {
            _storage.PreserveCorrupt();
            return ([], "");
        }
    }
}
