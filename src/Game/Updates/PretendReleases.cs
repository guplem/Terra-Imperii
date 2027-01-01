using Terra.Updates;

namespace Terra.Game.Updates;

/// <summary>
/// `--update=9.9.9` shows this new version in a picture or to a robot, with a slow download and no network.
/// `--update-fails=yes` lets each download end badly.
/// </summary>
internal sealed class PretendReleases(string version, bool fails) : IReleases
{
    private const int Steps = 40;
    private const long Whole = 168_000_000;

    public Task<FoundRelease?> Find(CancellationToken cancel) => Task.FromResult<FoundRelease?>(new(version, false));

    public async Task Install(FoundRelease release, Action<long, long> tell, CancellationToken cancel)
    {
        for (var step = 1; step <= Steps; step++)
        {
            tell(Whole * step / Steps, Whole);
            await Task.Delay(500, cancel);
            if (fails && step == 2)
            {
                throw new IOException("The download must fail.");
            }
        }
    }
}
