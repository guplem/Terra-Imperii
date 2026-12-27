using Terra.Play.Cities;
using Terra.Play.Selections;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Borders;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Swimming;
using Terra.Sim.Terrain;
using Terra.Sim.Transport;
using Terra.Sim.Wilds;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>
/// Finds the sensible order for a right click: go there, cut this tree, work here, build this or carry that. When
/// several people get the order, they share the work.
/// </summary>
public sealed partial class SmartClick(World world)
{
    // Woodcutters who come together take other trees up to this distance.
    private const int Grove = 14_000;

    private readonly Ways _ways = new();

    // The world of the screen has only what the player knows, so its borders do too.
    private readonly Territory _borders = new();

    // The carts of this answer.
    private readonly HashSet<int> _taken = [];

    // Errands of the last clicks that the rules did not start yet. Only a call for a volunteer knows them.
    private IReadOnlyList<Send> _promised = [];

    /// <summary>The words for the answers of this click.</summary>
    public DeedWords Words(Texts texts) => new(world, texts, _ways, _borders);

    /// <summary>What the click would do. It is null when no person is selected.</summary>
    public Response? At(IReadOnlyList<int> selected, int target, Position ground) => At(Who(selected, target, ground));

    private int[] Own(IReadOnlyList<int> selected) => [.. selected.Where(id => Kind.Of(world, id) is { IsPerson: true, IsForeign: false })];

    private bool IsLeaving(int person) => world.Has<Leaving>(new(person));

    // The rules take no order for them. When others are there too, the others do it.
    private bool AreLeaving(int[] people) => people.Length > 0 && people.All(IsLeaving);

    // What an order means. A dog is in the way of a click on the ground, but nobody works on it.
    internal static int Under(World world, int target) => Kind.Owner(world, Math.Max(0, target));

    // The people who can come, with the nearest adult first, and the thing that they come to.
    private Party? Who(IReadOnlyList<int> selected, int target, Position ground)
    {
        var people = Own(selected);
        if (people.Length == 0)
        {
            return null;
        }
        people = AreLeaving(people) ? people : [.. people.Where(id => !IsLeaving(id))];
        target = Under(world, target);
        var kind = Kind.Of(world, target);
        var place = kind.Thing is Thing.None || (kind.Thing == Thing.Building && BuildingKinds.IsOpen(kind.Type))
            ? Cell.Of(ground)
            : Reach.Goal(world, new(target));
        if (kind.Thing is not (Thing.Adult or Thing.Child or Thing.Stone))
        {
            people = [.. people.Where(id => Reaches(id, kind.Thing, place))];
        }
        List<int> adults = [.. people.Where(id => Kind.Of(world, id).Thing == Thing.Adult).OrderBy(id => Apart(PlaceOf(id), place.Center)).ThenBy(id => id)];
        return new(people, adults, target, kind, place, ground);
    }

    private Response? At(Party? who)
    {
        if (who is null)
        {
            return null;
        }
        var (people, adults, target, kind, place, ground) = who;
        if (people.Length == 0)
        {
            return Response.No("order.no-way");
        }
        if (AreLeaving(people))
        {
            return Response.No(Refusal.LeavesTheCity);
        }
        if (FightClick.At(world, _ways, [.. people.Where(adults.Contains)], target, place) is { } fight)
        {
            return fight;
        }
        _taken.Clear();
        _taken.UnionWith(_promised.Select(send => send.Errand.By));
        if (IsWork(kind) && kind.IsForeign)
        {
            return Response.No(Refusal.NotOurs);
        }
        if (IsWork(kind) && adults.Count == 0)
        {
            return Response.No(Refusal.TooYoung);
        }
        return kind.Thing switch
        {
            Thing.Tree => Chop(adults, target),
            Thing.Wild => GatherClick.At(world, adults, new(target), _ways, _borders),
            Thing.Herd => HuntClick.At(world, adults, new(target), _borders),
            Thing.Site => Raise(adults, new(target)),
            Thing.Demolition => TakeDown(adults, target),
            Thing.Pile => Tidy(adults, new(target)),
            Thing.Grave => new(Answer.Go, "order.mourn", [.. adults.Take(Graves.Places).Select(id => new Send(id, new(ErrandKind.Mourn, target)))]),
            Thing.Cart => Pull(adults, new(target)),
            Thing.Building when IsWork(kind) => Employ(adults, new(target)),
            // Who holds goods brings them, and the others become carriers. A child only walks there.
            Thing.Building when !kind.IsForeign && Storage.IsStore(world, new(target)) =>
                kind.HasJobs && adults.Count > 0 && !adults.Any(id => world.Get<Hands>(new(id)).Load != Good.None) ? Employ(adults, new(target)) : Deliver(people, new(target)),
            Thing.Building when Amuse(people, new(target)) is { } visit => visit,
            Thing.Stone => Response.No("order.stone-needs-quarry"),
            _ => Go(people, ground, place),
        };
    }

