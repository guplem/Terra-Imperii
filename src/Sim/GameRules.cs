using Terra.Sim.Achievements;
using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Costs;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Forests;
using Terra.Sim.Herding;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Knowledge;
using Terra.Sim.Lives;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Moods;
using Terra.Sim.Notices;
using Terra.Sim.Orders;
using Terra.Sim.Paths;
using Terra.Sim.Sight;
using Terra.Sim.Swimming;
using Terra.Sim.Trails;
using Terra.Sim.Transport;
using Terra.Sim.Water;
using Terra.Sim.Work;

namespace Terra.Sim;

public static class GameRules
{
    /// <summary>All systems of one world, in the order in which they run. Each world needs its own list.</summary>
    /// <param name="leaders">Who leads each city: see <see cref="MayorSystem"/>.</param>
    public static IReadOnlyList<ISystem> Systems(Func<int, Mayor?>? leaders = null)
    {
        var ways = new Ways();
        return
        [
            new MapSystem(ways), new StageSystem(ways), new KnowledgeSystem(), new HardTimesSystem(), new MayorSystem(ways, leaders), new DiplomacySystem(ways), new RaidSystem(), new DealSystem(), new RelationDiary(),
            new OrderSystem(ways), new SitePlanSystem(ways), new WaterSystem(), new AskSystem(), new HireSystem(ways),
            new NeedSystem(), new LifeSystem(), new MigrationSystem(ways), new TravellerSystem(ways), new HomeSystem(ways), new MoneySystem(ways), new MoodSystem(), new NoticeSystem(ways), new GraveSystem(ways),
            new FightSystem(ways), new PlanSystem(ways), new ActionSystem(ways), new CombatSystem(ways), new SiteWorkSystem(), new WageSystem(), new TransportSystem(ways), new WetSystem(ways), new FlockSystem(ways), new WildHerdSystem(), new ForestSystem(ways),
            new AchievementSystem(), new HistorySystem(), new SightSystem(), new TrailSystem(ways),
            new WaySystem(ways),
        ];
    }
}
