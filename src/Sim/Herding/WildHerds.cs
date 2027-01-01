using Terra.Sim.Core;

namespace Terra.Sim.Herding;

/// <summary>What happens to a wild herd: it walks, runs away, loses an animal and gets young.</summary>
public static class WildHerds
{
    /// <summary>After a flight, they stand and listen for so many ticks.</summary>
    private const int Rest = 250;

    /// <summary>They try these turns, in degrees, until a way is free.</summary>
    private static readonly int[] Turns = [0, 25, 335, 50, 310, 80, 280, 110, 250, 145, 215, 180];

    /// <summary>A new herd in the land.</summary>
    public static Entity Add(World world, HerdType type, Position home, int grown, int young, Position? from = null)
    {
        var entity = world.Create();
        var herd = new WildHerd(type, Bits(grown + young), Bits(grown + young) & ~Bits(grown), home, from ?? home, from ?? home, world.Now, world.Now, false, Today(world), world.Now, home.X / 100 % 360);
        world.Set(entity, herd);
        world.Set(entity, herd.From);
        return entity;
    }

    /// <summary>The herd runs away from a place, on the first free way.</summary>
    /// <param name="starts">The first step. A herd that hears the spear land does not run before that.</param>
    internal static void Scare(World world, Entity entity, Position danger, long starts, OpenLand land)
    {
        var herd = world.Get<WildHerd>(entity);
        var at = Herds.At(herd, starts);
        var (x, z) = ((long)at.X - danger.X, (long)at.Z - danger.Z);
        var length = Math.Max(1, WholeMath.Root((x * x) + (z * z)));
        foreach (var part in (int[])[100, 60, 35])
        {
            foreach (var turn in Turns)
            {
                var (sin, cos) = ((long)Compass.Sin(turn), (long)Compass.Cos(turn));
                var far = herd.Life.Flight * (long)part / 100;
                var to = new Position(
                    at.X + (int)(((x * cos) - (z * sin)) / Compass.One * far / length), at.Z + (int)(((x * sin) + (z * cos)) / Compass.One * far / length));
                if (land.HasWay(at, to))
                {
                    Go(world, entity, herd, at, to, starts, herd.Kind.Run, true);
                    return;
                }
            }
        }
    }

    /// <summary>A walk of the herd in a straight line.</summary>
    internal static void Go(World world, Entity entity, WildHerd herd, Position from, Position to, long starts, int pace, bool flees = false)
    {
        var length = WholeMath.Root(Herds.Apart(from, to));
        world.Set(entity, herd with { From = from, To = to, Since = starts, Until = starts + (length / pace) + 1, Flees = flees });
    }

    /// <summary>The herd may think about its next walk.</summary>
    internal static bool IsRested(WildHerd herd, long now, int rest) => now >= herd.Until + (herd.Flees ? Rest : rest);

    /// <summary>This animal is gone. A herd with none goes away.</summary>
    internal static void Lose(World world, Entity entity, int animal)
    {
        var herd = world.Get<WildHerd>(entity);
        var left = herd with { Animals = herd.Animals & ~(1 << animal), Young = herd.Young & ~(1 << animal) };
        if (left.Animals == 0)
        {
            world.Destroy(entity);
            return;
        }
        world.Set(entity, left);
    }

    /// <summary>The first look of a new day. The young of the last time are grown, and each pair gets another one.</summary>
    internal static WildHerd Wake(WildHerd herd, int today, int taken = 0)
    {
        var next = herd with { Day = today };
        if (!herd.Life.Births.Contains(Clock.SeasonOf((long)today * Calendar.TicksPerDay)))
        {
            return next;
        }
        var (pairs, animals, young) = (Herds.Grown(herd) / 2, herd.Animals, 0);
        for (var number = 0; number < herd.Kind.Most && pairs > 0; number++)
        {
            if (((animals | taken) & (1 << number)) == 0)
            {
                (animals, young, pairs) = (animals | (1 << number), young | (1 << number), pairs - 1);
            }
        }
        return next with { Animals = animals, Young = young };
    }

    internal static int Today(World world) => (int)(world.Now / Calendar.TicksPerDay);

    private static int Bits(int count) => (1 << count) - 1;
}
