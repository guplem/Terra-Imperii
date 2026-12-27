using Terra.Sim.Buildings;

namespace Terra.Play.Build;

// How the crew follows the time of the rules.
public sealed partial class DeckCrew
{
    /// <summary>The seconds that are left when the work has no end.</summary>
    public const float Forever = 12_000;

    // No walk on a bridge takes so long, also behind slow people.
    private const float LongestWalk = 60;

    // The crew looks so many seconds ahead. A bridge of stone has ten times more jobs, and a long look would stop the picture.
    private float Farthest => _work.Style == DeckStyle.Arches ? 200 : 800;

    private float? _left;

    // After so many seconds of work, the crew looks ahead again.
    private float _known;

    /// <summary>The seconds of the work that is left for the people who are here.</summary>
    public float SecondsLeft()
    {
        // A guess can end a little too early.
        if (_left is { } known && (known > 0 || IsDone))
        {
            return known;
        }
        if (!HasWorkers)
        {
            return Forever;
        }
        var (seconds, ends) = LookAhead();
        _left = ends ? seconds : Forever;
        _known = Farthest / 2;
        return _left.Value;
    }

    // Does the work in a copy. When no job goes on for a long time, it never ends, and the seconds are the ones of the rest.
    private (float Seconds, bool Ends) LookAhead()
    {
        var copy = Copy();
        var (passed, last, done) = (0f, 0f, copy._state.At.Sum());
        var (first, all) = (done, Plan.Jobs.Sum(job => job.Seconds));
        while (!copy.IsDone && passed < Forever && passed - last < LongestWalk)
        {
            if (passed >= Farthest && Math.Abs(done - first) > 1)
            {
                // The rest of a long work goes on in the same way. The look into the whole of it would stop the picture.
                var rest = _isDown ? done : all - done;
                return (passed + (passed * rest / Math.Abs(done - first)), true);
            }
            copy.Step(Longest, Longest);
            passed += Longest;
            if (copy._state.At.Sum() is var now && now != done)
            {
                (last, done) = (passed, now);
            }
        }
        return copy.IsDone ? (passed, true) : (last, false);
    }

    /// <summary>Lets time go by.</summary>
    /// <param name="work">The seconds for the people who work. It follows the work in the rules.</param>
    /// <param name="real">The seconds for the people who only finish something and leave.</param>
    public void Pass(float work, float real = 0)
    {
        while (work > 0 || real > 0)
        {
            var (a, b) = (Math.Min(work, Longest), Math.Min(real, Longest));
            Step(a, b);
            (work, real) = (work - a, real - b);
            _left = _left is { } left && _known > 0 ? Math.Max(left - a, 0) : null;
            _known -= a;
        }
    }

    /// <summary>
    /// The people do a part of the work that is left. When a job cannot end, they do what they can, and the last part puts
    /// the other things at their places. So the bridge is ready when the rules say it.
    /// </summary>
    /// <param name="share">The part, from 0 to 1.</param>
    /// <param name="real">The seconds for the people who only finish something and leave.</param>
    public void Follow(float share, float real)
    {
        if (SecondsLeft() is var left && left < Forever)
        {
            Pass(share * left, real);
        }
        else
        {
            Pass(real, real);
            if (share >= 1)
            {
                Finish();
            }
        }
    }

    /// <summary>Does a part of the work that is left, when nobody is there. No thing is in a hand after it.</summary>
    /// <returns>False when the share is too small for a whole job.</returns>
    public bool Skip(float share)
    {
        var before = _state.IsDone.Count(done => done);
        for (var i = 1; i <= 4; i++)
        {
            Join(-i, new(0, -1));
        }

        // The people who leave get time too: the others can wait for the piece that one of them still has.
        var seconds = LookAhead().Seconds * share;
        Pass(seconds, seconds);
        if (share >= 1 && !IsDone)
        {
            Finish();
        }
        foreach (var person in _people.Keys.Where(person => person < 0).ToArray())
        {
            Drop(person);
        }
        return _state.IsDone.Count(done => done) > before;
    }

    // Each thing goes to its last place, and nobody has one in the hands any more.
    private void Finish()
    {
        foreach (var worker in _people.Values)
        {
            (worker.Job, worker.Returns) = (null, false);
        }
        _state.Finish();
        _left = 0;
    }

    private DeckCrew Copy()
    {
        var copy = new DeckCrew(_work, _isDown, Plan, _of);
        _state.CopyTo(copy._state);
        copy._hasPiles = _hasPiles;
        foreach (var (person, worker) in _people)
        {
            copy._people[person] = worker.Copy();
        }
        return copy;
    }
}