    private static bool IsWork(Kind kind) => kind.Thing is Thing.Tree or Thing.Wild or Thing.Herd or Thing.Site or Thing.Demolition or Thing.Pile or Thing.Cart or Thing.Grave
        || (kind is { Thing: Thing.Building, HasJobs: true } && BuildingKinds.RoleOf(kind.Type) != Role.Store);

    // To a place on the ground, a person can also swim. Work needs a way on foot for the goods.
    private bool Reaches(int person, Thing thing, Cell place) =>
        thing == Thing.None ? SwimRules.CanReach(world, _ways, new(person), place) : _ways.CanReach(world, Cell.Of(PlaceOf(person)), place);

    /// <summary>What the click after the button "Attack" does. It is null when no person is selected.</summary>
    public Response? Attack(IReadOnlyList<int> selected, int target, Position ground)
    {
        if (AreLeaving(Own(selected)))
        {
            return Response.No(Refusal.LeavesTheCity);
        }
        var adults = Adults(selected);
        target = Under(world, target);
        var kind = Kind.Of(world, target);
        var place = kind.IsBuilt && !world.Get<Building>(new(target)).Kind.Open ? Reach.Goal(world, new(target)) : Cell.Of(ground);
        if (!kind.IsPerson && adults.Length > 0)
        {
            adults = [.. adults.Where(id => Reaches(id, kind.Thing, place))];
            if (adults.Length == 0)
            {
                return Response.No("order.no-way");
            }
        }
        return selected.Count == 0 ? null : FightClick.Chosen(world, _ways, adults, target, place);
    }

    // A site on trees needs an empty ground first, so all its people cut.
    private Response? Clear(List<int> people, Entity site)
    {
        // A tree that nobody cuts yet comes first.
        var cut = world.All<Errand>().Select(item => item.Component).Concat(_promised.Select(send => send.Errand)).Where(errand => errand.Kind == ErrandKind.Chop).Select(errand => errand.To).ToHashSet();
        var trees = world.All<Felling>().Where(item => item.Component.Site == site.Id).Select(item => item.Entity.Id).OrderBy(cut.Contains).ToArray();
        return trees.Length == 0
            ? null
            : new(Answer.Chop, "order.clear", [.. people.Select((id, i) => new Send(id, new(ErrandKind.Chop, trees[i % trees.Length])))]);
    }

    private static Response TakeDown(List<int> people, int building) =>
        new(Answer.Build, "order.demolish", [.. people.Take(Construction.MostBuilders).Select(id => new Send(id, new(ErrandKind.Demolish, building)))]);

    // The nearest person takes this tree. The others take the trees around it, one each. The fog and the water hide some.
    private Response Chop(List<int> people, int tree)
    {
        var at = PlaceOf(tree);
        var trees = world.All<Tree>().Select(item => item.Entity.Id)
            .Where(id => Apart(PlaceOf(id), at) < Grove)
            .OrderBy(id => id == tree ? -1 : Apart(PlaceOf(id), at)).ThenBy(id => id)
            .Where(id => id == tree || (!Sights.IsHidden(world, Ownership.FirstCity, id) && _ways.CanReach(world, Door(new(tree)), Door(new(id)))))
            .Take(people.Count).ToArray();
        return new(Answer.Chop, "order.chop", [.. people.Select((id, i) => new Send(id, FirstLoad.Cut(trees[i % trees.Length])))]);
    }

