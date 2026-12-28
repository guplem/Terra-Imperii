using Terra.Play.Cities;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using SimLand = Terra.Sim.Terrain.Land;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>A quarrel that is already old, so that its soldiers come in the first minutes of the game.</summary>
internal static partial class Demo
{
    private const int Arms = 5;
    private const int Practice = 5_000;

    // Both cities get a training ground with arms. The rest is the work of the rules.
    private static void Raid(SimWorld world, int soldiers)
    {
        var neighbor = world.All<City>().Select(item => item.Entity.Id).FirstOrDefault();
        if (soldiers == 0 || neighbor == 0)
        {
            return;
        }
        var rules = world.Copy(GameRules.Systems());
        var (start, middle) = (Cell.Of(world.All<SimLand>()[0].Component.Start), Cell.Of(Ownership.Middle(world, neighbor)));
        foreach (var (city, east, south) in ((int, int, int)[])[(Ownership.FirstCity, -12, 8), (neighbor, middle.C - start.C + 8, middle.R - start.R + 6)])
        {
            // A hamlet cannot build it yet.
            StageRules.Open(rules, StageRules.Of(rules, new(BuildingType.TrainingGround)), city);
            if (Near(rules, BuildingType.TrainingGround, east, south, 0) is { } draft)
            {
                OrderSystem.Give(rules, draft.Order, 0, city);
                rules.Tick();
            }
        }
        Finish(rules);
        foreach (var (ground, building) in rules.All<Building>().Where(item => item.Component.Type == BuildingType.TrainingGround))
        {
            rules.Set(ground, new Stock(Amounts.Of([.. GoodKinds.All.Where(GoodKinds.IsArm).Select(good => (good, Arms))])));
        }
        foreach (var (person, _) in rules.Ours<Citizen>().Where(item => Body.IsAdult(item.Component, rules.Now)).Take(soldiers))
        {
            rules.Set(person, Skills.None.After(Skill.Fighting, Practice));
        }
        var wrong = rules.Create();
        rules.Set(wrong, new Grievance(neighbor, Ownership.FirstCity, GrievanceCause.Violence, Zone.Center, 0, Ownership.Middle(rules, neighbor), 60, Talks.Refused, rules.Now));
        // An army comes only behind closed doors.
        var known = rules.All<Relation>().FirstOrDefault(item => item.Component.From == neighbor && item.Component.To == Ownership.FirstCity).Entity;
        rules.Set(known == default ? rules.Create() : known, Relations.Of(rules, neighbor, Ownership.FirstCity) with { Stance = Stance.Closed, Since = rules.Now });
        rules.Set(rules.Create(), new Raid(neighbor, Ownership.FirstCity, wrong.Id, RaidStage.Plan, rules.Now));
        world.Become(rules.Copy([]));
    }
}
