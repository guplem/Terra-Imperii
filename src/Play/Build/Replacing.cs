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
    /// <summary>A farm needs a field, and a road and a bridge have no door, so the player places them by hand.</summary>
    public static bool CanBecome(BuildingType type) => BuildingKinds.RoleOf(type) != Role.Farm && !BuildingKinds.IsOpen(type);

    public static Replacing Of(World world, IEnumerable<int> buildings, Design design)
    {
        var checks = buildings.Select(id => (id, Reason: Demolishing.CheckReplace(world, new(id), design))).ToArray();
        return new(
            design,
            [.. checks.Where(check => check.Reason == Refusal.None).Select(check => check.id)],
            [.. checks.Where(check => check.Reason != Refusal.None)]);
    }

    public Response Response => Fits.Count > 0
        ? new(Answer.Build, Refused.Count > 0 ? "order.replace-some" : "order.replace", [.. Fits.Select(id => new Replace(id, Design.Type, Design.People))])
        : Response.No(Refused.Count > 0 ? Refused[0].Reason : Refusal.Gone);
}
