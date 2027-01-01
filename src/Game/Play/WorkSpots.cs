using Godot;
using Terra.Game.Buildings;
using Terra.Game.Land;
using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Knowledge;
using Terra.Sim.Work;

namespace Terra.Game.Play;

/// <summary>Where a person stands in a building.</summary>
internal sealed class WorkSpots(GameClock clock)
{
    private readonly Dictionary<string, Transform3D[]> _stores = [];

    // The place at a store that each person has now, so that two who come together do not stand in each other.
    private readonly Dictionary<int, (int Building, int Place)> _atStore = [];

    /// <summary>The number of the own place at this store. The person keeps it until it leaves.</summary>
    public int StoreNumber(int person, int building)
    {
        if (_atStore.TryGetValue(person, out var own) && own.Building == building)
        {
            return own.Place;
        }
        var place = 0;
        while (_atStore.Any(other => other.Key != person && other.Value == (building, place)))
        {
            place++;
        }
        _atStore[person] = (building, place);
        return place;
    }

    /// <summary>This person is not at a store now, so another one can have the place.</summary>
    public void Leave(int person) => _atStore.Remove(person);

    /// <summary>Each worker of a workshop has an own place.</summary>
    public Transform3D Of(BuildingView view, Entity person, Act act)
    {
        var deed = act.Deed;
        if (deed is Deed.Kindle or Deed.Cook)
        {
            return view.Model.Work(0);
        }
        if (deed == Deed.Learn)
        {
            // The first place is for the teacher.
            return view.Model.Work(1 + Schools.Pupils(clock.Shown, new(act.Target)).TakeWhile(pupil => pupil != person).Count());
        }
        if (deed == Deed.Carve)
        {
            // A place to train has first the places for practice, and then one at its table for each worker.
            var jobs = view.Building.Kind.Jobs;
            return view.Model.Work(Math.Max(0, view.Model.Places.Count("Work") - jobs) + (NumberOf(person, new(act.Target)) % jobs));
        }
        if (deed == Deed.Train && NumberOf(person, new(act.Target)) is var number && number >= view.Building.Kind.Drill!.Places)
        {
            // A guest takes a place where nobody practices now.
            var taken = clock.Shown.All<Doing>().Where(item => item.Entity != person && item.Component.Act == act).Select(item => NumberOf(item.Entity, new(act.Target))).ToHashSet();
            return view.Model.Work(Enumerable.Range(0, view.Building.Kind.Drill.Places).FirstOrDefault(free => !taken.Contains(free)));
        }
        if (deed == Deed.Eat)
        {
            // Beside the food, and not all at one point.
            var aside = (SoftNoise.Hash(person.Id, view.Building.Column, 352) - 0.5f) * 0.8f;
            return view.Model.Places["Store"] * new Transform3D(Basis.Identity, new(aside, 0, 0.3f));
        }
        if (deed is Deed.Take or Deed.Put or Deed.Wait)
        {
            var model = view.Model;
            if (!_stores.TryGetValue(model.Name, out var places))
            {
                _stores[model.Name] = places = BuilderPlaces.AtStore(model.Solid, model.Places["Store"]);
            }
            return places[StoreNumber(person.Id, act.Target) % places.Length];
        }
        return view.Model.Work(NumberOf(person, new(act.Target)));
    }

    /// <summary>The number of a worker between the others of the same place. A person with no job there comes after them.</summary>
    public int NumberOf(Entity person, Entity place) =>
        clock.Shown.All<Job>().Where(item => item.Component.Workplace == place.Id).TakeWhile(item => item.Entity != person).Count();
}
