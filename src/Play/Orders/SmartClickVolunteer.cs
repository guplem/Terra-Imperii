using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.Living;
using Terra.Sim.Orders;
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
        var coming = waiting.Count(order => order is AssignJob job ? job.Workplace == place.Id
            : order is Send { Errand: { Kind: ErrandKind.Build or ErrandKind.Demolish } errand } && errand.To == place.Id);
        if (PlaceParts.WorkPlaces(world, place) is > 0 and var places && places - PlaceParts.Workers(world, place).Count - coming <= 0)
        {
            return Response.No(Refusal.NoJobs);
        }
        var goal = Reach.Goal(world, place);
        var taken = waiting.Select(order => order switch { Send send => send.Person, AssignJob job => job.Person, Perform act => act.Person, GoOut visit => visit.Person, _ => 0 }).ToHashSet();
        var volunteer = world.Ours<Citizen>().Where(item => !taken.Contains(item.Entity.Id) && IsFree(item.Entity, item.Component, place)).Select(item => item.Entity)
            .OrderBy(person => world.Has<Errand>(person)).ThenBy(person => Apart(PlaceOf(person.Id), goal.Center)).ThenBy(person => person.Id)
            .Select(person => (Entity?)person).FirstOrDefault(person => _ways.CanReach(world, Cell.Of(PlaceOf(person!.Value.Id)), goal));
        return (volunteer is { } who ? At([who.Id], place.Id, world.Get<Position>(place)) : null) ?? Response.No("call.nobody");
    }

    // Who has a job, an order of the player, or something to do for the body or the family is not free.
    private bool IsFree(Entity person, Citizen citizen, Entity place) =>
        Body.IsAdult(citizen, world.Now) && !world.Has<Job>(person) && !world.Has<Controlled>(person) && !world.Has<Duty>(person) && !world.Has<Journey>(person)
        && !world.Has<Leaving>(person) && !world.Has<Traveller>(person) && !Fighting.IsBusy(world, person) && !Sent.Is(world, person) && world.Get<Hands>(person).Load == Good.None
        && (!world.TryGet<Errand>(person, out var errand) || (errand.Kind < ErrandKind.Mourn && errand.To != place.Id));
}
