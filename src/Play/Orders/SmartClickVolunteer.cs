using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Forests;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
using Terra.Sim.Pastimes;
using Terra.Sim.Actions;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Play.Orders;

/// <summary>A click on the plus of a free place: the player chose nobody, so the nearest free person comes.</summary>
public sealed partial class SmartClick
{
    /// <summary>What the click does. It is a refusal with its reason when nobody can come.</summary>
    /// <param name="place">A site, a building that goes away, or a place with jobs.</param>
    /// <param name="waiting">The orders that the rules do not know yet. During a pause, the next click means the next person.</param>
    public Response Call(Entity place, IReadOnlyList<Order> waiting)
    {
        var workers = PlaceParts.Workers(world, place);
        var coming = waiting.OfType<AssignJob>().Count(job => job.Workplace == place.Id && !workers.Contains(new(job.Person)));
        if (PlaceParts.WorkPlaces(world, place) - workers.Count - coming <= 0)
        {
            return Response.No(Refusal.NoJobs);
        }
        var goal = Reach.Goal(world, place);
        var taken = waiting.Select(order => order switch { Send send => send.Person, AssignJob job => job.Person, Perform act => act.Person, GoOut visit => visit.Person, _ => 0 }).ToHashSet();
        Entity[] free = [.. world.Ours<Citizen>().Where(item => !taken.Contains(item.Entity.Id) && IsFree(item.Entity, item.Component, place)).Select(item => item.Entity)
            .OrderBy(person => world.Has<Job>(person)).ThenBy(person => world.Has<Errand>(person)).ThenBy(person => Apart(PlaceOf(person.Id), goal.Center)).ThenBy(person => person.Id)];
        if (free.Length == 0)
        {
            return Response.No("call.nobody");
        }
        if (free.FirstOrDefault(person => _ways.CanReach(world, Cell.Of(PlaceOf(person.Id)), goal)) is not { Id: > 0 } volunteer)
        {
            return Response.No("order.no-way");
        }
        return At([volunteer.Id], place.Id, world.Get<Position>(place))!;
    }

    // Who has a job, an order of the player, or something to do for the body or the family is not free. A cart stays with its
    // leader. Who came alone to another site comes too, when nobody else is free.
    private bool IsFree(Entity person, Citizen citizen, Entity place) =>
        Body.IsAdult(citizen, world.Now) && (!world.Has<Job>(person) || (Crews.SiteOf(world, person) is { } site && site != place && !HireSystem.Stays(world, person))) && !world.Has<Controlled>(person) && !world.Has<Duty>(person) && !world.Has<Journey>(person)
        && !world.Has<Leaving>(person) && !world.Has<Traveller>(person) && !world.Has<Stay>(person) && !world.Has<Flight>(person) && !Fighting.IsBusy(world, person)
        && !Sent.Is(world, person) && !world.Has<Chain>(person) && world.Get<Hands>(person).Load == Good.None && !(world.TryGet<Visit>(person, out var visit) && visit.ByOrder)
        && (!world.TryGet<Errand>(person, out var errand) || errand is { Kind: < ErrandKind.Mourn, By: 0, ForHome: 0 });
}
