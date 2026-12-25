using Terra.Play.Words;
using Terra.Sim.Actions;
using Terra.Sim.Citizens;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Living;

namespace Terra.Play.Fights;

/// <summary>Why somebody fights, holds a place or runs, in words.</summary>
public static class FightWords
{
    /// <summary>With less health, the wound is the reason to run. Else it is the number of the enemies.</summary>
    private const int BadlyHurt = 500;
    private const int Healthy = 950;

    /// <summary>What the person does because of a fight, or null for a person who does something else.</summary>
    public static string? Doing(World world, Texts texts, int person)
    {
        var entity = new Entity(person);
        if (world.Has<Flight>(entity))
        {
            return texts[Health(world, person) < BadlyHurt ? "fight.runs.hurt" : "fight.runs.danger"];
        }
        var deed = world.TryGet<Doing>(entity, out var doing) ? doing.Act.Deed : Deed.Wait;
        if (world.Has<Fighter>(entity) && Foes.TargetOf(world, person) is > 0 and var target && world.Has<Citizen>(new(target)))
        {
            return texts["fight.fights", PersonWords.Name(world, texts, target)];
        }
        if (deed is Deed.Strike or Deed.Guard or Deed.Dodge || world.Has<Fighter>(entity))
        {
            return texts["fight.in"];
        }
        // To eat and to sleep have their own words.
        if (!world.TryGet<Duty>(entity, out var duty) || world.Has<Terra.Sim.Work.Errand>(entity))
        {
            return null;
        }
        return deed == Deed.Take || (doing != null && IsGround(world, doing.Act.Target)) ? texts["fight.arms"] : texts[$"duty.{duty.Kind}"];
    }

    /// <summary>The health as words for the panel, or null for a healthy person.</summary>
    public static string? Wound(World world, Texts texts, int person) =>
        !world.Has<Wound>(new(person)) || Health(world, person) >= Healthy ? null
        : texts[Health(world, person) < BadlyHurt ? "fight.wound.bad" : "fight.wound", Health(world, person) / 10];

    /// <summary>From 0 to 1000.</summary>
    public static int Health(World world, int person) => world.TryGet<Needs>(new(person), out var needs) ? needs.Health : Needs.Full;

    private static bool IsGround(World world, int building) => world.TryGet<Terra.Sim.Buildings.Building>(new(building), out var place)
        && place.Role == Terra.Sim.Buildings.Role.Training;
}
