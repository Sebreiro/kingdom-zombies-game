using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Fight.Drawing;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Sound;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>
/// Holds what a player sets on the pages of the menu: the volumes, the switches of the picture and the buttons of the
/// chosen profile. Everything starts with the shipped values.
/// </summary>
internal sealed class RootSettings
{
    internal RootSettings(MainThreadGateway gateway, ControlSettings controls, FightEffects fight)
    {
        gateway.RequireThread();
        _gateway = gateway;
        _controls = controls;
        Sound = SoundBuses.Open(gateway: gateway);
        Picture = new PictureSettings(defaults: RootClientFiles.Picture(gateway: gateway),
                apply: switches => (fight.Blood, fight.Shock) = (switches.Blood, switches.Shock));
    }

    /// <summary>Gets the volumes; every player of sounds or music uses their buses.</summary>
    internal SoundSettings Sound { get; }

    /// <summary>Gets the switches of the fight effects.</summary>
    internal PictureSettings Picture { get; }

    /// <summary>
    /// Restores all settings in the folder of a profile. In the folder above the profiles stand the files that all of
    /// them shared. They are only read.
    /// </summary>
    internal void Restore(string directory)
    {
        string shared = RootPlaces.ProfileDirectory();
        Sound.Restore(file: new SoundPreferenceFile(directory: directory, shared: shared));
        Picture.Restore(file: new PicturePreferenceFile(directory: directory, shared: shared));
        _controls.Restore(file: new ControlBindingFile(directory: directory, shared: shared),
                defaults: RootClientFiles.Buttons(gateway: _gateway));
    }

    private readonly MainThreadGateway _gateway;
    private readonly ControlSettings _controls;
}
