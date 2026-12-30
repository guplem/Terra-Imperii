using System.Globalization;
using Godot;
using Terra.Game.Play;
using Terra.Game.Shell;
using Terra.Net.Sharing;
using Terra.Play.Achievements;
using Terra.Play.Cities;
using Terra.Play.Keys;
using Terra.Play.Saves;
using Terra.Play.Wishes;
using Terra.Sim.Citizens;
using Terra.Sim.Orders;
using Terra.Sim.Saves;
using Terra.Sim.Work;

namespace Terra.Game.Saves;

/// <summary>
/// Saves the city: by itself every five minutes and at the end, and at once with a key. After a save that failed, it tries
/// again soon. `--save-every=20` gives other seconds, for a test.
/// </summary>
internal sealed partial class SaveKeeper(PlayState play, Start start, Rewards rewards) : Node
{
    private const double SecondsForPicture = 2;
    private const double SecondsToTryAgain = 60;
    private const int TriesAtTheEnd = 2;

    private readonly Saver _saver = new(Session.Folder, start.File is { } file ? (start.World.Moment, file) : null);
    private readonly double _every = double.Parse(Arguments.Value("save-every") ?? "300", CultureInfo.InvariantCulture);
    private readonly bool _isByItself = start.Turns is not Guest && (Session.IsForPlayer || Arguments.Value("save-every") is not null);
    private double _played = start.Header.Played;
    private double _sinceSave;
    private Task<byte[]>? _picture;

    public SaveKeeper()
        : this(null!, null!, null!)
    {
    }

    /// <summary>The number of files that are complete. A robot asks it.</summary>
    public int Written { get; private set; }

    /// <summary>The speed of the player, while a menu holds the time. 0 is a pause.</summary>
    public int? HeldSpeed { get; set; }

    public override void _Ready()
    {
        play.Hints.State = start.Header.Hints;
        play.HasGoals = !start.Header.Hints.EndsWith('-');
        play.Wishes = new(start.Header.Wish);
        play.Pins = new(start.Header.Pins);
        play.NoticeRows = new(start.Header.Notices);
        play.Menu.Saved = start.Header.MenuStage;
        if (start is { Turns: null, Header.Speed: 0 })
        {
            play.PausedWords = "saves.paused";
        }
        if (start.Turns is Guest)
        {
            // The others still play here, and each one leads the own body.
            return;
        }
        foreach (var (person, _) in play.World.All<Controlled>())
        {
            // The player was this person when the city was saved. Nobody leads the body now.
            play.Clock.Give(new ReleaseControl(person.Id));
        }
    }

    public override void _Process(double delta)
    {
        _played += play.Clock.IsPaused ? 0 : delta;
        _sinceSave += delta;
        if (_isByItself && _sinceSave >= _every)
        {
            SaveByItself();
        }
        while (_saver.TryTake(out var result))
        {
            Tell(result);
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false } key && Keyboard.Is(key, KeyActions.Save))
        {
            Save();
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _ExitTree() => _saver.Dispose();

    /// <summary>Keeps the picture of this moment, before a menu covers the city.</summary>
    public void TakePicture() => _picture = Photo(() => SmallPicture.Take(GetViewport()));

    public void ForgetPicture() => _picture = null;

    public void Save()
    {
        if (start.Turns is Guest)
        {
            play.Say(play.Texts["together.host-saves", play.Party!.Players[0].Name]);
            return;
        }
        Write(SaveKind.Own, null);
    }

    public void Export(string target) => Write(SaveKind.Own, target);

    /// <summary>
    /// Saves the last moment and waits for the disk. Use it before the game closes. For another city, use
    /// <see cref="FinishSoftly"/>. It is false when
    /// the player would lose something: then ask first.
    /// </summary>
    public bool Finish()
    {
        _saver.Wait();
        for (var i = 0; i < TriesAtTheEnd && !IsSafe; i++)
        {
            _picture ??= Photo(() => Task.FromResult(SmallPicture.TakeNow(GetViewport())));
            SaveByItself();
            _saver.Wait();
        }
        return IsSafe;
    }

    /// <summary>The same, but the picture goes on while the disk works.</summary>
    public async Task<bool> FinishSoftly()
    {
        if (play.Clock.IsShared)
        {
            // A shared city never stands still, so each save would be older than the city.
            return Finish();
        }
        for (var i = 0; ; i++)
        {
            while (_saver.IsBusy)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            if (IsSafe || i == TriesAtTheEnd)
            {
                return IsSafe;
            }
            _picture ??= Photo(() => SmallPicture.Take(GetViewport()));
            SaveByItself();
        }
    }

    /// <summary>The city of this moment, for a new scene with another language.</summary>
    public Start Now() => new(play.Clock.Whole.Copy([]), Header(), File: _saver.FileOf(play.Clock.Whole), SavedChoices: Saved);

    // A save that failed leaves the old choices on the disk.
    private (string Wins, string Wish, string Pins, int MenuStage, string Notices) Saved => _saver.Saved?.Choices ?? start.SavedChoices ?? start.Header.Choices;

    // After an error the city may be broken, so it must not replace a good save. A paused city can have new orders,
    // and the player can see a win there.
    private bool IsSafe => !_isByItself || play.Problem is not null || (_saver.IsSafe(play.Clock.Whole) && Saved == (rewards.Wins, play.Wishes.State, play.Pins.State, play.Menu.Saved, play.NoticeRows.Marks));

    private void SaveByItself()
    {
        _sinceSave = 0;
        if (!IsSafe)
        {
            Write(SaveKind.Auto, null);
        }
    }

    private void Write(SaveKind kind, string? target)
    {
        var picture = _picture ?? Photo(() => SmallPicture.Take(GetViewport()));
        _saver.Save(kind, play.Clock.Whole, Header(), () => picture.Wait(TimeSpan.FromSeconds(SecondsForPicture)) ? picture.Result : [], target);
    }

    // Without a picture, the save is still good. The end of the work never needs the main thread, which can wait for it.
    private static async Task<byte[]> Photo(Func<Task<byte[]>> take)
    {
        try
        {
            return await take().ConfigureAwait(false);
        }
        catch (Exception error)
        {
            GD.PushWarning($"The save has no picture: {error}");
            return [];
        }
    }

    /// <summary>What a save of this moment tells about the city and its player.</summary>
    public SaveHeader Header() => new()
    {
        City = start.Header.City,
        Imperium = start.Header.Imperium,
        Version = Hud.Version,
        SavedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        Played = (long)_played,
        People = play.World.Ours<Citizen>().Count,
        View = play.Camera.View.ToString(),
        Hints = play.Hints.State + (play.HasGoals ? "" : "-"),
        Wins = rewards.Wins,
        Wish = play.Wishes.State,
        Pins = play.Pins.State,
        Notices = play.NoticeRows.Marks,
        MenuStage = play.Menu.Saved,
        Speed = HeldSpeed ?? (play.Clock.IsPaused ? 0 : play.Clock.Speed),
    };

    private void Tell(SaveResult result)
    {
        if (result.Error is { } error)
        {
            GD.PushWarning($"The city was not saved: {error}");
            play.Say(play.Texts[result.Target is null ? "saves.failed" : "saves.export-failed"]);
            _sinceSave = Math.Max(_sinceSave, _every - SecondsToTryAgain);
            return;
        }
        Written++;
        if (result.Kind == SaveKind.Own)
        {
            play.Say(play.Texts[result.Target is null ? "saves.done" : "saves.exported"]);
        }
    }
}
