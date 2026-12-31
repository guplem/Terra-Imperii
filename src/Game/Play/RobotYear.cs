using Godot;
using Terra.Game.Interface;
using Terra.Play.Build;
using Terra.Play.Cities;
using Terra.Play.Words;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Families;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;
using SimWorld = Terra.Sim.Core.World;
using Tree = Terra.Sim.Terrain.Tree;

namespace Terra.Game.Play;

/// <summary>
/// The robot plays as somebody who knows only the notices. `read-notices LittleFuel,LittleFood 60` does it for 60 minutes of the
/// game: a click on the row, then on the button of the panel, and then on the land or on a free place. It closes each goal.
/// </summary>
internal sealed partial class Robot
{
    // Somebody who plays calmly looks at the list each half minute.
    private const int TicksOfPause = 30 * SimWorld.TicksPerSecond;
    private const int FastSpeed = 30;
    private const int TreesOfWood = 12;
    private const float NearTrees = 9; // metres

    private async Task<bool> DoYear(string[] words)
    {
        if (words[0] != "read-notices")
        {
            return false;
        }
        await ReadNotices(words[1].Split(','), Number(words[2]));
        var log = CityLog.Of(play.World);
        GD.Print($"ROBOT   {play.World.Ours<Citizen>().Count} people; dead of cold {log.DiedOfCold}, of hunger {log.DiedOfHunger}, of thirst {log.DiedOfThirst}; went away {log.Left}");
        return log.DiedOfCold + log.DiedOfHunger + log.DiedOfThirst == 0 ? true : throw new InvalidOperationException("Somebody died of a need.");
    }

    private async Task ReadNotices(string[] kinds, float minutes)
    {
        var end = play.World.Now + (long)(minutes * 60 * SimWorld.TicksPerSecond);
        var done = new HashSet<string>();
        while (play.World.Now < end)
        {
            while (Part("GoalClose") is not null || Part("HintSkip") is not null)
            {
                await Click("click", Place(Part("GoalClose") is null ? "part:HintSkip" : "part:GoalClose"));
                await Seconds(0.5f);
            }
            foreach (var kind in kinds)
            {
                if (NoticeRows(kind).Count > 0)
                {
                    await Answer(kind, done);
                    break;
                }
            }
            await GoOn();

            // The list keeps a row that is over while the pointer is on it.
            await Move(GetViewport().GetVisibleRect().GetCenter());
            play.Clock.Speed = FastSpeed;
            var next = Math.Min(end, play.World.Now + TicksOfPause);
            while (play.World.Now < next)
            {
                await Frames(1);
            }
            play.Clock.Speed = 1;
        }
    }

    // A place that a click filled once gets no second person from it, as a calm player does.
    private async Task Answer(string kind, HashSet<string> done)
    {
        await Click("click", Place($"notice:{kind}"));
        await Seconds(0.5f);
        var row = (NoticeRows(kind) is [var first, ..] ? first : null)?.Notice;
        if (row is null || play.Selection.Items is not [var thing] || play.StepOf(thing) is not { } step || Part("NextStep") is null
            || step.Why != row.Text || (step.Kind is StepKind.Look or StepKind.Importance && !done.Add($"{step.Kind}{step.Thing}{step.Build}")))
        {
            return;
        }
        GD.Print($"ROBOT   {CityWords.Date(play.Texts, play.World.Now)}, minute {play.World.Now / (60 * SimWorld.TicksPerSecond)}: \"{row.Line}\" -> [{step.Text}] {row.Text}");
        await Click("click", Place("part:NextStep"));
        await Seconds(1);
        if (step.Kind == StepKind.Build && step.Build is { } type)
        {
            await Build(type);
        }
        else if (step.Kind == StepKind.Look && Part("FreeJob*") is not null)
        {
            await Click("click", Place("part:FreeJob*"));
        }
    }

    private async Task Build(BuildingType type)
    {
        if (play.Mode != Mode.Placing)
        {
            throw new InvalidOperationException($"The button gave no {type} to the hand.");
        }
        var start = Cell.Of(play.World.All<SimLand>()[0].Component.Start);
        var near = BuildingKinds.RoleOf(type) == Role.Wood ? Wood(start) : new(start.C + 8, start.R + 8);
        var place = $"place:{type}:{near.C - start.C},{near.R - start.R}";
        play.Camera.GoTo(Ground(place));
        await Seconds(1);
        await Click("click", Place(place));
        await Seconds(0.5f);
        await Press("Esc", 2);
        await Seconds(0.5f);
    }

    // The nearest trees that are a wood, and no lonely tree.
    private Cell Wood(Cell from)
    {
        Position[] trees = [.. play.World.All<Tree>().Select(item => play.World.Get<Position>(item.Entity))];
        return Cell.Of(trees.OrderBy(tree => Cell.Of(tree) is var cell ? Math.Abs(cell.C - from.C) + Math.Abs(cell.R - from.R) : 0)
            .First(tree => trees.Count(other => new Vector2((other.X - tree.X) / 1000f, (other.Z - tree.Z) / 1000f).Length() < NearTrees) >= TreesOfWood));
    }
}
