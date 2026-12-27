using Godot;
using Spin = System.Numerics.Quaternion;
using Vector3 = System.Numerics.Vector3;

namespace Terra.Game.People;

/// <summary>Draws what a fighter has: the armor over the clothes, and the shield or the bow in the left hand.</summary>
internal sealed class Gear
{
    // From far, the clothes grow more than a thing with its own color (people.gdshaderinc). The armor must stay over them.
    private const float ArmorGrows = 1.9f;

    // The numbers of `art/people/bodies/weapons.py`: where the string meets the bow, its way from the hand, and how the
    // bow bends. A test compares them.
    private const float BowTip = 0.60f;
    private const float Brace = 0.155f;
    private const float FullPull = 0.5f;
    private const float Deeper = 0.9f;
    private const float Lower = 0.16f;

    // From the wrist to the middle of the closed hand, and how a thing sits there (`Pose.left_frame` in `art/people`).
    private static readonly Vector3 Palm = new(0.082f, -0.036f, 0.004f);
    private static readonly Spin Sits = new(0.5f, 0.5f, 0.5f, 0.5f);

    // The large shield of `art/people/kit/measure.py`. In its model, X goes to its front, Y to its side and Z to its top.
    // X is where its sides are, a little behind the hand. The others are half the width and half the height.
    private static readonly Vector3 LargeShield = new(-0.023f, 0.335f, 0.52f);
    private const float OverGround = 0.012f;
    private const float UnderTheMiddle = 0.14f;
    private const float FarthestShield = 0.76f;
    private const float ShieldFront = 0.092f;
    private const float RollStep = 0.01f;

    private readonly Batch?[,] _armor = new Batch?[Enum.GetValues<Figure>().Length, PeopleModels.Levels];
    private readonly Batch?[,] _changing = new Batch?[Enum.GetValues<Figure>().Length, PeopleModels.Levels];
    private readonly Things?[] _left = new Things?[Enum.GetValues<LeftHand>().Length];
    private readonly Things _string;

    public Gear(Node parent, PeopleModels models, Material skin, Material changing, Material thing, Material fadingThing)
    {
        foreach (var figure in models.Armored)
        {
            for (var level = 0; level < PeopleModels.Levels; level++)
            {
                _armor[(int)figure, level] = new Batch(parent, models.Armor(figure, level), skin, GeometryInstance3D.ShadowCastingSetting.Off);
                _changing[(int)figure, level] = new Batch(parent, models.Armor(figure, level), changing, GeometryInstance3D.ShadowCastingSetting.Off);
            }
        }
        foreach (var left in Enum.GetValues<LeftHand>().Skip(1))
        {
            _left[(int)left] = new Things(parent, models.Thing(left.ToString()), thing, fadingThing);
        }
        _string = new Things(parent, models.Thing("String"), thing, fadingThing, GeometryInstance3D.ShadowCastingSetting.Off);
        All = [.. _armor.Cast<Batch?>(), .. _changing.Cast<Batch?>(), .. _left.OfType<Things>().Append(_string).SelectMany(things => things.All)];
    }

    public Batch?[] All { get; }

    /// <summary>
    /// Where the arms of a fighter are before the eyes. The weapon must show, and a shield must not hide the other
    /// fighter. The camera goes on at an even speed in a dodge, so the arms do not follow the hips.
    /// </summary>
    public static Vector3 ArmsBeforeEyes(Person person)
    {
        var hips = person.Pose.Places[0];

        // In an attack the shield goes aside. Then the arms can come higher, so that the player sees the blade.
        var (raised, aside) = ShieldOf(person);
        var high = 0.11f - (0.17f * raised) + (0.24f * aside);
        var far = 0.30f - (hips.Z + 0.045f);
        var hand = person.Joints[Bones.LeftHand];
        if (person.View.Left == LeftHand.LargeShield)
        {
            high = Math.Min(high, BelowTheEyes(hand.Place.Y + Vector3.Transform(Palm, hand.Turn).Y, WayOf(person)));
            far = Math.Min(far, BeforeTheEnemy(hand.Place.Z + Vector3.Transform(Palm, hand.Turn).Z, WayOf(person)));
        }
        return new Vector3(-hips.X, high, far);
    }

    /// <summary>
    /// How much lower and more to the side the left arm holds a shield before the eyes, in metres of the model. Else a
    /// shield that only waits hides the arm and the weapon of the enemy, and the player does not know when to block.
    /// </summary>
    /// <param name="raised">From 0 to 1: how far the shield is up against a blow.</param>
    /// <param name="aside">From 0 to 1: how far it is out of the way of the own blow.</param>
    public static Vector3 ShieldBeforeEyes(float raised, float aside) => new Vector3(0.10f, -0.32f, 0) * (1 - Math.Max(raised, aside));

    /// <summary>The same for a person. It is zero for everybody with no large shield.</summary>
    public static Vector3 ShieldBeforeEyes(Person person) =>
        person.View.Left == LeftHand.LargeShield && ShieldOf(person) is var (raised, aside) ? ShieldBeforeEyes(raised, aside) * person.Fights : Vector3.Zero;

    private static (float Raised, float Aside) ShieldOf(Person person) => (
        Math.Clamp((person.Grip - 45) / 30, 0, 1),
        Math.Clamp((person.Joints[Bones.LeftHand].Place.X - person.Pose.Places[0].X - 0.16f) / 0.12f, 0, 1));

