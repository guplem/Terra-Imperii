using System.Numerics;
using Terra.Play.Work;
using Spin = System.Numerics.Quaternion;

namespace Terra.Game.People;

/// <summary>The own arms of the player, when the camera is at the eyes of a person.</summary>
public sealed partial class Crowd
{
    internal const float EyeHeight = 1.58f; // of the model
    private const float AimSpeed = 4; // from the look of the player to the work, in parts of a second

    // The arms before the eyes are this much higher and farther than in life, in metres.
    private static readonly Vector3 Arms = new(0, 0.26f, 0.26f);
    private static readonly Vector3 LoadedArms = new(0, 0.23f, 0.42f);

    // The eyes are near the water, and the hands come up to it in front of them.
    private static readonly Vector3 SwimmingArms = new(0, 0.86f, 0.10f);
    private const float FloatSpeed = 1.5f;

    // Where the base of a load on the shoulder is in life. There it touches the head, and it would hide the world.
    private static readonly Vector3 OnShoulder = new(-0.200f, 1.385f, -0.030f);
    private const float Sway = 0.3f;
    private Joint _rest;
    private float _aim;
    private float _afloat;
    private float _kneels;
    private float _shoulder;
    private (Vector3 Place, Spin Turn) _own;

    // The arms get their own row after the people, because the shadow of the same person keeps the true arms.
    private void ShowOwnArms(int floats)
    {
        var number = _people.FindIndex(person => person.View.Id == AtEyes);
        if (number < 0 || _people[number].Level.Now < 0)
        {
            // A camera that comes to the eyes finds the load in its place.
            _shoulder = 1;
            return;
        }
        var person = _people[number];
        _own = BeforeEyes(person);
        var row = _rows.AsSpan(_people.Count * floats, floats);
        _rows.AsSpan(number * floats, floats).CopyTo(row);
        var camera = GetViewport().GetCamera3D().GlobalTransform;
        var shift = Gear.ShieldBeforeEyes(person);
        for (var bone = Bones.LeftArm + 1; bone < Bones.RightArm - 1; bone++)
        {
            // The rows of a matrix end with its place.
            row[(bone * 12) + 3] += shift.X;
            row[(bone * 12) + 7] += shift.Y;
            row[(bone * 12) + 11] += shift.Z;
        }
        foreach (var isLeft in (bool[])[true, false])
        {
            var beside = OwnArm.Shoulder(isLeft);
            var shoulder = camera * new Godot.Vector3(beside.X, beside.Y, beside.Z);
            var own = Vector3.Transform(new Vector3(shoulder.X, shoulder.Y, shoulder.Z) - _own.Place, Spin.Conjugate(_own.Turn)) / person.Scale;
            _models.Rig.Reach(isLeft ? Bones.LeftArm : Bones.RightArm, own, person.Joints, row, isLeft ? shift : Vector3.Zero);
        }
    }

    // The arms hang from the camera, a little higher and farther than in life. Else the player would never see them.
    private (Vector3 Place, Spin Turn) BeforeEyes(Person person)
    {
        var camera = GetViewport().GetCamera3D().GlobalTransform;
        var way = -camera.Basis.Z;
        var look = Spin.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(way.X, way.Z))
            * Spin.CreateFromAxisAngle(Vector3.UnitX, -MathF.Asin(Math.Clamp(way.Y, -1, 1)));

