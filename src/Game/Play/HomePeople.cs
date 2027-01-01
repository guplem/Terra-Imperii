using Godot;
using Terra.Game.Buildings;
using Terra.Play.Time;
using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Game.Play;

/// <summary>Gives each person of a family an own bed place, and an own seat while they eat, get warm or sit at the fire.</summary>
internal sealed class HomePeople(GameClock clock, CityView city)
{
    private readonly Dictionary<int, int> _beds = [];
    private readonly Dictionary<int, int> _seats = [];
    private long _sharedAt = -1;

    /// <summary>Two people never use one bed place or one stool. Who sits keeps the seat until the end.</summary>
    public void Share()
    {
        var world = clock.Shown;
        if (_sharedAt == world.Now)
        {
            return;
        }
        _sharedAt = world.Now;
        _beds.Clear();
        var (used, taken, looking) = (new Dictionary<int, int>(), new HashSet<(int Home, int Seat)>(), new List<(int Person, int Home)>());
        foreach (var (person, doing) in world.All<Doing>())
        {
            // Who cooks stands at the fire, so nobody else waits at this place.
            if (doing.Act.Deed == Deed.Cook && city.Views.TryGetValue(doing.Act.Target, out var view))
            {
                _seats.Remove(person.Id);
                taken.Add((doing.Act.Target, view.Model.Places.Count("Seat")));
            }
        }
        foreach (var (person, resident) in world.All<Resident>())
        {
            _beds[person.Id] = used[resident.Home] = used.GetValueOrDefault(resident.Home, -1) + 1;
            if (!world.TryGet<Doing>(person, out var doing) || !IsAtTable(doing.Act, resident.Home))
            {
                _seats.Remove(person.Id);
            }
            else if (!_seats.TryGetValue(person.Id, out var seat) || !taken.Add((resident.Home, seat)))
            {
                looking.Add((person.Id, resident.Home));
            }
        }
        foreach (var (person, home) in looking)
        {
            var seat = 0;
            while (!taken.Add((home, seat)))
            {
                seat++;
            }
            _seats[person] = seat;
        }
    }

    // Who takes a bowl from the pot is at the table already. Else three people stand at one point, and then walk through the fire.
    private static bool IsAtTable(Act act, int home) => act.Deed is Deed.Eat or Deed.Wait or Deed.Rest || (act is { Deed: Deed.Take, Good: Good.Stew } && act.Target == home);

    /// <summary>
    /// The place at home of a person who sleeps, cooks, eats, gets warm or rests there, and the motion for it. It is null for all
    /// others. When the family has more people than seats, the last ones stand at the fire.
    /// </summary>
    public (Transform3D Spot, People.Move Motion)? Place(Entity person, Act? act, Vector2 at)
    {
        var deed = act?.Deed ?? Deed.Wait;
        if (!(deed is Deed.Sleep or Deed.Wait or Deed.Cook || (act is not null && IsAtTable(act, act.Target))) || Around(person, act, at) is not { } home)
        {
            return null;
        }
        var places = home.Model.Places;
        var number = _seats.GetValueOrDefault(person.Id);
        var (spot, motion) = deed == Deed.Sleep ? (HomePlaces.Bed(places, _beds.GetValueOrDefault(person.Id)), People.Move.Sleep)
            : deed == Deed.Cook ? (HomePlaces.Standing(places, 0), Motions.Of(deed))
            : HomePlaces.Seat(places, number) is { } stool ? (stool, deed == Deed.Eat ? People.Move.Eat : People.Move.Sit)
            : (HomePlaces.Standing(places, number - places.Count("Seat")), Motions.Of(deed));
        return (home.Transform * spot, motion);
    }

    // The home around the person. A meal has no target, so the place says it.
    private BuildingView? Around(Entity person, Act? act, Vector2 at)
    {
        var deed = act?.Deed ?? Deed.Wait;
        var world = clock.Shown;
        var id = FamilyWords.HomeOf(world, person.Id);
        var isHere = id != 0 && (deed != Deed.Wait || (world.TryGet<Errand>(person, out var errand) && errand.Kind == ErrandKind.Warm))
            && (deed is not (Deed.Sleep or Deed.Cook or Deed.Take) || act?.Target == id);
        return isHere && city.Views.TryGetValue(id, out var view) && view.IsReady && view.Holds(at)
            ? view
            : null;
    }
}
