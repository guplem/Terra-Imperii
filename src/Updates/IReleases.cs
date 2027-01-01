namespace Terra.Updates;

/// <summary>Where new versions come from.</summary>
public interface IReleases
{
    /// <summary>The newest version, or null when there is nothing to do.</summary>
    Task<FoundRelease?> Find(CancellationToken cancel);

    /// <summary>Downloads it into its own folder. The next start of the game opens it.</summary>
    /// <param name="release">What <see cref="Find"/> gave.</param>
    /// <param name="tell">Hears how many bytes are here, and of how many. The second number is 0 when nobody knows it.</param>
    /// <param name="cancel">Stops it. The next try goes on from there.</param>
    Task Install(FoundRelease release, Action<long, long> tell, CancellationToken cancel);
}

/// <summary>A version that is newer than the one that runs.</summary>
/// <param name="Version">Such as 1.4.0.</param>
/// <param name="IsInstalled">It is on this computer already, and only a restart is missing.</param>
public sealed record FoundRelease(string Version, bool IsInstalled)
{
    internal IReadOnlyDictionary<string, Uri> Links { get; init; } = new Dictionary<string, Uri>();
}
