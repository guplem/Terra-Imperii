using Godot;
using Terra.Game.Saves;
using Terra.Play.Cities;
using Terra.Play.Stories;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Lives;

namespace Terra.Game.Play;

/// <summary>What the robot does and asks about the story of one life.</summary>
internal sealed partial class Robot
{
    private bool _closesWins;

    // `picture off` lasts until `picture on`, and not only until the end of its step.
    private bool _isDark;

    // `pass 10000` waits for so many ticks of the rules.
    // `catch told 60` stops the time and selects somebody of `LifePlace`.
    // `pause on` presses the key of the pause until the time stands still, and `pause off` until it runs.
    // `wins off` closes the page of a win when it opens during a wait.
    // `back` presses Esc until no building waits for its place. One time more would open the menu.
    // `picture off` leaves the land and the houses out: a long game needs all the power of the machine for the rules. The panels stay.
    private async Task<bool> DoLife(string[] words)
    {
        switch (words[0])
        {
            case "pass":
                for (var end = play.World.Now + (long)Number(words[1]); play.World.Now < end;)
                {
                    if (play.Clock.IsPaused && !_closesWins)
                    {
                        throw new InvalidOperationException("The time stands still.");
                    }
                    await GoOn();
                    await Frames(2);
                }
                return true;
            case "catch":
                // The nearest one can be far from the picture, so the camera goes there first. After the pause, a tree or a
                // house can still hide the body. Then it tries the next one a moment later.
                for (var (last, turn) = (_passed + Number(words[2]), 0); ; turn++)
                {
                    await Until($"{words[1]}", (float)(last - _passed));
                    var all = Candidates(words[1]).ToList();
                    play.Camera.GoTo(At(all[turn % all.Count].Id));
                    await Seconds(0.8f);
                    await Pause(true);
                    await Seconds(0.5f);
                    if (LifePlace(words[1]) is not null)
                    {
                        await Click("click", Place(words[1]));
                        await Frames(8);
                        if (play.Selection.Items is [var only] && Candidates(words[1]).Any(person => person.Id == only))
                        {
                            return true;
                        }
                    }
                    await Pause(false);
                }
            case "pause":
                await Pause(words[1] == "on");
                return true;
            case "back":
                while (play.Mode != Mode.Normal)
                {
                    await Press("Escape", 2);
                }
                return true;
            case "wins":
                _closesWins = words[1] == "off";
                return true;
            case "picture":
                _isDark = words[1] == "off";
                GetViewport().Disable3D = _isDark;
                return true;
            default:
                return false;
        }
    }

    // The page of a win stops the time.
    private async Task GoOn()
    {
        if (_closesWins && play.Clock.IsPaused && GetTree().Root.FindChildren("*", owned: false).OfType<Control>().Any(part => MenuLayer.RobotName(part) == "menu.win.go-on" && part.IsVisibleInTree()))
        {
            await Seconds(1.2f);
            await Click("click", Place("menu.win.go-on"));
        }
    }

    private async Task Pause(bool isWanted)
    {
        while (play.Clock.IsPaused != isWanted)
        {
            GD.Print($"ROBOT   the time {(isWanted ? "stops" : "goes on")} at tick {play.World.Now}");
            await Press("Space", 2);
        }
    }

    // `small-child` (a child of the city below four years, with no mark), `told` (a person whom the player marked as a
    // child, and who has a whole story now, from the birth to the first child) and `grave` (the newest one). A click finds each of them. The nearest one to the middle of the
    // picture comes first, because a panel can hide the others.
    private Vector2? LifePlace(string what)
    {
        var world = play.World;
        var found = what == "grave"
            ? world.All<Grave>().Where(item => item.Component.IsLaid && world.Has<Position>(item.Entity)).Select(item => item.Entity).LastOrDefault()
            : Candidates(what).FirstOrDefault(CanClick);
        if (found.Id != 0 && shown(found.Id) is { } drawn)
        {
            _floor = drawn.Y;
            return new(drawn.X, drawn.Z);
        }
        return found.Id == 0 ? null : At(found.Id);
    }

    private IEnumerable<Entity> Candidates(string what) => (Who(what) is { } isWanted ? Those(isWanted) : what == "told" ? Told() : play.World.Ours<Citizen>()
        .Where(item => Body.Age(item.Component, play.World.Now) < 4 && !play.World.Has<Remembered>(item.Entity) && Said(item.Entity.Id, "Born").Any())
        .Select(item => item.Entity)).OrderBy(Off);

    private float Off(Entity person) => At(person.Id).DistanceTo(play.Camera.Target);

    // `meets:grave` (this place exists), `small-child`, `told`, `remembered:3` (so many people have the mark), `aged:15` (one of them has this age), and
    // `reads:Worked`: the open panel says this event of the selected life.
    private bool? Story(string[] parts, int number) => parts[0] switch
    {
        "meets" => LifePlace(parts[1]) is not null,
        "small-child" or "told" => Candidates(parts[0]).Any(),
        _ when Who(parts[0]) is { } isWanted => Those(isWanted).Any(),
        "remembered" => play.World.Ours<Remembered>().Count == number,
        "aged" => play.World.Ours<Remembered>().Any(item => Body.Age(play.World.Get<Citizen>(item.Entity), play.World.Now) >= number),
        "reads" => play.Selection.Items is [var only] && Part("Story") is { } story
            && Said(only, parts[1]).ToList() is var said && story.GetChildren().OfType<Label>().Any(label => said.Contains(label.Text)),
        _ => null,
    };

    private IEnumerable<string> Said(int person, string what) => Terra.Sim.Lives.Life.Of(play.World, new(person)).Lines
        .Where(line => $"{line.Event}" == what).Select(line => StoryWords.Say(play.World, play.Texts, person, line));

    private IEnumerable<Entity> Told() => play.World.Ours<Remembered>().Select(item => item.Entity).Where(person =>
        StoryWords.InBrief(play.World, play.Texts, person.Id) is var story
        && ((string[])["Born", "Worked", "Married", "HadChild"]).All(what => Said(person.Id, what).Any(story.Contains)));
}
