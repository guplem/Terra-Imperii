using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Terrain.Maps;

namespace Terra.Sim.Terrain.Generation;

/// <summary>Runs the stages in order, and puts the land, its materials and the trees in the world.</summary>
internal static class LandGenerator
{
    private const int ScarceShare = 8;

    public static void Fill(World world, ulong seed, Materials materials = Materials.Plenty, LandScale scale = LandScale.Small, IReadOnlyList<MaterialKind>? kinds = null)
    {
        var draft = new LandDraft(scale);
        var noise = new FixedNoise(seed);
        HeightStage.Run(draft, noise);
        // A longer river has more fords, so that the way to one is never long.
        var fords = 2 << (int)scale;
        Finish(world, draft, noise, [.. RiverRoute.All(draft, noise).Select(line => new RiverCourse(line, fords))], materials, kinds ?? MaterialKinds.All);
    }

    /// <summary>The land of a real place. Its file gives the heights, the rivers, the plants and the famous quarries.</summary>
    public static void Fill(World world, RealMap map, Materials materials = Materials.Plenty)
    {
        var noise = new FixedNoise(map.Seed);
        Finish(world, RealStage.Run(map, noise), noise, map.Rivers, materials, MaterialKinds.All);
    }

    private static void Finish(
        World world, LandDraft draft, FixedNoise noise, IReadOnlyList<RiverCourse> rivers, Materials materials, IReadOnlyList<MaterialKind> kinds)
    {
        foreach (var river in rivers)
        {
            RiverCarver.Run(draft, river);
        }
        FieldStage.Run(draft, noise);
        RiverWater.Settle(draft);
        var deposits = new DepositStage(draft, noise);
        // The known places first, because the settlers must not begin on one.
        foreach (var (kind, at) in draft.Real?.Famous ?? [])
        {
            deposits.Add(kind, MaterialKinds.Famous, at.X, at.Z);
        }
        var start = StartSite.Find(draft);
        var walks = new Walks(Made(), start.X, start.Z);
        foreach (var kind in kinds)
        {
            deposits.Fill(kind, start, walks);
        }

        var land = Made();
        world.Set(world.Create(), land);
        var reach = new Reach(land);
        var number = 0;
        foreach (var at in deposits.Rocks(reach))
        {
            var entity = world.Create();
            world.Set(entity, at);
            world.Set(entity, new StoneOutcrop(700 + noise.Below(601, 50, number, 0), noise.Below(360, 51, number, 0)));
            number++;
        }
        foreach (var (at, tree) in ForestStage.Grow(draft, noise, start).Where(item => reach.Beside(item.At.X, item.At.Z)))
        {
            var entity = world.Create();
            world.Set(entity, at);
            world.Set(entity, tree);
        }
        foreach (var zone in deposits.Zones)
        {
            var units = materials == Materials.Scarce ? zone.Units / ScarceShare : zone.Units;
            world.Set(world.Create(), new Deposit(zone.Number, zone.Kind.Good, units, units, zone.Heart));
        }

        Land Made() => new(
            draft.Columns, draft.Rows, start, draft.Height, draft.Water, draft.Ground, draft.Fresh, deposits.Zone, deposits.Rich);
    }
}
