using System.Numerics;
using Terra.Play.Details;
using Terra.Play.Direct;

namespace Terra.Game.People;

/// <summary>What the crowd remembers of one person between two pictures.</summary>
internal sealed partial class Person
{
    /// <summary>The height of the figures in the file.</summary>
    public const float ModelHeight = 1.70f;

    private const float BlendSeconds = 0.24f;
    private const float StrikeBlendSeconds = 0.07f; // in combat: a slow blend would hide a short blow, and the feet of a dodge would slide
    private const float Again = 0.35f; // a blow that meets a body goes back a little in each picture, and a new one jumps to its start
    private const float Far = 0.966f; // the cosine of half the angle: 30 degrees
    private const float SlowBlendSeconds = 0.7f; // to stand up from a bench or a bed, or to begin to swim
    private const float TurnSpeed = 11;
    private const float Teleport = 4;
    private const float StillSpeed = 0.06f;
    private const float PaceSpeed = 3; // from the calm walk to the brisk one, in parts of a second

    private readonly PeopleModels _models;
    private readonly Pose _before = new();
    private readonly float _rate;
    private readonly Pose _fast = new();
    private ClipSet _ways;
    private Manner _manner;
    private PersonView _from;
    private PersonView _to;
    private Clip _clip;
    private float _gripBefore;
    private float _fightBefore;
    private bool _startsAgain;
    private float _moment;
    private float _blend = 1;
    private float _blendSeconds = BlendSeconds;
    private float _still;
    private float _pace;
    private float _hurry;
    private bool _hasShield;
    private float _shownTurn;

    public Person(PersonView view, PeopleModels models)
    {
        (_models, _from, _to, _shownTurn) = (models, view, view, view.Turn);
        Place = Plain(view.Place);
        var random = (uint)view.Id * 2654435761u;
        Chance = ChanceOf(view.Id);
        Attention = new(Chance);
        _rate = 0.93f + (0.14f * ((random >> 5) & 255) / 255);
        _manner = Manners.Of(view.Look.Figure, view.Id);
        _ways = models.Clips(_manner);
        _clip = NextClip();
        _hasShield = HasShield;
        _moment = FirstMoment(_clip);
        (Bits, ArmorBits) = (models.Bits(view.Look), models.ArmorBits(view.Look));
    }

    public PersonView View => _to;

    public Pose Pose { get; } = new();

    public Joint[] Joints { get; } = new Joint[Bones.Count];

    /// <summary>The same number between 0 and 1 for the same person.</summary>
    public float Chance { get; }

    public int Bits { get; private set; }

    /// <summary>The pieces of armor, or 0.</summary>
    public int ArmorBits { get; private set; }

    /// <summary>The degrees that a shield turns in the hand. A walker lets it hang.</summary>
    public float Grip { get; private set; }

    /// <summary>From 0 to 1: how much of the pose is one of combat. It changes slowly, so that nothing jumps.</summary>
    public float Fights { get; private set; }

    public bool HasArrow => _moment >= _clip.Arrow;

    public bool HasString => _moment >= _clip.String;

    public float Scale => _to.Look.Height / ModelHeight;

    public Vector3 Place { get; private set; }

    public float Turn => _shownTurn;

    /// <summary>The level of detail, or -1 when nobody sees this person.</summary>
    public LevelChange Level { get; } = new();

    /// <summary>The height in the picture, or 0 when nobody sees this person.</summary>
    public float Pixels { get; set; }

    /// <summary>How much of the body shows, from 0 to 1. It is less near a camera behind a body, and for a stranger on the border of
    /// what our people see.</summary>
    public float Shown => Fade.Shown * _to.Shown;

    public BodyFade Fade { get; } = new();

    /// <summary>The person lies in bed, or lies dead at the end of a fall.</summary>
    public bool HasClosedEyes => HasEyesClosed(_clip, _moment) && _blend > 0.6f;

    /// <summary>The number of the last tick with this person.</summary>
    public long Seen { get; set; }

    /// <summary>1 when a long load lies across the arms, 0 when it is on the shoulder.</summary>
    public float Across { get; private set; }

    /// <summary>A foot met the ground since the last picture.</summary>
    public bool Steps { get; private set; }

    /// <summary>The load is on the shoulder now, and not on the way to it.</summary>
    public bool IsOnShoulder => OnShoulder && _clip.Kind is ("CarryShoulder" or "HoldShoulder");

    /// <summary>People carry this load on the shoulder.</summary>
    public bool OnShoulder => _to.Load is Load.Log or Load.Sack or Load.Amphora or Load.LongOnShoulder or Load.Deer or Load.WildPig;

