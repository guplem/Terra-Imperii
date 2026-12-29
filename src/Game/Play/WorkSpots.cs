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
    /// <summary>Each worker of a workshop has an own place.</summary>
    public Transform3D Of(BuildingView view, Entity person, Act act)
    {
        var deed = act.Deed;
        if (deed == Deed.Kindle)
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
            return view.Model.Places["Store"];
        }
        return view.Model.Work(NumberOf(person, new(act.Target)));
    }

    /// <summary>The number of a worker between the others of the same place. A person with no job there comes after them.</summary>
    public int NumberOf(Entity person, Entity place) =>
        clock.Shown.All<Job>().Where(item => item.Component.Workplace == place.Id).TakeWhile(item => item.Entity != person).Count();
}
