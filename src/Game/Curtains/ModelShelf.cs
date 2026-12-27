using Terra.Game.Animals;
using Terra.Game.Audio;
using Terra.Game.Buildings;
using Terra.Game.Goods;
using Terra.Game.Life;
using Terra.Game.People;
using Terra.Game.Shell;
using Terra.Play.Civilizations;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Curtains;

/// <summary>
/// Reads the models and the sounds that a city needs, on other threads. Each kind keeps its models for the whole program, so only the first
/// city waits for them. Nobody else may ask for a model before the task ends.
/// <para>
/// Another thread that loads a file needs the frames of the main thread. With no curtain there are none, so the main thread
/// loads all of them itself.
/// </para>
/// </summary>
internal static class ModelShelf
{
    public static Task Load(SimWorld world)
    {
        (BuildingType, Civilization)[] buildings = [.. world.All<Building>().Select(item => item.Component).Where(building => !building.Kind.Open && building.Kind.Deck == null).Select(building => (building.Type, building.Builders)).Distinct()];
        Clothes[] clothes = [.. world.All<Culture>().Select(item => CivilizationKinds.Filled(item.Component.Civilization).Clothes!.Value).Append(CityLook.Kind.Clothes!.Value).Distinct()];
        return Task.WhenAll(
            Work(() => Sounds.Read([.. WorkSounds.Places.Values, Sound.River, Sound.Sea, Sound.WindInTrees, Sound.Crickets, Sound.WinterWind])),
            Work(() =>
            {
                foreach (var name in HerdLook.Models.Concat(FlockView.Kinds).Distinct())
                {
                    _ = AnimalModel.Of(name);
                }
            }),
            Work(() =>
            {
                foreach (var good in GoodKinds.All)
                {
                    foreach (var people in Enum.GetValues<Civilization>())
                    {
                        _ = GoodLooks.Of(good, people).Mesh;
                    }
                }
                foreach (var (type, builders) in buildings)
                {
                    _ = BuildingModel.Of(type, builders);
                }
            }),
            Work(() =>
            {
                var models = PeopleModels.Load().Result;
                foreach (var kind in clothes)
                {
                    _ = models.Of(kind);
                }
            }));
    }

    /// <summary>In another thread below the curtain, and here at once without one.</summary>
    public static Task Work(Action load)
    {
        if (Passage.HasCurtain)
        {
            return Task.Run(load);
        }
        load();
        return Task.CompletedTask;
    }
}
