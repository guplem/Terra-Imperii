using Terra.Play.Fights;
using Terra.Play.Selections;
using Terra.Sim.Actions;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Families;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;

namespace Terra.Play.Orders;

/// <summary>
/// What a click means in a fight. The right button leads soldiers and answers an open enemy. Only the button "Attack" can
/// begin a fight in peace, so nobody makes a war by accident.
/// </summary>
internal static class FightClick
{
    /// <summary>The right button. It is null when the click has nothing to do with a fight.</summary>
    /// <param name="world">The world.</param>
    /// <param name="adults">The selected adults of our city.</param>
    /// <param name="target">The thing below the pointer, or 0.</param>
    /// <param name="place">The cell for a click on the ground.</param>
    public static Response? At(World world, IReadOnlyList<int> adults, int target, Cell place)
    {
        var kind = Kind.Of(world, target);
        if (kind is { Thing: Thing.Adult, IsForeign: true } && Foes.IsFoe(world, target))
        {
            return Attack(adults, target);
        }
        var soldiers = adults.Where(id => world.Has<Duty>(new(id))).ToArray();
        if (soldiers.Length == 0 || soldiers.Length < adults.Count)
        {
            return null;
        }
        if (kind.IsPerson && !kind.IsForeign && soldiers.Any(id => id != target))
        {
            return new(Answer.Guard, "order.escort", [.. soldiers.Where(id => id != target).Select(id => new StartDuty(id, DutyKind.Escort, target, new([])))]);
        }
        return kind.Thing == Thing.None || kind.IsForeign || kind is { Thing: Thing.Building, Role: Sim.Buildings.Role.Road }
            ? Go(soldiers, place)
            : null;
    }

    /// <summary>The click after the button "Attack".</summary>
    public static Response Chosen(World world, IReadOnlyList<int> adults, int target, Cell place)
    {
        var kind = Kind.Of(world, target);
        if (adults.Count == 0)
        {
            return Response.No(Refusal.TooYoung);
        }
        if (kind is { Thing: Thing.Child, IsForeign: true })
        {
            return Response.No("order.no-child");
        }
        if (world.Has<Traveller>(new(target)))
        {
            return Response.No("order.no-traveller");
        }
        if (kind is { IsPerson: true, IsForeign: true })
        {
            return Foes.IsFoe(world, target) ? Attack(adults, target) : Attack(adults, target) with { Text = "order.attack-in-peace" };
        }
        return kind.IsPerson ? Response.No("order.no-friend") : Go(adults, place);
    }

    /// <summary>Everybody holds the own place. The nearest training ground gives them weapons first.</summary>
    public static IReadOnlyList<Order> Hold(World world, IEnumerable<int> adults) =>
        [.. adults.Select(id => new StartDuty(id, DutyKind.Defend, 0, new([Cell.Of(world.Get<Position>(new(id)))])))];

    private static Response Attack(IEnumerable<int> people, int target) =>
        new(Answer.Fight, "order.attack", [.. people.Select(id => new StartDuty(id, DutyKind.Attack, target, new([])))]);

    private static Response Go(IEnumerable<int> people, Cell place) =>
        new(Answer.Guard, "order.advance", [.. people.Select(id => new StartDuty(id, DutyKind.Advance, 0, new([place])))]);
}
