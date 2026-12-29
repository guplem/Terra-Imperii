using System.Globalization;
using Calendar = Terra.Sim.Core.Calendar;
using Terra.Sim;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;
using Terra.Sim.Deposits;
using Terra.Sim.Diplomacy;
using Terra.Sim.Families;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Homes;
using Terra.Sim.Living;
using Terra.Sim.Money;
using Terra.Sim.Orders;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Measure;

/// <summary>
/// Plays many cities for some years with a good and a careless player, and prints how their people lived. Do it before
/// and after a change of the needs or of the work: deaths come from long walks and late evenings, and no small test
/// shows them.
/// </summary>
internal static class Lives
{
    private const int Look = 50;

    /// <summary>The first year shows a village. The wood of a city is only interesting after it.</summary>
    private const int Beginning = Calendar.TicksPerYear;

    public static void Print(int seeds, int years, bool hasAll, Importance wood, Materials materials, int neighbors, LandScale scale, int first = 1, bool isGoodOnly = false)
    {
        Console.WriteLine($"{seeds} cities, {years} years. The numbers of the people are sums, and the others are means of all cities.");
        Console.WriteLine();
        Console.WriteLine("| Player | City | People | Came | Born | Left | Hunger | Thirst | Cold | Most logs | Mean logs | Oldest pile, days | Oldest of all | Days with little food, % | Farmers then, % | Stones dug | Most in a year | Least left in a zone, % | Empty zones | First question about stone, year | Tools made | Tools broken |");
        Console.WriteLine("| --- | --- | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: |");
        List<(string, MoneyBook[])> purses = [];
        List<(string, ForestBook[])> forests = [];
        foreach (var isGood in isGoodOnly ? (bool[])[true] : [true, false])
        {
            var lives = Enumerable.Range(first, seeds).AsParallel().AsOrdered().Select(seed => Play((ulong)seed, years, isGood, wood, materials, neighbors, scale)).ToArray();
            var player = isGood ? "good" : "careless";
            Row(player, "own", [.. lives.Select(item => item.Own)]);
            Row(player, "neighbors", [.. lives.SelectMany(item => item.Others)]);
            for (var i = 0; hasAll && i < lives.Length; i++)
            {
                Row(player, $"seed {i + first}", [lives[i].Own]);
                foreach (var other in lives[i].Others)
                {
                    Row(player, $"neighbor {i + first}", [other]);
                }
            }
            forests.Add((player, [.. lives.Select(item => item.Forest)]));
            if (Player.Coins > 0)
            {
                purses.Add((player, [.. lives.Select(item => item.Money)]));
            }
        }
        foreach (var (player, books) in purses)
        {
            MoneyBook.Print(player, years, books);
        }
        foreach (var (player, books) in forests)
        {
            ForestBook.Print(player, books);
        }
    }

