using Godot;
using Terra.Sim.Cheats;
using Terra.Game.Curtains;
using Terra.Game.Achievements;
using Terra.Game.Audio;
using Terra.Game.Benchmark;
using Terra.Game.Interface;
using Terra.Game.Saves;
using Terra.Game.Shell;
using Terra.Play.Build;
using Terra.Play.Keys;
using Terra.Play.Setup;
using Terra.Sim.Achievements;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;

namespace Terra.Game.Play;

/// <summary>What the robot does with saves and menus.</summary>
internal sealed partial class Robot
{
    private static (long Tick, ulong Hash) _remembered;
    private static int _openings;

    private async Task<bool> DoSave(string[] words)
    {
        switch (words[0])
        {
            case "remember":
                _remembered = (play.World.Now, play.Clock.Whole.StateHash());
                _openings = MusicPlayer.Openings;
                return true;
            case "disk":
                Disk(words[1] == "full");
                return true;
            case "damage":
                // One wrong byte in the city of the newest save. Its header stays good.
                var newest = Session.Folder.Newest!.Path;
                var bytes = File.ReadAllBytes(newest);
                bytes[^100] ^= 0x55;
                File.WriteAllBytes(newest, bytes);
                return true;
            case "file":
                // Chooses the one place where a robot exports a save, or takes it from. `file .json` is for the achievements.
                var dialog = GetTree().Root.FindChildren("*", owned: false).OfType<FileDialog>().Single(window => window.Visible);
                dialog.EmitSignal(FileDialog.SignalName.FileSelected, $"{Session.Folder.Path}-copy{(words.Length > 1 ? words[1] : ".terra")}");
                await Frames(4);
                return true;
            case "close":
                // As the X of the window.
                GetTree().Root.PropagateNotification((int)NotificationWMCloseRequest);
                await Frames(4);
                return true;
            case "reload":
                // The next game comes. This robot goes away with its scene.
                await Seconds(60);
                throw new InvalidOperationException("The other game did not come.");
            default:
                return false;
        }
    }

    // A file in the place of the folder: each save fails, as on a full disk.
    private static void Disk(bool isFull)
    {
        var folder = Session.Folder.Path;
        if (isFull)
        {
            Directory.CreateDirectory(folder);
            Directory.Move(folder, $"{folder}-away");
            File.WriteAllText(folder, "");
            return;
        }
        File.Delete(folder);
        Directory.Move($"{folder}-away", folder);
    }

