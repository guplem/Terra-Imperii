using Godot;
using Terra.Game.Audio;
using Terra.Game.Land;
using Terra.Game.People;
using Terra.Play.Hearing;
using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Civilizations;
using Terra.Sim.Core;

namespace Terra.Game.Play;

/// <summary>
/// The sounds of the people: each hit, cut and step at the moment when the picture shows it. At a higher speed it plays
/// fewer of them, and never faster ones.
/// </summary>
internal sealed class PeopleSounds(GameClock clock, LandView land)
{
    // The load is on the ground at this part of the movement, or in the hands.
    private const float Down = 0.48f;
    private const float Up = 0.42f;

    // A person who was already at the end when the picture began makes no late sound.
    private const float TooLate = 0.9f;
    private const float SoftLift = -6;
    private const float SoftWater = -8;

    private readonly Dictionary<int, Heard> _people = [];

    // The work of a batch belongs to the building, so another person can go on with it.
    private readonly Dictionary<int, Batch> _batches = [];

    /// <summary>A person worked from one picture to the next one.</summary>
    public void Work(Entity person, Move motion, double before, double now, Vector3 place)
    {
        var world = clock.Shown;
        if (clock.IsPaused || !world.TryGet<Doing>(person, out var doing))
        {
            return;
        }
        var heard = Of(person.Id);
        if (WorkSounds.Touch(doing.Act.Deed, doing.Act.Good, Culture.OfThing(world, person)) is { } touch)
        {
            Touch(touch, doing, heard, place);
            return;
        }
        var length = Swing.Cycle(motion);
        foreach (var cue in length > 0 ? motion == Move.Shovel ? WorkSounds.InEarth : motion == Move.Gather && doing.Act.Deed != Deed.Gather ? [] : WorkSounds.Strokes(DigWork.Seen(world, doing.Act), Motions.HasStone(world, person)) : [])
        {
            if (cue.Beat.Falls(before / length, now / length, length, clock.Speed) && heard.Strokes.Next(clock.Speed))
            {
                Sounds.PlayAt(cue.Sound, place);
            }
        }
        if (WorkSounds.Batch(doing.Act.Deed) is { Count: > 0 } cues)
        {
            Follow(new(doing.Act.Target), cues, place);
        }
    }

    /// <summary>A foot of a person meets the ground.</summary>
    public void Step(int person, Vector3 place)
    {
        // Most people are too far, so the ground of their steps does not matter.
        if (clock.IsPaused || !Sounds.IsHeard(Sound.Footstep, place) || !Of(person).Steps.Next(clock.Speed))
        {
            return;
        }
        var at = new Position((int)(place.X * 1000), (int)(place.Z * 1000));
        var ground = Footings.Of(clock.Shown, at, land.Winter(), land.WadeAt(place.X, place.Z));
        Sounds.PlayAt(WorkSounds.Of(ground), place, ground == Footing.Water ? SoftWater : 0);
    }

    // One sound for each load, at the moment when it meets the ground or leaves it.
    private void Touch(Sound sound, Doing doing, Heard heard, Vector3 place)
    {
        var isDown = doing.Act.Deed is Deed.Put or Deed.Kindle;
        var share = (clock.Shown.Now - 1 + clock.Blend - doing.Since) / Math.Max(1, doing.Until - doing.Since);
        if (heard.Touched == doing.Since || share < (isDown ? Down : Up))
        {
            return;
        }
        heard.Touched = doing.Since;

        // A carrier lifts and puts down in turns. With one rhythm for both, only the lifts would sound at double speed.
        if (share < TooLate && (isDown ? heard.Drops : heard.Lifts).Next(clock.Speed))
        {
            Sounds.PlayAt(sound, place, doing.Act.Deed switch { Deed.Drink or Deed.Fill => SoftWater, Deed.Put => 0, _ => SoftLift });
        }
    }

    private void Follow(Entity building, IReadOnlyList<Cue> cues, Vector3 place)
    {
        var world = clock.Shown;
        if (AskRules.Now(world, building) is not { } recipe)
        {
            return;
        }
        var share = world.TryGet<WorkDone>(building, out var work) ? (double)work.Amount / recipe.Work : 0;
        if (!_batches.TryGetValue(building.Id, out var batch))
        {
            // The game can start in the middle of a batch.
            _batches[building.Id] = batch = new() { Share = share };
        }
        if (share < batch.Share)
        {
            (batch.Share, batch.Number) = (0, batch.Number + 1);
        }
        foreach (var cue in cues)
        {
            if (cue.Beat.Falls(batch.Share, share) && batch.Number % clock.Speed == 0)
            {
                Sounds.PlayAt(cue.Sound, place);
            }
        }
        batch.Share = share;
    }

    private Heard Of(int person) => _people.TryGetValue(person, out var heard) ? heard : _people[person] = new();

    /// <summary>What the ear already got from a person.</summary>
    private sealed class Heard
    {
        public Rhythm Strokes { get; } = new();

        public Rhythm Steps { get; } = new();

        public Rhythm Lifts { get; } = new();

        public Rhythm Drops { get; } = new();

        /// <summary>The start of the last load that sounded.</summary>
        public long Touched { get; set; } = -1;
    }

    /// <summary>The work for one unit of a good, as the last picture had it.</summary>
    private sealed class Batch
    {
        public double Share { get; set; }

        public int Number { get; set; }
    }
}
