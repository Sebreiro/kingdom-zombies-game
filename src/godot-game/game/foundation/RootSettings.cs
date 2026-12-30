using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Fight.Drawing;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Sound;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>
/// Holds what the player sets on the pages of the menu for this computer. Everything starts with the shipped values.
/// </summary>
internal sealed class RootSettings
{
    internal RootSettings(MainThreadGateway gateway, ControlSettings controls, FightEffects fight)
    {
        gateway.RequireThread();
        _controls = controls;
        Sound = SoundBuses.Open(gateway: gateway);
        Picture = new PictureSettings(defaults: PictureSwitches.ReadDefaults(preferences:
                Godot.FileAccess.GetFileAsBytes(path: "res://" + PictureSwitches.DefaultsPath)),
                apply: switches => (fight.Blood, fight.Shock) = (switches.Blood, switches.Shock));
    }

    /// <summary>Gets the volumes; every player of sounds or music uses their buses.</summary>
    internal SoundSettings Sound { get; }

    /// <summary>Gets the switches of the fight effects.</summary>
    internal PictureSettings Picture { get; }

    /// <summary>Restores what the player set before and keeps the files for later saves.</summary>
    internal void Restore(string directory)
    {
        Sound.Restore(file: new SoundPreferenceFile(directory: directory));
        Picture.Restore(file: new PicturePreferenceFile(directory: directory));
        _controls.Restore(file: new ControlBindingFile(directory: directory));
    }

    private readonly ControlSettings _controls;
}