        // The hands stay at the work before the body, also when the player looks to the side.
        // A swimmer keeps them at the water in the same way.
        var isAfloat = person.View.Move is Move.Swim or Move.Tread;
        _afloat = Math.Clamp(_afloat + ((isAfloat ? 1 : -1) * (float)_step * FloatSpeed), 0, 1);
        var isWorking = person.View.IsAtWork || isAfloat;
        _aim = Math.Clamp(_aim + ((isWorking ? 1 : -1) * (float)_step * AimSpeed), 0, 1);
        var aim = _aim * _aim * (3 - (2 * _aim));
        var turn = Spin.Slerp(look, Spin.CreateFromAxisAngle(Vector3.UnitY, person.Turn), aim);
        var hang = person.View.Load == Load.None ? new Hold(Arms, Spin.Identity) : HoldOf(person.View.Load, false);
        _shoulder = Math.Clamp(_shoulder + ((person.IsOnShoulder ? 1 : -1) * (float)_step * AimSpeed), 0, 1);
        if (_shoulder > 0 && person.OnShoulder)
        {
            var aside = HoldOf(person.View.Load, true);
            hang = hang.To(aside, _shoulder);
        }
        if (person.View.Load != Load.None)
        {
            // A farmer works with a basket or with grain in the arms. Then the hands are in front of the body.
            hang = hang.To(new(LoadedArms, Spin.Identity), aim);
        }
        hang = hang.To(new(SwimmingArms, Spin.Identity), _afloat);
        hang = hang.To(new(Gear.ArmsBeforeEyes(person), Spin.Identity), person.Fights);
        var eye = new Vector3(camera.Origin.X, camera.Origin.Y, camera.Origin.Z);
        var (steady, all) = (person.OnShoulder ? Steady(person.Joints[Bones.Load], _shoulder) : new(Vector3.Zero, Spin.Identity), turn * hang.Turn);
        var place = Vector3.Transform(hang.Place - new Vector3(0, EyeHeight, 0), turn) + Vector3.Transform(steady.Place, all);
        var before = (Place: eye + (place * person.Scale), Turn: all * steady.Turn);

        // On one knee beside a pet, the hand must lie on the animal, so the body is where it is in life.
        _kneels = Math.Clamp(_kneels + ((person.View.Move is Move.Stroke or Move.StrokeLow ? 1 : -1) * (float)_step * AimSpeed), 0, 1);
        return (Vector3.Lerp(before.Place, person.Place, _kneels), Spin.Slerp(before.Turn, Spin.CreateFromAxisAngle(Vector3.UnitY, person.Turn), _kneels));
    }

    // Near the eyes, a long log would swing through the picture with each step. A part of the swing stays, for the life.
    private Hold Steady(Joint load, float share)
    {
        if (_rest == default)
        {
            var (pose, joints) = (new Pose(), new Joint[Bones.Count]);
            pose.Read(_models.Clip("HoldShoulderMan"), 0);
            _models.Rig.Solve(pose, joints, new float[Rig.FloatsForBones]);
            _rest = joints[Bones.Load];
        }
        share *= 1 - Sway;
        var turn = Spin.Slerp(load.Turn, _rest.Turn, share) * Spin.Conjugate(load.Turn);
        return new(Vector3.Lerp(load.Place, _rest.Place, share) - Vector3.Transform(load.Place, turn), turn);
    }

    // Each load is at the right side, turned so that the player sees at once what it is: the cut end of a log, the knot
    // of a sack. The middle of the picture stays free. The numbers come from pictures.
    private static Hold HoldOf(Load load, bool isOnShoulder)
    {
        var (right, up, front, inward, rise) = (load, isOnShoulder) switch
        {
            (_, false) => (0.24f, 0.18f, 0.46f, 0.45f, 0f),
            (Load.Log, _) => (0.65f, -0.08f, 0f, 0.70f, 0.10f),
            (Load.Sack, _) => (0.50f, -0.20f, 0.35f, 0.70f, 0.20f),
            _ => (0.42f, -0.60f, 0.55f, 0f, 0.20f),
        };
        var turn = Spin.CreateFromAxisAngle(Vector3.UnitY, inward) * Spin.CreateFromAxisAngle(Vector3.UnitX, -rise);
        var place = new Vector3(-right, up, front);

        // The place of a load on the shoulder is from the eyes, and the body turns around the load.
        return new(isOnShoulder ? place + new Vector3(0, EyeHeight, 0) - Vector3.Transform(OnShoulder, turn) : place, turn);
    }

    /// <summary>How the body hangs from the eyes: its place before the turn of the look, and its own turn.</summary>
    private readonly record struct Hold(Vector3 Place, Spin Turn)
    {
        public Hold To(Hold other, float share) => new(Vector3.Lerp(Place, other.Place, share), Spin.Slerp(Turn, other.Turn, share));
    }
}
