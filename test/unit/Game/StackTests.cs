using Godot;
using Terra.Game.Goods;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Xunit;

namespace Terra.Game.Tests;

/// <summary>Things stand as in the real world: nothing floats, nothing crosses and nobody needs a ladder.</summary>
public sealed class StackTests
{
    private const float Reach = 2.05f;
    private const float Radius = GoodMeshes.LogRadius;

    private static readonly Lazy<string[]> AllMarks = new(() => [.. Glb.Names.SelectMany(name => new Glb(name).Markers.Keys).Where(StockPlaces.IsStock).Distinct().Order()]);

    /// <summary>Each look of each good with the number of each form that the game uses.</summary>
    public static TheoryData<Good, Civilization, int> AllForms
    {
        get
        {
            TheoryData<Good, Civilization, int> all = [];
            foreach (var good in GoodKinds.All)
            {
                foreach (var people in Enum.GetValues<Civilization>().DistinctBy(people => GoodLooks.Of(good, people)))
                {
                    for (var number = 0; number < Forms(good, people).Count; number++)
                    {
                        all.Add(good, people, number);
                    }
                }
            }
            return all;
        }
    }

    [Theory]
    [MemberData(nameof(AllForms))]
    public void Each_unit_rests_on_the_ground_or_on_units_below_it(Good good, Civilization people, int number)
    {
        var form = Forms(good, people)[number];
        for (var amount = 1; amount <= 90; amount++)
        {
            var units = Stacks.Of(GoodLooks.Of(good, people), amount, amount * 7, form).Select(unit => Middle(good, unit)).ToList();
            foreach (var unit in units)
            {
                Assert.True(unit.Y < 0.01f || IsHeld(good, people, form, unit, units), $"{amount} units: one at {unit} has no support.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllForms))]
    public void No_unit_goes_into_another_one_or_out_of_reach(Good good, Civilization people, int number)
    {
        var units = Stacks.Of(GoodLooks.Of(good, people), 90, 3, Forms(good, people)[number]).Select(unit => Middle(good, unit)).ToList();
        var body = Body(good);
        for (var i = 0; i < units.Count; i++)
        {
            Assert.InRange(units[i].Y + body.Y, 0, Reach);
            foreach (var other in units.Skip(i + 1))
            {
                var apart = (units[i] - other).Abs();
                var isFree = good == Good.Wood
                    ? apart.X > 1.85f || new Vector2(apart.Y, apart.Z).Length() > Radius * 1.96f
                    : good == Good.Water ? new Vector2(apart.X, apart.Z).Length() > body.X
                    : apart.X > body.X * 0.93f || apart.Z > body.Z * 0.93f || apart.Y > body.Y * 0.93f;
                Assert.True(isFree, $"Units at {units[i]} and {other} cross.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllForms))]
    public void Each_new_unit_changes_the_picture_and_moves_no_old_piece(Good good, Civilization people, int number)
    {
        var form = Forms(good, people)[number];
        var many = Stacks.Of(GoodLooks.Of(good, people), 90, 3, form).ToList();
        for (var amount = 1; amount < 90; amount++)
        {
            var few = Stacks.Of(GoodLooks.Of(good, people), amount, 3, form).ToList();
            Assert.Equal(many.Take(few.Count - 1), few.SkipLast(1));
            Assert.True(few[^1].Place.Origin.IsEqualApprox(many[few.Count - 1].Place.Origin), "The last piece is at another place.");
            Assert.NotEqual(few, Stacks.Of(GoodLooks.Of(good, people), amount + 1, 3, form));
        }
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(0.3f, 0, 0)]
    [InlineData(-0.2f, 0.3f, 0)]
    [InlineData(0.1f, 0.1f, 0.04f)]
    public void On_a_slope_a_block_stays_one_piece_and_no_corner_floats(float east, float south, float hollow)
    {
        float Land(float x, float z) => 5 + (east * x) + (south * z) + (hollow * x * x);
        var stack = new Transform3D(new Basis(Vector3.Up, 0.7f), new(3, 99, -2));
        var (middle, half) = (new Vector3(2.4f, 0, 0), new Vector2(1.2f, 0.6f));
        var foot = Footing.Under(stack, middle, half, Land);
        Assert.True(foot.Basis.IsEqualApprox(foot.Basis.Orthonormalized()), "The block changes its form.");
        Assert.True(foot.Basis.Determinant() > 0);
        for (var i = 0; i < 9; i++)
        {
            var place = foot * (middle + new Vector3(((i % 3) - 1) * half.X, 0, ((i / 3) - 1) * half.Y));
            Assert.InRange(place.Y - Land(place.X, place.Z), -0.13f, 0.045f);
        }
    }

    /// <summary>A new good fails here until it has its row in GoodLooks and a marker in a model.</summary>
    [Fact]
    public void Each_good_has_a_look_a_place_and_a_load()
    {
        foreach (var good in GoodKinds.All)
        {
            var look = GoodLooks.Of(good, Civilization.Rome);
            // A supper stands at the fire, which each home has.
            Assert.True(good == Good.Stew || AllMarks.Value.Any(mark => StockPlaces.Read(mark, Civilization.Rome).Good == good), $"No model has a marker for {good}.");

            // A person eats the supper from a bowl, and nobody carries the pot.
            Assert.Equal(GoodKinds.IsTool(good) || GoodKinds.IsArm(good) || good == Good.Stew, look.Load == Load.None);
            Assert.True(look.Units <= GoodKinds.Of(good).MostInLoad, $"One piece of {good} is more than a load.");
            foreach (var people in Enum.GetValues<Civilization>())
            {
                // The piece fits in its room, or it goes into the next one.
                var sculpt = new Sculpt();
                GoodLooks.Of(good, people).Draw(sculpt);
                var size = GoodLooks.Of(good, people).Size;

                // The handle of the pot over the fire goes up to the hook.
                var top = good == Good.Stew ? 0.85f : 0.7f;
                Assert.All(sculpt.Points, point => Assert.InRange(point.Y, -0.03f, top));
                Assert.InRange(sculpt.Points.Max(point => point.X) - sculpt.Points.Min(point => point.X), 0.1f, size.X * 1.15f);
            }
        }
        Assert.NotSame(GoodLooks.Of(Good.Bread, Civilization.Rome), GoodLooks.Of(Good.Bread, Civilization.Egypt));
        Assert.Same(GoodLooks.Of(Good.Grain, Civilization.Rome), GoodLooks.Of(Good.Grain, Civilization.Egypt));
    }

    // The wall of the basket ends 0.335 from the middle, and the next basket begins at the height of the layer.
    [Fact]
    public void The_flat_bread_stays_in_its_basket_and_below_the_next_one()
    {
        var sculpt = new Sculpt();
        GoodMeshes.FlatBread(sculpt);
        Assert.All(sculpt.Points, point => Assert.InRange(new Vector2(point.X, point.Z).Length(), 0, 0.335f));
        Assert.All(sculpt.Points, point => Assert.InRange(point.Y, 0.05f, GoodLooks.Of(Good.Bread, Civilization.Egypt).Size.Y));
    }

    // The card draws only the front of a face, so an open side shows a hole. A basket can stand with any side to the player.
    [Fact]
    public void Each_flat_bread_is_closed_on_all_sides()
    {
        foreach (var draw in (Action<Sculpt>[])[GoodMeshes.FlatBread, GoodMeshes.FlatLoaves])
        {
            var sculpt = new Sculpt();
            draw(sculpt);
            var edges = sculpt.Faces.Chunk(3).SelectMany(face => (int[][])[[face[0], face[1]], [face[1], face[2]], [face[2], face[0]]])
                .Select(edge => edge.Select(point => sculpt.Points[point].Snapped(0.0001f)).Order(Comparer<Vector3>.Create((a, b) => (a.X, a.Y, a.Z).CompareTo((b.X, b.Y, b.Z)))).ToArray())
                .CountBy(edge => (edge[0], edge[1]));
            Assert.All(edges, edge => Assert.Equal(2, edge.Value));
        }
    }

    // The models have them in the names of their markers.
    private static List<Form> Forms(Good good, Civilization people) =>
        [.. AllMarks.Value.Select(mark => StockPlaces.Read(mark, people)).Where(mark => mark.Good == good).Select(mark => mark.Form).Append(GoodLooks.Of(good, people).Loose).Distinct()];

    // The middle of the foot. A log turns around its axis, so its own foot can be at the top.
    private static Vector3 Middle(Good good, Unit unit)
    {
        var radius = new Vector3(0, Radius, 0);
        return good == Good.Wood ? (unit.Place * radius) - radius : unit.Place.Origin;
    }

    // The body of one unit. The neck of a sack does not count, because it goes between the sacks above.
    internal static Vector3 Body(Good good) => good switch
    {
        Good.Wood => new(GoodMeshes.LogLength, Radius * 2, Radius * 2),
        Good.Straw => new(1.1f, 0.31f, 0.33f),
        Good.Bread or Good.Stone or Good.Ore or Good.Charcoal or Good.Clay or Good.Berries or Good.Greens or Good.Meat => new(0.67f, 0.43f, 0.67f),
        Good.WoodSpear or Good.StoneSpear or Good.HardenedSpear => new(1.86f, 0.05f, 0.07f),
        _ when GoodKinds.IsTool(good) => new(0.96f, 0.05f, 0.33f),
        Good.Spear => new(1.92f, 0.05f, 0.05f),
        Good.Sword => new(0.66f, 0.05f, 0.15f),
        Good.Sling => new(0.33f, 0.04f, 0.18f),
        Good.Shield => new(0.62f, 0.075f, 0.62f),
        Good.Water => new(0.4f, 0.6f, 0.4f),
        Good.Pot => new(0.36f, 0.4f, 0.36f),
        Good.Bricks => new(0.45f, 0.25f, 0.31f),
        Good.Metal => new(0.46f, 0.085f, 0.14f),
        Good.Block => new(0.5f, 0.29f, 0.33f),
        _ => new(0.48f, 0.5f, 0.4f),
    };

    private static bool IsHeld(Good good, Civilization people, Form form, Vector3 unit, List<Vector3> units)
    {
        if (good == Good.Wood)
        {
            // It touches a log on each side, or a log and a post.
            var touching = units.Where(other => Math.Abs(other.X - unit.X) < 0.5f && other.Y < unit.Y - 0.1f
                && new Vector2(other.Y - unit.Y, other.Z - unit.Z).Length() < Radius * 2.1f).ToList();
            var post = ((form.Wide - 1) * form.Apart * Radius) + Radius;
            bool Has(int side) => touching.Any(other => (other.Z - unit.Z) * side > 0.05f)
                || (form.HasPosts && post - (unit.Z * side) < Radius * 1.1f);
            return touching.Count > 0 && Has(-1) && Has(1);
        }

        // The units below hold it when they are on all sides of its middle, or right below it.
        var body = Body(good);
        var below = units.Where(other => unit.Y - other.Y - GoodLooks.Of(good, people).Size.Y is > -0.02f and < 0.02f
            && Math.Abs(other.X - unit.X) < body.X && Math.Abs(other.Z - unit.Z) < body.Z).ToList();
        return below.Any(other => Math.Abs(other.X - unit.X) < body.X / 2 && Math.Abs(other.Z - unit.Z) < body.Z / 2)
            || (below.Any(other => other.X < unit.X && other.Z < unit.Z) && below.Any(other => other.X > unit.X && other.Z > unit.Z));
    }
}