    // Some bring what the site still needs, and the others build with what is there.
    private Response Raise(List<int> people, Entity site)
    {
        if (Clear(people, site) is { } first)
        {
            return first;
        }
        List<Order> orders = [];
        var coming = new Coming(world, site);
        foreach (var send in _promised.Where(send => send.Errand.Kind == ErrandKind.Haul && send.Errand.To == site.Id))
        {
            coming.Set(send.Person, send.Errand);
        }
        var builders = 0;
        foreach (var id in people)
        {
            var own = coming.Take(id);
            var canBuild = Construction.CanBuild(world, site) && builders < Construction.MostBuilders;
            var load = world.Get<Hands>(new(id));
            Errand? errand = null;
            if (load.Load != Good.None && coming.Missing(load.Load) > 0)
            {
                errand = new(ErrandKind.Haul, site.Id, 0, load.Load, load.Amount);
            }
            else if (!canBuild || (builders > 0 && GoodKinds.All.Any(good => coming.Missing(good) > 0)))
            {
                // Without a better way to bring something, the old promise goes on. A cart never stays on the road.
                errand = own is { By: not 0 } ? own : (load.Load == Good.None ? Fetch(id, site, coming) : null) ?? own;
            }
            if (errand is not null)
            {
                coming.Set(id, errand);
                orders.Add(new Send(id, errand));
            }
            else if (canBuild)
            {
                builders++;
                orders.Add(new Send(id, new(ErrandKind.Build, site.Id)));
            }
        }
        if (orders.Count > 0)
        {
            return new(Answer.Build, "order.build", orders);
        }
        if (!Construction.CanBuild(world, site) && GoodKinds.All.Any(good => coming.Missing(good) > 0))
        {
            return Response.No("order.site-waits");
        }

        // The site goes on without them. They come anyway, because a right click on a site is never wrong.
        // They go to the site and not to a place, so they do not stay there with empty hands.
        return new(
            Answer.Build,
            Construction.CanBuild(world, site) ? "order.enough-builders" : "order.on-the-way",
            [.. people.Select(id => new Perform(id, Act.WalkTo(site)))]);
    }

    private Response Employ(List<int> people, Entity workplace)
    {
        var jobs = Sim.Money.Shops.Jobs(world, workplace);
        var already = HireSystem.Workers(world, workplace);
        var fixedWorkers = already.Count(worker => HireSystem.Stays(world, worker) && !people.Contains(worker.Id));
        if (jobs - fixedWorkers <= 0)
        {
            return Response.No(Refusal.NoJobs);
        }
        return new(
            Answer.Work,
            people.Count > jobs - fixedWorkers ? "order.work-some" : "order.work",
            [.. people.Take(jobs - fixedWorkers).Select(id => new AssignJob(id, workplace.Id))]);
    }

    // As many as the place holds go in. It is null for a building where nobody has anything to do.
    private Response? Amuse(int[] people, Entity building)
    {
        if (Visits.Open(world, new(people[0]), building) is not { Places: > 0 } pastime)
        {
            return null;
        }
        var walkers = people.Where(id => Body.Age(world.Get<Citizen>(new(id)), world.Now) >= NeedSystem.InfantAge).ToArray();
        var warm = walkers.Where(id => !Visits.IsTooCold(world, _ways, new(id), building)).ToArray();
        var visitors = warm.Take(Visits.Free(world, building, pastime)).ToArray();
        return walkers.Length == 0
            ? Response.No("order.out-young")
            : warm.Length == 0
            ? Response.No(Refusal.TooCold)
            : visitors.Length == 0
            ? Response.No("order.out-full")
            : new(Answer.Go, $"order.out.{pastime.Deed}", [.. visitors.Select(id => new GoOut(id, building.Id))]);
    }

    // Each person gets an own cell, in rings around the goal. Nobody goes into the water or into a wall.
    private Response Go(int[] people, Position ground, Cell goal)
    {
        List<Position> places = [];
        for (var ring = 0; places.Count < people.Length && ring < 12; ring++)
        {
            for (var r = -ring; r <= ring; r++)
            {
                for (var c = -ring; c <= ring; c++)
                {
                    var cell = new Cell(goal.C + c, goal.R + r);
                    if (Math.Max(Math.Abs(c), Math.Abs(r)) == ring && SwimRules.CanReach(world, _ways, new(people[0]), cell))
                    {
                        places.Add(ring == 0 && Cell.Of(ground) == cell ? ground : cell.Center);
                    }
                }
            }
        }
        if (places.Count == 0)
        {
            return Response.No("order.no-way");
        }
        List<Order> orders = [];
        foreach (var id in people)
        {
            // The nearest place of the ones that are left, so that the ways do not cross much.
            var own = places.Take(people.Length).MinBy(place => Apart(PlaceOf(id), place))!;
            orders.Add(new Perform(id, Act.WalkTo(own)));
            if (places.Count > 1)
            {
                places.Remove(own);
            }
        }
        return new(Answer.Go, "order.go", orders);
    }

    private Position PlaceOf(int id) => world.Get<Position>(new(id));

    private static long Apart(Position a, Position b)
    {
        long dx = a.X - b.X;
        long dz = a.Z - b.Z;
        return (long)Math.Sqrt((dx * dx) + (dz * dz));
    }

    private sealed record Party(int[] People, List<int> Adults, int Target, Kind Kind, Cell Place, Position Ground);
}