    private bool? IsSaveTrue(string what, string key, int number) => what switch
    {
        "waits" => Waiting.Drafts(play.World).Count >= number,
        "players" => (play.Party?.Players.Count ?? 0) == number,
        "cities" => Of<StoneButton>().Count(button => button.Key == "together.join-row" && !button.Disabled) >= number,
        "waiting-for" => (play.Party?.WaitingFor.Count ?? 0) == number,
        "passages" => Passage.Count == number,
        "curtains" => Passage.Curtains == number,
        "writing" => Shell.Keyboard.IsWriting == (number > 0),
        "cheated" => (CheatRules.Of(play.World) is not null) == (number > 0),
        "skipped" => Session.Folder.HidesNewer == (number > 0),
        "key-of" => play.Texts.KeyOf(KeyActions.Named(key.Split('=')[0])!) == key.Split('=')[1],
        "letters" => Letters.Choice.ToString() == key,
        "loud" => SoundSwitch.Loudness.Music == number,
        "music" => (MusicPlayer.Piece ?? "none").Contains(key, StringComparison.Ordinal),

        // The music goes on since `remember`. Its piece can be over on a slow computer.
        "same-music" => MusicPlayer.Openings == _openings,
        "lowered" => AudioBuses.IsMusicLowered == (number > 0),
        "quality" => Picture.Choice.Shown.ToString() == key,
        "screen" => Picture.Choice.IsFullScreen == (key == "full"),
        "limit" => Engine.MaxFps == number,
        "trip" => Of<TripRun>().Any() == (number > 0),
        "trip-end" => Of<TripRun>().Any(trip => trip.IsEnding),
        "result" => Of<ResultPage>().Any() == (number > 0),
        "saves" => Session.Folder.List().Count == number,
        "earned" => play.World.All<Earned>().Count >= number,
        "reward" => Of<RewardView>().Any(view => view.IsShowing) == (number > 0),
        "profile" => PlayerProfile.Keeper.Now.Count >= number,

        // `says:achievements.exported`: these words are on the screen, up to their first value.
        "says" => play.Texts[key].Split('{')[0] is var words && Of<Label>().Any(label => label.IsVisibleInTree() && label.Text.Split('\n').Any(line => line.StartsWith(words, StringComparison.Ordinal))),
        "same" => (play.World.Now, play.Clock.Whole.StateHash()) == _remembered,
        "played" => GetParent<GameView>().IsPlayed == (number > 0),
        "saved" => GetParent().GetChildren().OfType<SaveKeeper>().Single().Written >= number,
        "drawn" => Of<LandMap>().Any(map => map.Drawn == key),
        "region" => Of<RegionView>().Any(view => view.Drawn == (key == "none" ? "" : key)),
        "chosen" => Of<LandCard>().Any(card => card.IsChosen && card.Place == key),
        "place" => NewGame.Maps.FirstOrDefault(IsHere) == (key == "none" ? null : key),
        // `land:4711`: this new land, and not only its number.
        "land" => GameChoices.Of(play.World) is { Place: "", Number: var chosen } && $"{chosen}" == key && play.World.All<SimLand>()[0].Component.ToString() == NewGame.Create(GameChoices.Land(chosen) with { Scale = GameChoices.Of(play.World)!.Scale }, []).All<SimLand>()[0].Component.ToString(),
        "number" => MapNumber == key,
        "other-number" => MapNumber.Length > 0 && MapNumber != key,
        "others" => (play.World.All<City>() is { Count: > 0 } cities ? string.Join(',', cities.Select(item => Culture.Of(play.World, item.Entity.Id))) : "none") == key,
        "scale" => $"{GameChoices.Of(play.World)?.Scale}" == key,
        "materials" => $"{GameChoices.Of(play.World)?.Materials}" == key,

        // `imperium:12`: how the name of the imperium begins.
        "imperium" => play.Imperium.StartsWith(key, StringComparison.Ordinal),
        "option" => Of<SetupRow>().Any(row => row.Shows(key)) || Of<CityCards>().Any(cards => cards.Shows(key)),

        // `on-map:secret,known,3`: what the map of a new game shows of each neighbor. A number is only there when the player chose it.
        "on-map" => Of<LandMap>().Any(map => map.Room is not null && string.Join(',', map.Seen.Zip(map.Chosen, (seen, chosen) => seen is null ? "secret" : seen == chosen ? $"{seen}" : "known")) == key),

        // `moves:2`: a click on a number of the map moves neighbor 2.
        "moves" => Of<LandMap>().Any(map => map.Marks.Mover == number - 1),

        // `lives-on:2=3`: the city of neighbor 2 really stands on place 3. `lives-on:1!3`: it stands on another place.
        "lives-on" => key.Split('=', '!').Select(int.Parse).ToArray() is [var who, var there]
            && LandPreview.Of(GameChoices.Of(play.World)!).NumberOf(play.World.All<City>().ElementAt(who - 1).Component.Middle) == there != key.Contains('!'),

        // `keyboard:menu.neighbors.add`: the part of a menu that has the keyboard. With no name, it is any part.
        "keyboard" => GetViewport().GuiGetFocusOwner() is { } holder && holder.IsVisibleInTree() && (key == "keyboard" || MenuLayer.RobotName(holder) == key),

        // `skills:Easy,Hard`: how well each neighbor plans, in their order.
        "skills" => string.Join(',', play.World.All<City>().Select(item => play.World.Get<Leadership>(item.Entity).Skill)) == key,
        "civilization" => Culture.Of(play.World).ToString() == key,
        "opened" => WebLink.Last == key,

        // `sends:VersionMark`: the last link has these words, such as an answer in a report.
        "sends" => Uri.UnescapeDataString(WebLink.LastAddress).Contains(key.Replace('_', ' '), StringComparison.Ordinal),
        "menu" => GetTree().Root.FindChildren("*", owned: false).OfType<MenuLayer>().Any(menu => menu.IsOpen) == (number > 0),
        _ => null,
    };

    // The field on the page of a new game.
    private string MapNumber => Of<LineEdit>().SingleOrDefault(line => MenuLayer.RobotName(line) == "setup.number")?.Text ?? "";

    private bool IsHere(string map)
    {
        var (land, real) = (play.World.All<SimLand>()[0].Component, NewGame.Create(GameChoices.At(map), []).All<SimLand>()[0].Component);
        return (land.Columns, land.Start) == (real.Columns, real.Start);
    }

    private IEnumerable<T> Of<T>()
        where T : Node => GetTree().Root.FindChildren("*", owned: false).OfType<T>();

    private Vector2 MenuButton(string key) =>
        GetTree().Root.FindChildren("*", owned: false).OfType<Control>().LastOrDefault(part => MenuLayer.RobotName(part) == key && part.IsVisibleInTree())?.GetGlobalRect().GetCenter()
        ?? throw new InvalidOperationException($"No menu has {key}.");
}
