using Godot;
using Terra.Game.Audio;
using Terra.Game.Interface;
using Terra.Game.Shell;
using Terra.Play.Hearing;

namespace Terra.Game.Saves;

/// <summary>The page of the loudness. A slider works at once, and lets its channel sound when the player lets go.</summary>
internal abstract partial class MenuLayer
{
    private const float SoundNameWidth = 170;

    // A key moves a slider in steps. The sample waits until the last one.
    private const double SecondsToSample = 0.4;

    protected void ShowSound()
    {
        // Here the horn leaves the music as it is, because the player judges how loud all is together.
        SettingsPage("menu.sounds",
        [
            Loudness("All", choice => choice.All, (choice, loud) => choice with { All = loud }, () => Sounds.Play(CityLook.GoodNews with { Dip = 0 })),
            Loudness("Music", choice => choice.Music, (choice, loud) => choice with { Music = loud }, MusicPlayer.EndRest),
            Loudness("Sounds", choice => choice.Sounds, (choice, loud) => choice with { Sounds = loud }, () => Sounds.Play(Sound.Hammer)),
            Loudness("Nature", choice => choice.Nature, (choice, loud) => choice with { Nature = loud }, () => Sounds.Play(Sound.Blackbird)),
            Style.Row(
                Style.Near,
                Switch("menu.music", SoundSwitch.IsMusicOff, SoundSwitch.TurnMusic),
                Switch("menu.sound", SoundSwitch.IsAllOff, SoundSwitch.TurnAll)),
        ]);
    }

    private StoneButton Switch(string key, bool isOff, Action turn) =>
        ChoiceStrip.Explain(new StoneButton(key, Texts[key, IsOn(isOff)], () => Mute(key, turn), Style.Name), () => new(Texts["menu.sounds"], Texts["sounds.help"]));

    private static string IsOn(bool isOff) => Texts[isOff ? "menu.off" : "menu.on"];

    private void Mute(string key, Action turn)
    {
        turn();
        Go(ShowSound);
        Stay(key);
    }

    private HBoxContainer Loudness(string name, Func<SoundChoice, int> now, Func<SoundChoice, int, SoundChoice> with, Action sample)
    {
        var label = Style.Text(Texts[$"sounds.{name}"], Style.Lead);
        label.CustomMinimumSize = new(SoundNameWidth, 0);
        var value = Style.Text(Texts["sounds.value", now(SoundSwitch.Loudness)], Style.Lead, Style.SoftInk);
        value.CustomMinimumSize = new(56, 0);
        value.HorizontalAlignment = HorizontalAlignment.Right;
        var slider = new StoneSlider($"sounds.{name}", now(SoundSwitch.Loudness));
        var wait = new Godot.Timer { OneShot = true, WaitTime = SecondsToSample };
        slider.AddChild(wait);
        var isHeld = false;
        void Finish()
        {
            SoundSwitch.Keep();
            sample();
        }
        slider.DragStarted += () => isHeld = true;
        slider.DragEnded += isChanged =>
        {
            isHeld = false;
            if (isChanged)
            {
                wait.Stop();
                Finish();
            }
        };
        slider.ValueChanged += loud =>
        {
            var (wasMusicOff, wasAllOff) = (SoundSwitch.IsMusicOff, SoundSwitch.IsAllOff);
            SoundSwitch.Change(with(SoundSwitch.Loudness, (int)loud));
            value.Text = Texts["sounds.value", (int)loud];
            if ((wasMusicOff, wasAllOff) != (SoundSwitch.IsMusicOff, SoundSwitch.IsAllOff))
            {
                NameMutes();
            }
            if (!isHeld)
            {
                wait.Start();
            }
        };
        wait.Timeout += Finish;

        // The page can go before the timer ends, or with the knob still in the hand.
        slider.TreeExiting += () =>
        {
            if (isHeld || !wait.IsStopped())
            {
                SoundSwitch.Keep();
            }
        };
        var row = Style.Row(10, label, slider, value);
        row.CustomMinimumSize = new(ChoicesWidth, 0);
        row.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return row;
    }

    // The slider in the hand must stay, so only the words of the two buttons change.
    private void NameMutes()
    {
        foreach (var button in _middle.FindChildren("*", owned: false).OfType<StoneButton>())
        {
            button.Text = button.Key switch
            {
                "menu.music" => Texts["menu.music", IsOn(SoundSwitch.IsMusicOff)],
                "menu.sound" => Texts["menu.sound", IsOn(SoundSwitch.IsAllOff)],
                _ => button.Text,
            };
        }
    }
}
