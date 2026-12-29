using Terra.Game.Shell;
using Terra.Play.Cities;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Citizens;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.Knowledge;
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
        var door = world.Ours<Building>().First(item => item.Component.Role == Role.Store).Component.Entrance.Center;
        foreach (var (number, city) in Ownership.Cities(world).Skip(1).Take(cities).Index())
        {
            var person = Ownership.All<Citizen>(world, city).First(item => Body.IsAdult(item.Component, world.Now)).Entity;
            world.Set(person, door with { X = door.X + (number * Beside) });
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
        var gives = isNeed ? DealPart.Goods(Good.Wood, 2) : DealPart.Teach(Enum.Parse<Piece>(piece));
        var deal = rules.Create();
        rules.Set(deal, new Deal(Ownership.Of(rules, person), journey.Host, new([gives]), new([DealPart.Goods(Good.Stone, isNeed ? Needed : Asked)]), DealState.Offered, rules.Now));
        rules.Set(person, journey with { Purpose = Purpose.Propose, Subject = deal.Id, Gives = Load.None, Gets = Load.None, Tone = Trait.None, Topic = topic });
    }
}
