using Godot;
using Terra.Game.Buildings;
using Terra.Game.Camera;
using Terra.Sim.Buildings;
using Terra.Sim.Terrain;

namespace Terra.Game.Play;

/// <summary>Which roof opens for the camera of the body.</summary>
internal sealed partial class DirectControl
{
    // Behind a body that comes out of a door, the camera needs this much room. It is more than its usual distance.
    private const float RoomToLeave = 3.5f;
    private static readonly float[] Sides = [0, 0.3f, -0.3f, 0.6f, -0.6f];

    // The roof of a well would hide a body beside it, so it opens. Who steps up to the well also gets a free view of it.
    private void LookAtTheWell()
    {
        var feet = new Vector2(_feet.X, _feet.Z);
        Vector2 To(BuildingView view) => new Vector2(view.Position.X, view.Position.Z) - feet;
        var (id, well) = play.City.Views.Where(item => item.Value is { IsReady: true, Building.Type: BuildingType.Well })
            .OrderBy(item => To(item.Value).LengthSquared()).FirstOrDefault(item => To(item.Value).Length() < NearWell);
        var isUp = well?.Building.Covers(new(Mathf.FloorToInt(feet.X / 2), Mathf.FloorToInt(feet.Y / 2))) == true;
        if (isUp && !_isAtWell)
        {
            _camera.Face(To(well!));
        }
        (_well, _isAtWell) = (id, isUp);
    }

    // The house around the body. At the door the camera is still over the house, and behind the body is a wall. So it stays
    // up there until the body is far enough, or until the player looks to another side.
    private int HouseToSee()
    {
        if (HouseAt(_feet.X, _feet.Z) is { } inside)
        {
            return inside;
        }
        return !_camera.IsFirstPerson && play.City.Views.TryGetValue(_house, out var last) && last.IsReady && IsBehind(last) ? _house : 0;
    }

    private bool IsBehind(BuildingView house)
    {
        var site = house.Transform.AffineInverse();
        var from = site * BodyCamera.EyesOf(_feet, _tall, _afloat);
        return CameraRoom.WallsOf(house) is { } walls && (walls.HasPoint(from) || Sides.Any(side =>
            CameraRoom.ToBox(walls, from, site.Basis * _camera.Back.Rotated(Vector3.Up, side)) < RoomToLeave));
    }

    // The place is between the walls of a house. The yard and a porch before the door are still outside. A well has no
    // walls, so the camera stays behind the body.
    private int? HouseAt(float x, float z)
    {
        var cell = new Cell(Mathf.FloorToInt(x / 2), Mathf.FloorToInt(z / 2));
        foreach (var (id, view) in play.City.Views)
        {
            if (view.IsReady && view.Building.Covers(cell))
            {
                var place = view.Transform.AffineInverse() * new Vector3(x, view.Position.Y, z);
                return view.Building.Type != BuildingType.Well && view.Model.Room.HasPoint(new(place.X, place.Z)) && place.Z < view.Model.Places["Door"].Origin.Z ? id : null;
            }
        }
        return null;
    }
}