    /// <summary>
    /// How far a large shield can go up at most, so that its top stays below the middle of the view. In a wound or a dodge
    /// the hand comes up, and the player would see only the own shield.
    /// </summary>
    /// <param name="hand">The height of the hand in the movement, in metres of the model.</param>
    /// <param name="way">How the shield is turned.</param>
    public static float BelowTheEyes(float hand, Spin way) => Crowd.EyeHeight - UnderTheMiddle - hand
        - (Math.Abs(Vector3.Transform(Vector3.UnitZ, way).Y) * LargeShield.Z) - (Math.Abs(Vector3.Transform(Vector3.UnitY, way).Y) * LargeShield.Y);

    /// <summary>
    /// How far a large shield can go to the front at most, so that it stays before the shield of an enemy. The rules keep
    /// two enemies with shields 1.4 m apart.
    /// </summary>
    /// <param name="hand">How far the hand is before the body in the movement, in metres of the model.</param>
    /// <param name="way">How the shield is turned.</param>
    public static float BeforeTheEnemy(float hand, Spin way) => FarthestShield - hand - (Math.Abs(Vector3.Transform(Vector3.UnitX, way).Z) * ShieldFront)
        - (Math.Abs(Vector3.Transform(Vector3.UnitZ, way).Z) * LargeShield.Z) - (Math.Abs(Vector3.Transform(Vector3.UnitY, way).Z) * LargeShield.Y);

    private static Spin WayOf(Person person) =>
        person.Joints[Bones.LeftHand].Turn * Sits * Spin.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(-person.Grip));

    /// <summary>
    /// Rolls a large shield around its grip until no corner of it is in the ground, or until its long side is flat. The
    /// hand keeps it, and it stays in its own plane, so it does not come nearer to the body.
    /// </summary>
    /// <param name="high">The height of the grip over the ground.</param>
    /// <param name="way">How the shield is turned.</param>
    /// <param name="size">The size of the person.</param>
    public static Spin OverTheGround(float high, Spin way, float size)
    {
        var (front, side, top) = (Vector3.Transform(Vector3.UnitX, way).Y, Vector3.Transform(Vector3.UnitY, way).Y, Vector3.Transform(Vector3.UnitZ, way).Y);
        var space = ((high - OverGround) / size) + (LargeShield.X * front);
        var steep = MathF.Sqrt((side * side) + (top * top));
        var lean = MathF.Atan2(Math.Abs(top), Math.Abs(side));
        var goal = lean;
        while (goal > 0 && steep * ((MathF.Cos(goal) * LargeShield.Y) + (MathF.Sin(goal) * LargeShield.Z)) > space)
        {
            goal -= RollStep;
        }
        var roll = (lean - Math.Max(0, goal)) * (side * top < 0 ? -1 : 1);
        return roll == 0 ? way : way * Spin.CreateFromAxisAngle(Vector3.UnitX, roll);
    }

    /// <summary>`row` is the row of the person in the picture of the bones.</summary>
    public void AddArmor(Person person, Vector3 place, Spin turn, Vector3 size, int row, float wider)
    {
        var figure = (int)person.View.Look.Figure;
        wider *= ArmorGrows;
        if (person.Shown < 1)
        {
            _changing[figure, person.Level.Now]?.Add(place, turn, size, row, person.ArmorBits, wider, Things.MarkOf(person));
            return;
        }
        if (person.Level.Before < 0)
        {
            _armor[figure, person.Level.Now]?.Add(place, turn, size, row, person.ArmorBits, wider);
            return;
        }
        var part = person.Level.Part * 0.2f;
        _changing[figure, person.Level.Now]?.Add(place, turn, size, row, person.ArmorBits, wider, 0.02f + part);
        _changing[figure, person.Level.Before]?.Add(place, turn, size, row, person.ArmorBits, wider, 0.26f + part);
    }

    public void AddLeft(Person person, Vector3 place, Spin turn, float size)
    {
        if (_left[(int)person.View.Left] is not { } things)
        {
            return;
        }
        var hand = person.Joints[Bones.LeftHand];
        var way = WayOf(person);
        var at = hand.Place + Vector3.Transform(Palm, hand.Turn);
        if (person.View.Left != LeftHand.Bow)
        {
            var held = Vector3.Transform(at * person.Scale, turn);
            things.Add(person, place + held, person.View.Left == LeftHand.LargeShield && size > 0 ? OverTheGround(held.Y, turn * way, size) : turn * way, new Vector3(size));
            return;
        }

        // The string goes to the fingers, and the bow bends with it.
        var middle = person.HasString ? Vector3.Transform(person.Joints[Bones.Tool].Place - at, Spin.Conjugate(way)) : new Vector3(0, 0, -Brace);
        var pull = Math.Clamp((middle.Length() - Brace) / FullPull, 0, 1);
        var bend = new Vector3(1, 1 - (Lower * pull), 1 + (Deeper * pull));
        things.Add(person, place + Vector3.Transform(at * person.Scale, turn), turn * way, bend * size);
        foreach (var sign in (ReadOnlySpan<float>)[1, -1])
        {
            // Each half goes up, because a turn from straight up to straight down has no clear axis.
            var tip = new Vector3(0, BowTip * sign, 0.004f - Brace) * bend;
            var (low, high) = sign > 0 ? (middle, tip) : (tip, middle);
            var line = high - low;
            var along = Vector3.Normalize(line);
            var lean = Spin.Normalize(new Spin(Vector3.Cross(Vector3.UnitY, along), 1 + along.Y));
            var from = at + Vector3.Transform(low, way);
            _string.Add(person, place + Vector3.Transform(from * person.Scale, turn), turn * way * lean, new Vector3(size, line.Length() * size, size));
        }
    }
}
