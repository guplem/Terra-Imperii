using Godot;
using Terra.Game.Buildings;
using Terra.Sim.Actions;
using Terra.Sim.Terrain;

namespace Terra.Game.Play;

// The buildings around a person.
internal sealed partial class PeopleView
{
    // The building of an action, when the person is in it. A meal has no target: the person eats where the food was.
    private BuildingView? PlaceOf(Act act, Vector2 at) => act.Deed == Deed.Eat
        ? city.Views.Values.FirstOrDefault(view => view.IsReady && IsInside(view, at))
        : city.Views.GetValueOrDefault(act.Target) is { } view && IsInside(view, at) ? view : null;

    // The way out of the building whose door is at this place.
    private Vector2? DoorAt(Vector2 at) =>
        city.Views.Values.Select(view => view.Building).FirstOrDefault(building => building.Entrance == new Cell((int)(at.X / 2), (int)(at.Y / 2))) is { } home
            ? new(home.Entrance.Center.X - home.Middle.X, home.Entrance.Center.Z - home.Middle.Z)
            : null;

    // The height of the floor, for a person who walks through a building.
    private float? Under(Vector2 at) =>
        city.Views.Values.FirstOrDefault(view => IsInside(view, at)) is { } around ? around.Position.Y + 0.12f : null;

    private static bool IsInside(BuildingView view, Vector2 at) => view.Holds(at);
}
