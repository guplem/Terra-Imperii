using Terra.Game.Shell;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
using Terra.Sim.Work;
using SimWorld = Terra.Sim.Core.World;

namespace Terra.Game.Play;

/// <summary>A neighbor that begins a deal. In a normal game it comes only after a long friendship.</summary>
internal static partial class Demo
{
    private const int Asked = 1;
    private const int Needed = 3;

    // Two metres, so nobody stands in another one.
    private const int Beside = 2_000;

    // In a normal game, the cities take turns, so two messengers rarely wait at the same time.
    private static void Greet(SimWorld world, int cities)
    {
        var door = (Squares.Of(world, Ownership.FirstCity).Select(square => (Building?)world.Get<Building>(square)).FirstOrDefault()
            ?? world.Ours<Building>().First(item => item.Component.Role == Role.Store).Component).Entrance.Center;
        foreach (var (number, city) in Ownership.Cities(world).Skip(1).Take(cities).Index())
        {
            var person = Ownership.All<Citizen>(world, city).First(item => Body.IsAdult(item.Component, world.Now)).Entity;
            world.Set(person, door with { X = door.X + (number * Beside) });
            world.Remove<Errand>(person);
            world.Remove<Terra.Sim.Actions.Doing>(person); // Else the old work goes on, and nobody looks at the sun.
            world.Set(person, new Journey(Ownership.FirstCity, Purpose.Greet, 0, Stage.Wait, world.Now, Load.None, Load.None, Tone: Journey.TonesOf(Purpose.Greet)[0]));
        }
    }

    // The messenger who waits here now brings a lesson, and asks a little stone for it. Or the people of the messenger need stone, and pay with wood.
    private static void Offer(SimWorld rules)
    {
        if (Arguments.Value("offer") is not { } piece)
        {
            return;
        }
        var (person, journey) = rules.All<Journey>().First(item => item.Component is { Host: Ownership.FirstCity, Stage: Stage.Wait });
        var isNeed = Enum.TryParse<Topic>(piece, out var topic);
        if (!isNeed)
        {
            // Nobody can teach what the city is not ready for, and such a deal ends as soon as the messenger is home.
            var taught = Enum.Parse<Piece>(piece);
            KnowledgeRules.Teach(rules, [taught], Ownership.Of(rules, person));
            KnowledgeRules.Teach(rules, Books.Row(Culture.Of(rules, journey.Host), taught).Needs);
        }
        var gives = isNeed ? DealPart.Goods(Good.Wood, 2) : DealPart.Teach(Enum.Parse<Piece>(piece));
        var deal = rules.Create();
        rules.Set(deal, new Deal(Ownership.Of(rules, person), journey.Host, new([gives]), new([DealPart.Goods(Good.Stone, isNeed ? Needed : Asked)]), DealState.Offered, rules.Now));
        rules.Set(person, journey with { Purpose = Purpose.Propose, Subject = deal.Id, Gives = Load.None, Gets = Load.None, Tone = Trait.None, Topic = topic });
    }

    // A square in the middle of its work: an agreed deal, a no, goods that come together, and orders that wait.
    private static void FillSquare(SimWorld rules)
    {
        if (Arguments.Value("orders") is null)
        {
            return;
        }
        int[] cities = [.. Ownership.Cities(rules).Skip(1)];
        var (first, last) = (cities[0], cities[^1]);
        void Order(int city, DealPart gives, DealPart gets, DealState state = DealState.Waiting, Objection why = Objection.None)
        {
            var deal = rules.Create();
            rules.Set(deal, new Deal(Ownership.FirstCity, city, new([gives]), new([gets]), state, rules.Now, Why: why));
            if (state == DealState.Agreed)
            {
                Promises.Begin(rules, deal, Ownership.FirstCity, city, gives);
                Promises.Begin(rules, deal, city, Ownership.FirstCity, gets);
            }
        }
        Order(first, DealPart.Goods(Good.Wood, 3), DealPart.Goods(Good.Stone, 1), DealState.Agreed);
        Order(last, DealPart.Goods(Good.Berries, 1), DealPart.Goods(Good.Stone, 4), DealState.Refused, Objection.TooLittle);
        Order(first, DealPart.Goods(Good.Grain, 2), DealPart.Goods(Good.Clay, 2));
        Order(last, DealPart.Goods(Good.Stone, 2), DealPart.Goods(Good.Straw, 2));
        Order(last, DealPart.Goods(Good.Bread, 1), DealPart.PeaceFor(Peaces.Year));
        rules.Set(Squares.Of(rules, Ownership.FirstCity).First(), new Stock(Amounts.Of((Good.Wood, 6), (Good.Grain, 3))));
        rules.Tick();
    }
}
