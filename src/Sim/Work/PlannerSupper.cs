using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Orders;

namespace Terra.Sim.Work;

/// <summary>The time between the work and the supper of the family.</summary>
internal sealed partial class Planner
{
    // Who waits for the supper of the family sits down first, or eats bread. Nobody goes to bed hungry because of it.
    private bool BeforeBed(Entity person, Citizen citizen, bool isBusy, ref Errand need)
    {
        var waits = Suppers.Waits(_world, person, _world.Get<Needs>(person));
        if (waits && isBusy && _world.Get<Hands>(person) is { Load: Goods.Good.None, Tool: Goods.Good.None })
        {
            _world.Remove<Errand>(person);
            _world.Remove<Sent>(person);
            isBusy = false;
        }
        if (!isBusy && _pastimes.Evening(person, citizen))
        {
            return true;
        }
        need = waits && !isBusy && _needs.Meal(person) is { } meal ? meal.From == 0 ? meal : _needs.Promise(person, meal) : need;
        return false;
    }
}
