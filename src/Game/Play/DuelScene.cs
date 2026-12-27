using System.Globalization;
using Godot;
using Terra.Game.Land;
using Terra.Game.Shell;
using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>
/// Two fighters on open ground with the real rules, to look at a blow from near: `--duel=CutRight` or another name of
/// `Attack`, `--duel=Dodge`, `--duel=Fall` for a last blow, or `--duel=Fight` for a real fight. `--shield=up` lets the other one hold a shield, and
/// `--aside=3` is the way of the camera in metres. It needs a neighbor on the map.
/// </summary>
internal sealed partial class DuelScene(GameClock clock, LandView land) : Node
{
    private const int Cycle = 26;
    private static Entity _mine;
    private static Entity _other;
    private readonly string _kind = Arguments.Value("duel") ?? "";
    private readonly Camera3D _lens = new() { Fov = 50, Near = 0.06f, Far = 9000 };
    private long _next = 20;
    private int _count;
    private bool _isTaken;
    private Vector2? _middle;

    public DuelScene()
        : this(null!, null!)
    {
    }

    /// <summary>The own fighter, or null. With `--lead=first` the player leads this body, and the scene only waits.</summary>
    public static int? Mine => _mine == default ? null : _mine.Id;

    private static Attack AttackOf(string kind) => Enum.TryParse<Attack>(kind, out var attack) ? attack : Attack.CutDown;

    /// <summary>Puts the two on the map, or does nothing without the option.</summary>
    public static void Prepare(SimWorld world)
    {
        var them = world.All<City>().Select(item => item.Entity.Id).FirstOrDefault();
        if (Arguments.Value("duel") is not { } kind || them == 0)
        {
            return;
        }
        var attack = AttackOf(kind);
        var weapon = attack == Attack.Sling ? Good.Sling : $"{attack}".EndsWith("Spear", StringComparison.Ordinal) ? Good.Spear : Good.Sword;
        var hands = new Hands(weapon, 1, Good.None);
        var apart = attack == Attack.Sling ? 9_000 : kind == "Fight" ? 1_500 : AttackTimes.Contact(Weapons.Of(hands), attack);
        var start = world.All<Terra.Sim.Terrain.Land>()[0].Component.Start;
        var middle = new Position(start.X + 1_000, start.Z + 26_000);
        world.Set(world.Create(), new War(Ownership.FirstCity, them, 0));
        Entity Body(int x, int city, Hands held, int health)
        {
            var person = world.Create();
            world.Set(person, middle with { X = middle.X + x });
            world.Set(person, new Citizen(Sex.Male, world.Now - (25 * Terra.Sim.Core.Calendar.TicksPerYear), 100, 100, 100));
            world.Set(person, held);
            world.Set(person, Skills.None.After(Skill.Fighting, 6_000));
            world.Set(person, Needs.Fresh with { Health = health });
            world.Set(person, new Controlled());
            if (city != Ownership.FirstCity)
            {
                world.Set(person, new Owner(city));
            }
            return person;
        }
        _mine = Body(0, Ownership.FirstCity, hands, 1_000);
        _other = Body(apart, them, new(Good.Sword, 1, Arguments.Value("shield") == "up" ? Good.Shield : Good.None), kind == "Fall" ? 60 : 1_000);
        if (kind == "Fight")
        {
            // A real fight. Without `--lead`, both fight on their own.
            foreach (var (person, enemy, city) in ((Entity, Entity, int)[])[(_mine, _other, Ownership.FirstCity), (_other, _mine, them)])
            {
                world.Set(person, new Hands(Good.Sword, 1, Good.Shield));
                if (person == _other || Arguments.Value("lead") is null)
                {
                    world.Remove<Controlled>(person);
                    OrderSystem.Give(world, new StartDuty(person.Id, DutyKind.Attack, enemy.Id, new([])), 0, city);
                }
            }
        }
        else if (Arguments.Value("shield") == "up")
        {
            world.Set(_other, new Doing(Act.Guard(middle, 100_000), 0, 100_000));
        }
    }

    public override void _Ready() => AddChild(_lens);

    public override void _Process(double delta)
    {
        var world = clock.Shown;
        if (!world.TryGet<Position>(_mine, out var at))
        {
            return;
        }
        var there = world.TryGet<Position>(_other, out var place) ? place : at with { X = at.X + 1_200 };
        var isFight = _kind == "Fight";
        if (!_isTaken && !isFight)
        {
            // A game that starts lets go of all bodies, so this comes after it.
            _isTaken = true;
            clock.Give(new TakeControl(_mine.Id));
        }
        if (!isFight && world.Now >= _next && _count < 40)
        {
            _next = world.Now + Cycle;
            Position[] sides = [at with { X = at.X - 5_000 }, at with { X = at.X + 5_000 }, at with { Z = at.Z - 5_000 }, at with { Z = at.Z + 5_000 }];
            clock.Give(new Perform(_mine.Id, _kind == "Dodge" ? Act.Dodge(sides[_count % 4]) : Act.Strike(AttackOf(_kind), there, world.Has<Citizen>(_other) ? _other : default)));
            _count++;
        }
        var (from, to) = (new Vector2(at.X, at.Z) / 1000, new Vector2(there.X, there.Z) / 1000);
        var middle = _kind == "Dodge" ? from : (from + to) / 2;
        var aside = float.Parse(Arguments.Value("aside") ?? "3", CultureInfo.InvariantCulture);
        // Two who fight go around, and the camera follows softly.
        _middle = isFight && _middle is { } last ? last.Lerp(middle, 1 - Mathf.Exp(-2 * (float)delta)) : middle;
        middle = _middle.Value;
        var feet = new Vector3(middle.X, land.FloorAt(middle.X, middle.Y), middle.Y);
        _lens.LookAtFromPosition(feet + new Vector3(0, 1.35f, aside), feet + (Vector3.Up * 0.95f));
        _lens.MakeCurrent();
    }
}