    /// <summary>The next tick of the rules.</summary>
    public void Next(PersonView view)
    {
        if (view.Look != _to.Look)
        {
            (Bits, ArmorBits) = (_models.Bits(view.Look), _models.ArmorBits(view.Look));
            _manner = Manners.Of(view.Look.Figure, view.Id);
            _ways = _models.Clips(_manner);
        }
        _startsAgain |= view.Move == _to.Move && view.Progress < _to.Progress - Again && _clip.Fights && !_clip.Loops;
        _from = _to;
        _to = view;
        if ((view.Place - _from.Place).LengthSquared() > Teleport * Teleport)
        {
            _from = view;
            _shownTurn = view.Turn;
            Place = Plain(view.Place);
        }
        if (_from.Move != view.Move || view.Progress < _from.Progress || _from.Progress is null)
        {
            _from = _from with { Progress = view.Progress };
        }
    }

    /// <summary>Moves the person on. `share` is the part of the tick that passed, and `step` the seconds of play.</summary>
    public void Advance(float share, float step, float tickSeconds, double now)
    {
        var (from, to) = (Plain(_from.Place), Plain(_to.Place));
        var before = Place;
        Place = Vector3.Lerp(from, to, share);
        var (east, south) = (to.X - from.X, to.Z - from.Z);
        var way = MathF.Sqrt((east * east) + (south * south));
        _still = way > StillSpeed * tickSeconds ? 0 : _still + step;
        var wanted = _from.Turn + (Wrap(_to.Turn - _from.Turn) * share);
        _shownTurn += Wrap(wanted - _shownTurn) * (1 - MathF.Exp(-TurnSpeed * step));

        var next = NextClip(now);
        if (next != _clip || _startsAgain)
        {
            Change(next);
        }
        else if (HasShield != _hasShield)
        {
            Remember();
        }
        _hasShield = HasShield;
        Hurry(way / tickSeconds, step);
        _blend = Math.Min(1, _blend + (step / _blendSeconds));
        Steps = false;
        if (_to.Progress is { } progress)
        {
            var spot = float.Lerp(_from.Progress ?? progress, progress, share);
            var last = _moment;
            _moment = _clip.Loops ? spot - MathF.Floor(spot) : Math.Clamp(spot, 0, 1);
            Steps = last < _clip.Lands && _moment >= _clip.Lands;
        }
        else if (_clip.Stride > 0)
        {
            // The feet follow the way that the body really made, so they never slide, and they stop when a tick is late.
            var made = new Vector2(Place.X - before.X, Place.Z - before.Z).Length();
            var last = _moment;
            var stride = _ways.BriskFor(_clip) is { } brisk ? float.Lerp(_clip.Stride, brisk.Stride, _hurry) : _clip.Stride;
            _moment += made / (stride * Scale);

            // The left heel lands at the start of each walk, and the right one in the middle.
            Steps = MathF.Floor(_moment * 2) > MathF.Floor(last * 2);
            _moment = _clip.Loops ? _moment - MathF.Floor(_moment) : Math.Min(_moment, 1);
        }
        else
        {
            _moment += step * (_clip.Loops ? _rate : 1) / _clip.Seconds;
            _moment = _clip.Loops ? _moment - MathF.Floor(_moment) : Math.Min(_moment, 1);
        }
    }

    // A picture can come between two ticks, so the speed that counts is a soft one.
    private void Hurry(float speed, float step)
    {
        if (_ways.BriskFor(_clip) is not { } brisk)
        {
            (_pace, _hurry) = (0, 0);
            return;
        }
        _pace = _pace == 0 ? speed : float.Lerp(speed, _pace, MathF.Exp(-PaceSpeed * step));
        var wanted = Manners.Hurry(_pace / Scale, _clip.Stride, brisk.Stride, _manner.Steps);
        _hurry = float.Lerp(wanted, _hurry, MathF.Exp(-PaceSpeed * step));
    }

    /// <summary>Finds the turns of the bones at this moment.</summary>
    public void Shape()
    {
        var (closed, fist) = (Closed(_clip, _to), _ways["IdleTool"]);
        Pose.Read(_clip, _moment, closed, fist);
        if (_hurry > 0.01f && _ways.BriskFor(_clip) is { } brisk)
        {
            _fast.Read(brisk, _moment, closed, fist);
            Pose.Blend(_fast, _hurry);
        }
        Grip = float.Lerp(_clip.Grip.From, _clip.Grip.To, _moment);
        Fights = _clip.Fights ? 1 : 0;
        if (_hasShield)
        {
            Pose.TakeLeftArm(_models.Clip("ShieldArm"));
        }
        if (_blend < 1)
        {
            var share = _blend * _blend * (3 - (2 * _blend));
            Pose.Blend(_before, 1 - share);
            Grip = float.Lerp(_gripBefore, Grip, share);
            Fights = float.Lerp(_fightBefore, Fights, share);
        }
        var across = OnShoulder && !IsOnShoulder ? 1f : 0f;
        Across += (across - Across) * Math.Min(1, _blend * 0.5f);
        TurnHead();
    }

