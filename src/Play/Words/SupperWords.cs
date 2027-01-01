using Terra.Sim.Actions;
using Terra.Sim.Buildings;
using Terra.Sim.Citizens;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Homes;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>The supper of a family in words: the jar, the pot, the meal and who waits for it.</summary>
public static class SupperWords
{
    /// <summary>What the keeper does for the meal now.</summary>
    internal static string Cooks(World world, Texts texts, Entity person, Errand errand, Act act)
    {
        var hasJar = world.Get<Hands>(person).Load == Good.Water;
        return texts[act.Deed switch
        {
            Deed.Walk or Deed.Enter when hasJar => "goes.Cook.jar",
            Deed.Walk or Deed.Enter when Storage.Held(world, new(errand.To), Good.Water) == 0 => "goes.Cook.water",
            Deed.Walk or Deed.Enter => "goes.Cook",
            Deed.Cook => "does.Cook",
            Deed.Kindle => "does.Cook.fire",
            Deed.Put => "does.Cook.put",
            Deed.Drink => "does.Drink",
            Deed.Fill => "does.Fill",
            _ => "goes.Cook",
        }];
    }

    /// <summary>A person who eats from the pot of the own home, or null for each other meal.</summary>
    internal static string? Eats(World world, Texts texts, Entity person, Errand errand, bool isOnTheWay)
    {
        if (errand is not { Kind: ErrandKind.Eat, Good: Good.Stew } || FamilyWords.HomeOf(world, person.Id) is not (> 0 and var home) || !Supper.IsWarm(world, new(home)))
        {
            return null;
        }
        var isTogether = world.All<Resident>().Any(item => item.Component.Home == home && item.Entity != person
            && world.TryGet<Doing>(item.Entity, out var doing) && doing.Act is { Deed: Deed.Eat, Good: Good.Stew });
        return texts[isOnTheWay ? "goes.Eat.warm" : isTogether ? "does.Eat.together" : "does.Eat.warm"];
    }

    /// <summary>What happens at the fire of a home now, or null.</summary>
    internal static string? Of(World world, Texts texts, Entity home) =>
        world.All<Doing>().Any(item => item.Component.Act is { Deed: Deed.Cook } act && act.Target == home.Id) ? texts["brief.cooks"]
        : Supper.IsHot(world, home) ? texts["brief.supper"]
        : Suppers.Lack(world, home) is not SupperLack.None and var lack ? texts[$"brief.supper.{lack}"]
        : null;

    /// <summary>What the player can do about it, or null.</summary>
    internal static string? Help(World world, Texts texts, Entity home) =>
        Suppers.Lack(world, home) is not SupperLack.None and var lack ? texts[$"home.supper.{lack}", Suppers.FarWater] : null;
}
