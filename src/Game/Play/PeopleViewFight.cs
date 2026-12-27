using Godot;
using Terra.Game.People;
using Terra.Play.Fights;
using Terra.Sim.Citizens;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Game.Play;

/// <summary>The body of a person in a fight. All other people are in the main part of this class.</summary>
internal sealed partial class PeopleView
{
    // Everything of a fight comes from the rules, so the body keeps nothing of its work.
    private PersonView Fight(Entity person, Citizen citizen, ShownBody body, FightPose pose, Vector2 place, Vector2 way, float step, LedBody? led)
    {
        _strokes.Leave(person.Id);
        _visitors.Forget(person.Id);
        if (led is null)
        {
            _ways.Forget(person.Id);
            _deckWays.Forget(person.Id);
        }
        (body.Motion, body.Progress) = (Move.Ready, 0);
        var face = pose.Face is { } front ? new Vector2(front.X, front.Y) : way;
        if (led is { Direction: { } side })
        {
            face = new(Mathf.Sin(side), Mathf.Cos(side));
        }
        // The eyes of the player stay where they are. A body that goes back would bring the own shield before them.
        var lean = led is { IsAtEyes: true } ? Math.Max(0, pose.Lean) : pose.Lean;
        body.Shift = body.Shift.MoveToward(face.Normalized() * lean, ShiftSpeed * step);
        // The next work goes on from here, so nobody jumps after a fight.
        (body.At, body.Rise) = (place + body.Shift, 0);
        var high = Mathf.Max(land.FloorAt(place.X, place.Y), Under(place) ?? (led is null ? null : _deckWays.HighOf(person.Id, place)) ?? float.MinValue);
        body.High = body.High is { } last ? Mathf.MoveToward(last, high, 4 * step) : high;
        if (face.LengthSquared() > 0.0001f)
        {
            body.Direction = Mathf.LerpAngle(body.Direction, Mathf.Atan2(face.X, face.Y), 1 - Mathf.Exp(-TurnSpeed * step));
        }
        (body.Swims, body.Depth) = (false, land.WaterAround(place.X, place.Y) - land.FloorAt(place.X, place.Y));
        var look = LookOf(person, citizen, body);
        Soak(person, body, step);
        var (world, motion, hands) = (clock.Shown, Held.MotionOf(pose.Move), clock.Shown.Get<Hands>(person));
        return new(
            person.Id, new(place.X + body.Shift.X, body.High.Value, place.Y + body.Shift.Y), body.Direction, look, motion, pose.Progress,
            Motions.ToolOf(world, person, motion), motion == Move.Run ? Motions.LoadOf(hands.Load, Culture.OfThing(world, person)) : Load.None, Held.LeftOf(world, person, hands), pose.Slip, WetTo: body.Wet.To, Wetness: body.Wet.Share);
    }

    // People and fighters look the same, so both parts of this class ask here.
    private Look LookOf(Entity person, Citizen citizen, ShownBody body)
    {
        var world = clock.Shown;
        var wants = (Age: Terra.Sim.Citizens.Body.Age(citizen, world.Now), IsWarm: Looks.IsWarm(world, person.Id));
        if (body.Look is null || body.Seen != wants)
        {
            (body.Seen, body.Look) = (wants, Looks.Of(world, person.Id, citizen.Sex == Sex.Male, wants.Age, wants.IsWarm));
        }
        return body.Look;
    }
}
