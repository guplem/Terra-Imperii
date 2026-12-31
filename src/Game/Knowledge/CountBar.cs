using Godot;
using Terra.Game.Interface;
using Terra.Play.Knowledge;
using Terra.Sim.Knowledge;

namespace Terra.Game.Knowledge;

/// <summary>
/// The bar of a piece of knowledge. It is the bar of a <see cref="Meter"/> with a part for each source: what people did, what the
/// school practiced, and what an old game had. The parts have stripes too, so the color is never the only sign.
/// </summary>
internal sealed partial class CountBar : Control
{
    private const float StripeGap = 5;
    private Headway _way;

    public CountBar()
        : this(MeterBar.High)
    {
    }

    public CountBar(float high)
    {
        CustomMinimumSize = new(60, high);
        (SizeFlagsHorizontal, SizeFlagsVertical) = (SizeFlags.ExpandFill, SizeFlags.ShrinkCenter);
        Style.Quiet(this);
    }

    public void Set(Headway way)
    {
        if (way != _way)
        {
            _way = way;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        MeterBar.Fill(this, new(Vector2.Zero, Size), Style.HollowDark);
        var from = 0f;
        foreach (var (source, number) in ((CountSource, int)[])[(CountSource.Work, _way.Work), (CountSource.School, _way.School), (CountSource.Before, _way.Before)])
        {
            if (number > 0 && from < Size.X)
            {
                // Even one tree of many shows.
                var wide = Mathf.Min(Size.X - from, Mathf.Max(3, Size.X * Mathf.Min(1, number / (float)Mathf.Max(1, _way.Number))));
                Part(this, new(from, 0, wide, Size.Y), source);
                from += wide;
            }
        }
    }

    /// <summary>One part, also for the small sample beside its words.</summary>
    public static void Part(CanvasItem on, Rect2 place, CountSource source)
    {
        MeterBar.Fill(on, place, source switch { CountSource.School => Style.School, CountSource.Before => Style.Bronze, _ => Style.Terracotta });
        if (source != CountSource.School)
        {
            return;
        }
        for (var x = place.Position.X + StripeGap; x < place.End.X - 1; x += StripeGap)
        {
            on.DrawLine(new(x, place.End.Y - 1), new(Mathf.Min(place.End.X - 1, x + 2), place.Position.Y + 1), Style.Marble, 1, true);
        }
    }
}

/// <summary>A small piece of the bar beside its words, such as "32 from the school".</summary>
internal sealed partial class CountSample : Control
{
    private readonly CountSource _source;

    public CountSample()
        : this(default)
    {
    }

    public CountSample(CountSource source)
    {
        _source = source;
        CustomMinimumSize = new(16, MeterBar.High);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Style.Quiet(this);
    }

    public override void _Draw() => CountBar.Part(this, new(Vector2.Zero, Size), _source);
}
