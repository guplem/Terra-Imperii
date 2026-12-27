using Terra.Play.Hearing;
using Xunit;

namespace Terra.Play.Tests.Hearing;

public sealed class MusicRestsTests
{
    [Fact]
    public void Each_second_piece_has_two_to_three_minutes_of_silence_after_it()
    {
        var rests = new MusicRests(new Random(3).NextDouble);
        for (var pair = 0; pair < 100; pair++)
        {
            Assert.InRange(rests.AfterPiece(), 10, 20);
            Assert.InRange(rests.AfterPiece(), 120, 180);
        }
    }
}