    private bool HasShield => _to.Left == LeftHand.LargeShield && _to.Load == Load.None && !_clip.Fights;

    // The next poses begin softly at the pose of now.
    private void Remember()
    {
        for (var i = 0; i < Bones.Count; i++)
        {
            _before.Turns[i] = Pose.Turns[i];
        }
        (_before.Turns[Bones.Neck], _before.Turns[Bones.Head]) = _straight;
        Pose.Places.CopyTo(_before.Places, 0);
        (_gripBefore, _fightBefore) = (Grip, Fights);
        _blendSeconds = BlendSeconds;
        _blend = Level.Now < 0 ? 1 : 0;
    }

    private void Change(Clip next)
    {
        Remember();
        _startsAgain = false;
        _blendSeconds = BlendTo(next);

        // From one walk to another, the legs go on at the same moment.
        _moment = _clip.Stride > 0 && next.Stride > 0 && next.Loops && _clip.Loops ? _moment : _to.Progress is null ? FirstMoment(next) : 0;
        _clip = next;
    }

    // Two persons who begin at once do not move like copies. A step of combat begins with its first foot.
    private float FirstMoment(Clip clip) => !clip.Loops ? 0 : clip.Stride == 0 ? Chance : clip.Fights ? 0 : Manners.FirstStep(Chance);

    private float BlendTo(Clip next)
    {
        if (IsInWater(_clip) || IsInWater(next) || IsLow(_clip) != IsLow(next) || (IsLow(next) && next.Kind != "Eat" && _clip.Kind != "Eat"))
        {
            return SlowBlendSeconds;
        }

        // A blow must be fast from each pose. But nobody goes back to the stance in a moment, for example from a full bow.
        var isCalm = next.Loops || next.Name.StartsWith("LowerShield", StringComparison.Ordinal);
        return _clip.Fights && next.Fights && !(isCalm && IsFar(next)) ? StrikeBlendSeconds : BlendSeconds;
    }

    /// <summary>A bone must turn far from the pose of now to the start of a clip.</summary>
    private bool IsFar(Clip next)
    {
        for (var i = 0; i < Bones.Skinned; i++)
        {
            if (MathF.Abs(Quaternion.Dot(Quaternion.Normalize(Pose.Turns[i]), next.Turns[i])) < Far)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// A hand closes around each thing that it holds. Only the animations of combat do it themselves, and arms that carry a
    /// load stay as they are.
    /// </summary>
    public static Grips Closed(Clip clip, PersonView view) => clip.Fights || view.Load != Load.None || IsInWater(clip)
        ? Grips.None
        : (view.Tool != Tool.None ? Grips.Right : Grips.None) | (view.Left != LeftHand.None ? Grips.Left : Grips.None);

    public static float ChanceOf(int id) => (((uint)id * 2654435761u) >> 8) / (float)(1 << 24);

    public static bool HasEyesClosed(Clip clip, float moment) => clip.Kind == "Sleep" || (clip.Kind == "Die" && moment > 0.9f);

    private static bool IsInWater(Clip clip) => clip.Kind is "Swim" or "Tread";

    private static bool IsLow(Clip clip) => clip.Kind is "Sit" or "Eat" or "Sleep";

    private Clip NextClip(double now = 0) =>
        _to.Move is Move.Walk or Move.Run or Move.Idle or Move.IdleFold ? _ways[ClipName(now)] : _ways.Of(_to.Move, _to.Tool, _to.Left);

    private string ClipName(double now)
    {
        var walks = _to.Move is Move.Walk or Move.Run && _still < 0.15f;
        if (_to.Load != Load.None)
        {
            return (walks ? "Carry" : "Hold") + (OnShoulder ? "Shoulder" : "Arms");
        }
        var longTool = _to.Tool is Tool.Axe or Tool.Pick or Tool.Hoe or Tool.WoodHoe or Tool.Spade or Tool.Spear or Tool.WoodSpear or Tool.StoneSpear or Tool.IronAxe or Tool.IronPick or Tool.IronHoe or Tool.IronSpade;
        if (walks)
        {
            return _to.Move == Move.Run ? "Run" : longTool ? "WalkTool" : "Walk";
        }
        if (longTool)
        {
            return "IdleTool";
        }

        if (_to.Left != LeftHand.None)
        {
            return "Idle";
        }

        // A person who waits stands in a second way now and then.
        var turn = (int)((now + (Chance * 97)) / 13);
        var folds = _to.Move == Move.IdleFold || (_to.Move == Move.Idle && _to.Tool == Tool.None && ((turn * 31) + (int)(Chance * 1000)) % 3 == 0);
        return folds ? "IdleFold" : "Idle";
    }

    private static float Wrap(float angle) => MathF.IEEERemainder(angle, MathF.Tau);

    private static Vector3 Plain(Godot.Vector3 v) => new(v.X, v.Y, v.Z);
}