    private static (Life Own, Life[] Others, MoneyBook Money, ForestBook Forest) Play(ulong seed, int years, bool isGood, Importance wood, Materials materials, int neighbors, LandScale scale)
    {
        var world = NewGame.Create(GameChoices.Land(seed) with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, neighbors)], Materials = materials, Scale = scale }, GameRules.Systems());
        var player = new Player(isGood);
        var money = new MoneyBook();
        var forest = new ForestBook();
        forest.See(world);
        if (Player.Coins > 0)
        {
            CoinRules.Allow(world);
        }
        else if (Player.Coins < 0)
        {
            // In the place of the chest, so each person has the same number.
            world.Create();
        }
        if (wood != Importance.Normal)
        {
            OrderSystem.Give(world, new ChooseImportance(BuildingType.WoodCamp, wood));
        }
        var own = new Life(Ownership.FirstCity);
        Life[] others = [.. world.All<City>().Select(item => new Life(item.Entity.Id))];
        while (world.Now < (long)years * Calendar.TicksPerYear)
        {
            player.Tick(world);
            world.Tick();
            money.See(world);
            forest.See(world);
            if (world.Now % Look == 0)
            {
                own.See(world);
                foreach (var other in others)
                {
                    other.See(world);
                }
            }
        }
        return (own, others, money, forest);
    }

    private static void Row(string player, string city, Life[] lives)
    {
        string Mean(Func<Life, double> of, string format = "0") => lives.Length == 0 ? "" : lives.Average(of).ToString(format, CultureInfo.InvariantCulture);
        int Sum(Func<CityLog, int> of) => lives.Sum(life => of(life.Log));
        var places = lives.Sum(life => life.FarmPlaces);
        Console.WriteLine($"| {player} | {city} | {lives.Sum(life => life.People)} | {Sum(log => log.Arrived)} | {Sum(log => log.Born)} | {Sum(log => log.Left)} | "
            + $"{Sum(log => log.DiedOfHunger)} | {Sum(log => log.DiedOfThirst)} | {Sum(log => log.DiedOfCold)} | {Mean(life => life.MostLogs)} | {Mean(life => life.MeanLogs)} | "
            + $"{Mean(life => life.OldestPile / (double)Calendar.TicksPerDay, "0.0")} | {lives.Select(life => life.OldestPile / (double)Calendar.TicksPerDay).DefaultIfEmpty(0).Max().ToString("0.0", CultureInfo.InvariantCulture)} | {Mean(life => life.HungryShare)} | {(places == 0 ? "" : $"{lives.Sum(life => life.Farmers) * 100 / places}")} | "
            + $"{Mean(life => life.Dug)} | {lives.Select(life => life.MostInAYear).DefaultIfEmpty(0).Max()} | {Mean(life => life.LeastLeft)} | {lives.Sum(life => life.EmptyZones)} | "
            + $"{string.Join(' ', lives.Where(life => life.FirstQuestion > 0).Select(life => (life.FirstQuestion / (double)Calendar.TicksPerYear).ToString("0.0", CultureInfo.InvariantCulture)))} | {Mean(life => life.ToolsMade, "0.0")} | {Mean(life => life.ToolsBroken, "0.0")} |");
    }

    /// <summary>What the program saw of one city.</summary>
    private sealed class Life(int city)
    {
        private const int LittleFood = 250;
        private long _looks;
        private long _logs;
        private long _all;
        private long _hungry;
        private int _dugBefore;
        private readonly SortedDictionary<int, Deposit> _zones = [];

        public CityLog Log { get; private set; } = new(0, 0, 0, 0, 0, 0, 0);

        public int People { get; private set; }

        public int MostLogs { get; private set; }

        public long OldestPile { get; private set; }

        public double MeanLogs => _logs / (double)Math.Max(1, _looks);

        public double HungryShare => _hungry * 100.0 / Math.Max(1, _all);

        /// <summary>The farmers on the days with little food, and the places on the farms then.</summary>
        public long Farmers { get; private set; }

        public long FarmPlaces { get; private set; }

        /// <summary>The stones that people took out of the zones of this city.</summary>
        public int Dug { get; private set; }

        public int MostInAYear { get; private set; }

        /// <summary>In percent, of the zone that is nearest to its end.</summary>
        public int LeastLeft { get; private set; } = 100;

        public int EmptyZones { get; private set; }

        /// <summary>The tick when this city first asked for a place to dig, or 0.</summary>
        public long FirstQuestion { get; private set; }

        /// <summary>The game keeps the goods only of the first city.</summary>
        public int ToolsMade { get; private set; }

        public int ToolsBroken { get; private set; }

        private void SeeGround(World world)
        {
            var zones = Ownership.All<Building>(world, city).Select(item => Digging.Under(world, item.Component)?.Deposit).OfType<Deposit>().ToArray();
            foreach (var zone in zones)
            {
                _zones[zone.Zone] = zone;
            }
            foreach (var number in _zones.Keys.ToArray())
            {
                _zones[number] = world.All<Deposit>().First(item => item.Component.Zone == number).Component;
            }
            Dug = _zones.Values.Sum(zone => zone.Whole - zone.Left);
            EmptyZones = _zones.Values.Count(zone => zone.Left == 0);
            LeastLeft = _zones.Values.Select(zone => zone.Share).DefaultIfEmpty(100).Min();
            if (world.Now % Calendar.TicksPerYear == 0)
            {
                (MostInAYear, _dugBefore) = (Math.Max(MostInAYear, Dug - _dugBefore), Dug);
            }
            if (FirstQuestion == 0 && Ownership.All<Journey>(world, city).Any(item => item.Component.Purpose is Purpose.AskToDig or Purpose.AskToShare))
            {
                FirstQuestion = world.Now;
            }
        }

        public void See(World world)
        {
            SeeGround(world);
            Log = CityLog.Of(world, city);
            People = Ownership.All<Needs>(world, city).Count;
            if (People == 0)
            {
                return;
            }
            if (city == Ownership.FirstCity && GoodsLog.Of(world) is var log)
            {
                (ToolsMade, ToolsBroken) = (GoodKinds.Tools.Sum(tool => log.Made[tool]), GoodKinds.Tools.Sum(tool => log.Used[tool]));
            }
            _all++;
            if (world.Now > Beginning)
            {
                var logs = Pantry.Wood(world, city) - Ownership.All<Site>(world, city).Sum(item => Storage.Room(world, item.Entity, Good.Wood));
                _looks++;
                _logs += logs;
                MostLogs = Math.Max(MostLogs, logs);
            }
            OldestPile = Math.Max(OldestPile, Ownership.All<Pile>(world, city).Select(item => world.Now - item.Component.Since).DefaultIfEmpty(0).Max());
            if (Pantry.FoodDays(world, 0, city) >= LittleFood)
            {
                return;
            }
            _hungry++;
            if (Clock.IsWinter(world.Now))
            {
                return;
            }
            foreach (var (farm, building) in Ownership.All<Building>(world, city))
            {
                if (building.Type == BuildingType.Farm && Storage.IsReady(world, farm))
                {
                    FarmPlaces += building.Kind.Jobs;
                    Farmers += HireSystem.Workers(world, farm).Count;
                }
            }
        }
    }
}
