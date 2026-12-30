using Terra.Play.Orders;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Orders;

namespace Terra.Play.Build;

/// <summary>Changes many buildings to another type at once. Each one that does not fit stays as it is.</summary>
/// <param name="Design">The new building.</param>
/// <param name="Fits">The buildings that can change.</param>
/// <param name="Refused">The other ones, each with its reason.</param>
public sealed record Replacing(Design Design, IReadOnlyList<int> Fits, IReadOnlyList<(int Building, Refusal Reason)> Refused)
{
    /// <summary>A road and a bridge have no door, so the player places them by hand. A new farm needs the field of an old one.</summary>
    public static bool CanBecome(BuildingType old, BuildingType type) =>
        !BuildingKinds.IsOpen(type) && (BuildingKinds.RoleOf(type) != Role.Farm || BuildingKinds.RoleOf(old) == Role.Farm);

    public static Replacing Of(World world, IEnumerable<int> buildings, Design design)
    {
        List<int> fits = [];
        List<(int, Refusal)> refused = [];
        List<Building> coming = [];
        foreach (var id in buildings)
        {
            var reason = Demolishing.CheckReplace(world, new(id), design);
            if (reason == Refusal.None)
            {
                // Each of two huts can have room for a larger house, and both together have not.
                var next = Demolishing.Successor(world, world.Get<Building>(new(id)), design);
                reason = coming.All(other => Placement.IsApart(next, other)) ? Refusal.None : Refusal.HouseComesHere;
                coming.AddRange(reason == Refusal.None ? [next] : []);
            }
            if (reason == Refusal.None)
            {
                fits.Add(id);
            }
            else
            {
                refused.Add((id, reason));
            }
        }
        return new(design, fits, refused);
    }

    public Response Response => Fits.Count > 0
        ? new(Answer.Build, Refused.Count > 0 ? "order.replace-some" : "order.replace", [.. Fits.Select(id => new Replace(id, Design.Type, Design.People))])
        : Response.No(Refused.Count > 0 ? Refused[0].Reason : Refusal.Gone);
}
