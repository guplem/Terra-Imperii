using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>What each carrier of a store brings now.</summary>
public static class CarrierWords
{
    /// <summary>One line for each carrier, such as "Lucius Horatius: 2 logs to the store". It is empty for each other place.</summary>
    public static string Of(World world, Texts texts, Entity store) => !Storage.IsStore(world, store) || world.IsForeign(store.Id) ? ""
        : string.Join('\n', HireSystem.Workers(world, store).Select(carrier => texts["carrier.line", PersonWords.Name(world, texts, carrier.Id), Now(world, texts, carrier)]));

    private static string Now(World world, Texts texts, Entity carrier) =>
        world.TryGet<Errand>(carrier, out var errand) && errand is { Kind: ErrandKind.Haul, To: not 0 } && errand.Good != Good.Tool && world.Has<Building>(new(errand.To))
            ? texts["carrier.brings", texts[$"units.{errand.Good}", Math.Max(errand.Amount, Carriers.Holds(world, carrier, errand.Good))], PersonWords.Where(world, texts, carrier.Id, errand.To)]
            : PersonWords.Doing(world, texts, carrier.Id);
}
