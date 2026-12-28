using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Transport;
using Terra.Sim.Work;

namespace Terra.Play.Words;

/// <summary>What each person of a store brings now.</summary>
public static class CarrierWords
{
    /// <summary>One line for each person of the store, such as "Lucius Horatius: 2 logs to the store". It is empty for each other place.</summary>
    public static string Of(World world, Texts texts, Entity store) => !Storage.IsStore(world, store) || world.IsForeign(store.Id) ? ""
        : string.Join('\n', HireSystem.Workers(world, store).Select(carrier => texts["carrier.line", PersonWords.Name(world, texts, carrier.Id), Now(world, texts, carrier)]));

    /// <summary>The people of a workplace. The city wants fewer people in a store than the player can give it, and the words say so.</summary>
    public static string Count(World world, Texts texts, Entity workplace, int workers, int jobs) =>
        Storage.IsStore(world, workplace) && StoreWork.Wanted(world, workplace) is var wanted && wanted < jobs
            ? texts["carrier.count", workers, wanted, jobs] : texts["workers", workers, jobs];

    /// <summary>The good that this person brings now, or none.</summary>
    public static Good Brings(World world, Entity carrier) =>
        world.TryGet<Errand>(carrier, out var errand) && errand is { Kind: ErrandKind.Haul, To: not 0 } && !GoodKinds.IsTool(errand.Good) && world.Has<Building>(new(errand.To)) ? errand.Good : Good.None;

    private static string Now(World world, Texts texts, Entity carrier) =>
        Brings(world, carrier) != Good.None && world.TryGet<Errand>(carrier, out var errand)
            ? texts["carrier.brings", texts[$"units.{errand.Good}", Math.Max(errand.Amount, Carriers.Holds(world, carrier, errand.Good))], PersonWords.Where(world, texts, carrier.Id, errand.To)]
            : PersonWords.Doing(world, texts, carrier.Id);
}
