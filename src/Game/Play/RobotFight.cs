using System.Globalization;
using Godot;
using Terra.Play.Cities;
using Terra.Play.Fights;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Paths;
using Terra.Sim.Work;

namespace Terra.Game.Play;

/// <summary>How the robot fights in a body, and what it asks about a war.</summary>
internal sealed partial class Robot
{
    private const float Near = 1.9f;
    private const float Close = 4;
    private int _hits;
    private long _lastHit;

    // `fight 60`: goes to the nearest enemy and strikes with the left button, for at most so many seconds. `fight 60 2` ends after two hits. It holds the shield when an enemy strikes.
    // `attack 60` clicks an enemy. `recruit 5` selects our best fighters, and `army` our soldiers, or `army 1` the healthiest one with a sword or a spear. `button right 1`: holds a button of the mouse so many seconds.
    private async Task<bool> DoFight(string[] words)
    {
        switch (words[0])
        {
            case "fight":
                await Fight(Number(words[1]), words.Length > 2 ? (int)Number(words[2]) : int.MaxValue);
                return true;
            case "attack":
                // The right button on an enemy. All move, and a tree can come between, so the hand tries again.
                for (var last = _passed + Number(words[1]); _answer != "order.attack"; await Frames(3))
                {
                    if (_passed > last)
                    {
                        throw new InvalidOperationException("No click met an enemy.");
                    }
                    if (IsTrue("clear"))
                    {
                        await Click("right", Place("foe"));
                    }
                }
                return true;
            case "button":
                await HoldButton(words[1] == "right" ? MouseButton.Right : MouseButton.Left, Number(words[2]));
                return true;
            case "recruit":
                play.Selection.Set([.. play.World.Ours<Citizen>().Where(item => Body.IsAdult(item.Component, play.World.Now) && !play.World.Has<Duty>(item.Entity))
                    .OrderByDescending(item => Fighting.Level(play.World, item.Entity)).Take((int)Number(words[1])).Select(item => item.Entity.Id)]);
                await Frames(4);
                return true;
            case "army":
                play.Selection.Set([.. play.World.Ours<Duty>().Where(item => words.Length == 1 || play.World.Get<Hands>(item.Entity).Weapon is Good.Sword or Good.Spear or Good.HardenedSpear)
                    .OrderByDescending(item => FightWords.Health(play.World, item.Entity.Id)).Take(words.Length > 1 ? (int)Number(words[1]) : int.MaxValue).Select(item => item.Entity.Id)]);
                await Frames(4);
                return true;
            case "war":
                TellWar();
                return true;
            default:
                return false;
        }
    }

    // `war` prints everybody with a duty, for a person who reads what a script does.
    private void TellWar()
    {
        var world = play.World;
        var raid = world.All<Raid>().Select(item => item.Component).FirstOrDefault(raid => raid.Victim == Ownership.FirstCity);
        GD.Print($"WAR tick {world.Now}, {raid}");
        foreach (var (person, duty) in world.All<Duty>())
        {
            GD.Print($"WAR {(world.IsForeign(person.Id) ? "theirs" : "ours")} {person.Id} {duty.Kind} at {At(person.Id)}, {world.Get<Hands>(person).Weapon}, health {FightWords.Health(world, person.Id)}, {(world.Has<Flight>(person) ? "runs" : "")} from the store {At(person.Id).DistanceTo(Ground("Store")):F0}");
        }
    }

    // `raid:Gather`, `raid:0` (nobody comes), `soldiers:3`, `foes:1` (so many near our store), `hurt:1` (so many of theirs), `armed:1`, `arms:Spear:3` (in the places and in hands), `target:1` `hits:1` (blows of the led body) and `clear` (a click can meet one of theirs).
    private bool? War(string[] parts, int number)
    {
        var world = play.World;
        var raid = world.All<Raid>().Select(item => item.Component).FirstOrDefault(raid => raid.Victim == Ownership.FirstCity);
        return parts[0] switch
        {
            "raid" => parts[1] == "0" ? raid is null : raid is not null && $"{raid.Stage}" == parts[1],
            "soldiers" => world.Ours<Duty>().Count >= number,
            "arms" => world.Ours<Stock>().Sum(item => item.Component.Held[Enum.Parse<Good>(parts[1])]) + world.Ours<Hands>().Count(item => $"{item.Component.Weapon}" == parts[1]) >= number,
            "armed" => world.Ours<Hands>().Count(item => item.Component.Weapon != Good.None) >= number,
            "foes" => FoesNear(Ground("Store"), 90).Count() >= number,
            "hurt" => world.All<Wound>().Count(item => world.IsForeign(item.Entity.Id)) >= number,
            "hits" => _hits >= number,
            "clear" => FoesNear(Ground("Store"), 90).Any(id => CanClick(new(id))),
            "target" => play.Selection.Items.Count(id => Foes.TargetOf(world, id) > 0) >= number,
            "in-fight" => direct.IsInFight,
            _ => null,
        };
    }

    private IEnumerable<int> FoesNear(Vector2 at, float most) => play.World.All<Hands>().Where(item => item.Component.Weapon != Good.None)
        .Select(item => item.Entity.Id).Where(id => Foes.IsFoe(play.World, id) && !play.World.Has<Flight>(new(id)) && At(id).DistanceTo(at) < most).OrderBy(id => At(id).DistanceTo(at));

    // From above, one who is behind no tree.
    private Vector2 Foe() => FoesNear(direct.Person != 0 ? direct.Place : Ground("Store"), 500).OrderByDescending(id => direct.Person == 0 && CanClick(new(id))).ToArray() is [var foe, ..]
        ? At(foe)
        : throw new InvalidOperationException("No enemy is here.");

    private async Task Fight(float seconds, int enough)
    {
        var last = _passed + seconds;
        var ways = new Ways();
        while (_passed < last && _hits < enough && direct.Person != 0)
        {
            if (FoesNear(direct.Place, 200).FirstOrDefault() is not (> 0 and var foe))
            {
                await Frames(2);
                continue;
            }
            await Aim(At(foe).DistanceTo(direct.Place) > Close ? OnTheWay(ways, At(foe)) : At(foe), true);
            var apart = direct.Place.DistanceTo(At(foe));
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.W, PhysicalKeycode = Key.W, Pressed = apart > Near });
            if (apart <= Near)
            {
                await HoldButton(MouseButton.Left, 0.05f);
                if (Foes.TargetOf(play.World, foe) == direct.Person)
                {
                    await HoldButton(MouseButton.Right, 0.6f);
                }
            }
            await Frames(2);
        }
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.W, PhysicalKeycode = Key.W });
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"FIGHT {seconds - (last - _passed):F1} s, {_hits} hits, wounded enemies {play.World.All<Wound>().Count(item => play.World.IsForeign(item.Entity.Id))}"));
    }

    // A blow of the body itself, and not one of the others who fight beside it.
    private void CountHits()
    {
        if (direct.Person != 0 && Foes.TargetOf(play.World, direct.Person) is > 0 and var foe && play.World.TryGet<Wound>(new(foe), out var wound)
            && wound.Since > _lastHit && wound.Since >= play.World.Get<Sim.Actions.Doing>(new(direct.Person)).Since)
        {
            (_hits, _lastHit) = (_hits + 1, wound.Since);
        }
    }

    private async Task HoldButton(MouseButton button, float seconds)
    {
        Send(new InputEventMouseButton { ButtonIndex = button, Pressed = true }, _mouse);
        await Seconds(seconds);
        Send(new InputEventMouseButton { ButtonIndex = button }, _mouse);
        await Frames(1);
    }
}
