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
using Terra.Sim.Homes;
using Terra.Sim.Living;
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

    public static void Print(int seeds, int years, bool hasAll, Effort wood, Materials materials, int neighbors, LandScale scale)
    {
        Console.WriteLine($"{seeds} cities, {years} years. The numbers of the people are sums, and the others are means of all cities.");
        Console.WriteLine();
        Console.WriteLine("| Player | City | People | Came | Born | Left | Hunger | Thirst | Cold | Most logs | Mean logs | Oldest pile, days | Oldest of all | Days with little food, % | Farmers then, % | Stones dug | Most in a year | Least left in a zone, % | Empty zones | First question about stone, year |");
        Console.WriteLine("| --- | --- | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: | --: |");
        foreach (var isGood in (bool[])[true, false])
        {
            var lives = Enumerable.Range(1, seeds).AsParallel().AsOrdered().Select(seed => Play((ulong)seed, years, isGood, wood, materials, neighbors, scale)).ToArray();
            var player = isGood ? "good" : "careless";
            Row(player, "own", [.. lives.Select(item => item.Own)]);
            Row(player, "neighbors", [.. lives.SelectMany(item => item.Others)]);
            for (var i = 0; hasAll && i < lives.Length; i++)
            {
                Row(player, $"seed {i + 1}", [lives[i].Own]);
                foreach (var other in lives[i].Others)
                {
                    Row(player, $"neighbor {i + 1}", [other]);
                }
            }
        }
        PrintMinutes(seeds);
    }

    private static (Life Own, Life[] Others) Play(ulong seed, int years, bool isGood, Effort wood, Materials materials, int neighbors, LandScale scale)
    {
        var world = NewGame.Create(GameChoices.Land(seed) with { Neighbors = [.. Enumerable.Repeat(Civilization.Rome, neighbors)], Materials = materials, Scale = scale }, GameRules.Systems());
        var player = new Player(isGood);
        HashSet<int> going = [];
        if (wood != Effort.Normal)
        {
            OrderSystem.Give(world, new ChooseEffort(BuildingType.WoodCamp, wood));
        }
        var own = new Life(Ownership.FirstCity);
        Life[] others = [.. world.All<City>().Select(item => new Life(item.Entity.Id))];
        while (world.Now < (long)years * Calendar.TicksPerYear)
        {
            player.Tick(world);
            world.Tick();
            foreach (var (person, errand) in world.All<Errand>())
            {
                var isMine = Ownership.Of(world, person) == Ownership.FirstCity && errand.From == 0 && world.Has<Household>(new(errand.To));
                if (!isMine) { going.Remove(person.Id); }
                else if (going.Add(person.Id))
                {
                    var key = $"TRIP {isGood} {Clock.SeasonOf(world.Now)} " + (errand.List is { } list ? "keeper " + (world.Has<Job>(person) ? "worker " : "") + GoodKinds.All.Count(g => list[g] > 0) + (list[Good.Wood] > 0 ? "W" : "") : "helper");
                    Trips.AddOrUpdate(key, 1, (_, old) => old + 1);
                }
            }
            if (world.Now % Look == 0)
            {
                own.See(world);
                foreach (var other in others)
                {
                    other.See(world);
                }
                if (world.Now is 6000 or 18000 or 36000 or 72000)
                {
                    lock (Minutes)
                    {
                        var row = Minutes.TryGetValue((isGood, world.Now), out var old) ? old : Minutes[(isGood, world.Now)] = new long[5];
                        foreach (var (person, citizen) in Ownership.All<Terra.Sim.Citizens.Citizen>(world, Ownership.FirstCity))
                        {
                            row[0]++;
                            if (!Terra.Sim.Citizens.Body.IsAdult(citizen, world.Now)) { continue; }
                            row[1]++;
                            row[!world.TryGet<Job>(person, out var job) ? 4 : Storage.IsStore(world, new(job.Workplace)) ? 3 : 2]++;
                        }
                    }
                }
            }
        }
        return (own, others);
    }

    private static readonly Dictionary<(bool, long), long[]> Minutes = [];
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> Trips = [];

    public static void PrintMinutes(int seeds)
    {
        foreach (var (key, count) in Trips.OrderBy(item => item.Key)) { Console.WriteLine($"{key} {count}"); }
        foreach (var ((isGood, now), row) in Minutes.OrderBy(item => (!item.Key.Item1, item.Key.Item2)))
        {
            Console.WriteLine($"MIN {isGood} {now / 600} " + string.Join(' ', row.Select(value => (value / (double)seeds).ToString("0.0", CultureInfo.InvariantCulture))));
        }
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
            + $"{string.Join(' ', lives.Where(life => life.FirstQuestion > 0).Select(life => (life.FirstQuestion / (double)Calendar.TicksPerYear).ToString("0.0", CultureInfo.InvariantCulture)))} |");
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
