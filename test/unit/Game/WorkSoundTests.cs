using Terra.Game.Audio;
using Terra.Game.Play;
using Terra.Play.Hearing;
using Terra.Play.Time;
using Terra.Sim.Actions;
using Terra.Sim.Civilizations;
using Terra.Sim.Goods;
using Xunit;
using GoodLooks = Terra.Game.Goods.GoodLooks;

namespace Terra.Game.Tests;

public sealed class WorkSoundTests
{
    public static TheoryData<Deed> AllDeeds => [.. Enum.GetValues<Deed>()];

    // Each way in which the game plays a sound for a deed. The lists are those of the game. Only the steps come from the feet.
    private static IEnumerable<Sound> SoundsOf(Deed deed) =>
    [
        .. WorkSounds.Strokes(deed).Concat(WorkSounds.Batch(deed)).Select(cue => cue.Sound),
        .. GoodKinds.All.Select(good => WorkSounds.Touch(deed, good, Civilization.Rome)).OfType<Sound>(),
        .. TownEar.Of(deed) is { } place ? [WorkSounds.Places[place]] : Array.Empty<Sound>(),
        .. deed is Deed.Walk or Deed.Enter or Deed.Stride ? Enum.GetValues<Footing>().Select(WorkSounds.Of) : [],
    ];

    /// <summary>A new work without a sound fails here. Give it a sound, or write in the list that it is silent.</summary>
    [Theory]
    [MemberData(nameof(AllDeeds))]
    public void Each_deed_has_a_sound_or_is_silent_on_purpose(Deed deed) =>
        Assert.NotEqual(WorkSounds.Silent.Contains(deed), SoundsOf(deed).Any());

    [Theory]
    [MemberData(nameof(AllDeeds))]
    public void Each_sound_of_a_stroke_falls_in_each_motion(Deed deed)
    {
        foreach (var cue in WorkSounds.Strokes(deed))
        {
            // The crowd must show the same moment as the ear, so the motion runs on the clock of the sounds.
            var length = Swing.Cycle(Motions.Of(deed));
            Assert.True(length > 0);
            var falls = Enumerable.Range(0, 1000).Count(i => cue.Beat.Falls(0.4 + (i / 100.0), 0.41 + (i / 100.0), length));
            Assert.Equal(10 * cue.Beat.Times, falls);
        }
        Assert.All(WorkSounds.Batch(deed), cue => Assert.True(cue.Beat.Falls(0, 0.99)));
    }

    [Fact]
    public void A_stone_on_a_trunk_does_not_sound_like_an_axe()
    {
        Assert.NotEqual(WorkSounds.Strokes(Deed.Chop).Single().Sound, WorkSounds.Strokes(Deed.Chop, true).Single().Sound);
        Assert.Equal(WorkSounds.Strokes(Deed.Build), WorkSounds.Strokes(Deed.Build, true));
    }

    /// <summary>A practiced farmer is faster than the motion. Without a sound in each action, the field would fall silent.</summary>
    [Theory]
    [InlineData(Deed.Sow)]
    [InlineData(Deed.Harvest)]
    public void Each_plot_has_its_sound_at_each_pace_and_speed(Deed deed)
    {
        var motion = Motions.Of(deed);
        var length = Swing.Cycle(motion);
        foreach (var ticks in Enumerable.Range(8, 100))
        {
            var doing = new Doing(new(deed), 50, 50 + ticks);
            foreach (var (speed, offset) in GameClock.Speeds.SelectMany(speed => new[] { 0, 0.5f, 1 }.Select(offset => (speed, offset))))
            {
                // The picture comes 30 times in a second, and it can miss the last tick.
                var turns = Enumerable.Range(0, ticks * 3 / speed).Select(i => i * speed / 3.0).Where(done => done < ticks - 1)
                    .Select(done => (double)Swing.InAction(motion, doing, 50 + done, offset)!.Value / length).ToList();
                var falls = turns.Zip(turns.Skip(1)).Count(pair => WorkSounds.Strokes(deed).Single().Beat.Falls(pair.First, pair.Second, length, speed));
                Assert.True(falls >= 1, $"{deed} in {ticks} ticks at speed {speed} with offset {offset}");
            }
        }
    }

    [Fact]
    public void Each_good_each_ground_and_each_place_has_its_sound()
    {
        foreach (var people in Enum.GetValues<Civilization>())
        {
            Assert.All(GoodKinds.All, good => Assert.Equal((GoodLooks.Of(good, people).Down, GoodLooks.Of(good, people).Down), (WorkSounds.Touch(Deed.Take, good, people), WorkSounds.Touch(Deed.Put, good, people))));

            // Without looking, the player hears if it is wood, stone, a sack, bread, water or a tool.
            Good[] each = [Good.Wood, Good.Stone, Good.Grain, Good.Bread, Good.Water, Good.StoneAxe];
            Assert.Equal(each.Length, each.Select(good => GoodLooks.Of(good, people).Down.Name).Distinct().Count());
        }
        var grounds = Enum.GetValues<Footing>();
        Assert.Equal(grounds.Length, grounds.Select(WorkSounds.Of).Distinct().Count());

        // A baby calls now and then, so it is no lasting voice.
        Assert.Equal(Enum.GetValues<TownSound>().Where(place => place != TownSound.Baby), WorkSounds.Places.Keys.Order());
    }
}
