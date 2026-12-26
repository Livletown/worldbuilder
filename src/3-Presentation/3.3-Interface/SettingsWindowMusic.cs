// SettingsWindowMusic.cs (subset 3.3 Interface)
//
// WHAT: the page "Music" of the settings window: on or off, how loud,
// random order, and who made the music.
// WHY: whoever wants silence looks in the settings first. The page drives
// the same player as the buttons of the main window (MusicControl.cs), which
// keeps its own choices (music-settings.json), so both always agree.

using Avalonia.Controls;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The page "Music" of the settings window (see the file header).</summary>
public sealed partial class SettingsWindow
{
    private Control MakeMusicPage()
    {
        StackPanel page = MakePage("Music");
        CheckBox on = new CheckBox { Content = "Play music" };
        CheckBox shuffle = new CheckBox { Content = "Random order" };
        Slider volume = new Slider { Minimum = 0, Maximum = 100, Width = 220 };
        Button credits = new Button { Content = "Credits..." };
        page.Children.Add(InfoButton.Beside(on, "Also plays by itself at the next start, unless it was off when the app was closed."));
        page.Children.Add(Field("Volume", volume));
        page.Children.Add(shuffle);
        page.Children.Add(credits);

        // Shows what the player does now, also after a click on the buttons of the main window.
        bool showing = false;
        void ShowNow()
        {
            showing = true;
            on.IsChecked = music!.IsPlaying;
            shuffle.IsChecked = music.Shuffle;
            volume.Value = music.Volume * 100;
            showing = false;
        }

        ShowNow();
        page.AttachedToVisualTree += (sender, e) => music!.Changed += ShowNow;
        page.DetachedFromVisualTree += (sender, e) =>
        {
            music!.Changed -= ShowNow;
            music.Save();  // the volume, saved once and not at each step of the slider
        };
        on.Click += (sender, e) => music!.PlayOrPause();
        shuffle.Click += (sender, e) => music!.Shuffle = shuffle.IsChecked == true;
        volume.ValueChanged += (sender, e) =>
        {
            if (!showing)
            {
                music!.Volume = volume.Value / 100;
            }
        };
        credits.Click += (sender, e) => _ = MusicControl.ShowCreditsAsync(this);  // nobody waits for the credits to be read
        return page;
    }
}
