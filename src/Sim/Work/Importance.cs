using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Core;

namespace Terra.Sim.Work;

/// <summary>How important a kind of work is for the city. It steers only the people who come alone.</summary>
public enum Importance : byte
{
    Low,
    Normal,
    High,
}

/// <summary>The choice of a city for all its workplaces of one type. It is its own entity. Without one, the choice is normal.</summary>
public sealed record WorkChoice(BuildingType Type, Importance Importance);

/// <summary>Reads and changes the choices.</summary>
public static class Importances
{
    public static Importance Of(World world, int city, BuildingType type) =>
        Ownership.All<WorkChoice>(world, city).FirstOrDefault(item => item.Component.Type == type).Component?.Importance ?? Importance.Normal;

    internal static void Choose(World world, int city, BuildingType type, Importance importance)
    {
        foreach (var (entity, choice) in Ownership.All<WorkChoice>(world, city))
        {
            if (choice.Type == type)
            {
                world.Destroy(entity);
            }
        }
        if (importance != Importance.Normal)
        {
            var entity = world.Create();
            world.Set(entity, new WorkChoice(type, importance));
            Ownership.Give(world, entity, city);
        }
    }
}
