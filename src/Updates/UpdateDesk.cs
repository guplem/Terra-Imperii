namespace Terra.Updates;

public enum UpdateStep
{
    /// <summary>The game knows no newer version.</summary>
    None,

    /// <summary>A newer version waits for the player.</summary>
    Waits,
    Downloads,

    /// <summary>All of it is here. The game checks the files and puts them in their place.</summary>
    Unpacks,

    /// <summary>The next start opens it.</summary>
    Ready,
}

/// <summary>What the screen shows of the new version.</summary>
/// <param name="Step">How far it is.</param>
/// <param name="Version">The new version, or nothing.</param>
/// <param name="Done">The bytes of the download that are here.</param>
/// <param name="Whole">All bytes, or 0 when nobody knows it.</param>
public sealed record UpdateState(UpdateStep Step, string Version = "", long Done = 0, long Whole = 0);

/// <summary>
/// Everything about a new version while the game runs: the quiet check, the click of the player, and the download that both
/// share. Any thread can ask it.
/// </summary>
public sealed class UpdateDesk(IReleases releases, string running) : IDisposable
{
    private readonly SemaphoreSlim _turn = new(1);
    private volatile UpdateState _state = new(UpdateStep.None);
    private volatile CancellationTokenSource? _stop;
    private volatile FoundRelease? _found;
    private volatile bool _isWanted;

    public UpdateState State => _state;

    public AutomaticUpdates Automatic { get; set; } = AutomaticUpdates.All;

    /// <summary>The player pressed "Install", so the game waits and then opens again.</summary>
    public bool IsWanted => _isWanted;

    public bool IsChecking { get; private set; }

    /// <summary>At least one check ended well, so the game can say that it is the newest one.</summary>
    public bool HasChecked { get; private set; }

    /// <summary>Why the last check got no answer, or nothing.</summary>
    public string CheckProblem { get; private set; } = "";

    /// <summary>Why the last download did not work, or nothing.</summary>
    public string InstallProblem { get; private set; } = "";

    /// <summary>Looks for a newer version, and downloads it when the player allows that.</summary>
    public async Task Check(CancellationToken cancel)
    {
        await _turn.WaitAsync(cancel);
        IsChecking = true;
        try
        {
            _found = await releases.Find(cancel);
            (HasChecked, CheckProblem) = (true, "");
            _state = _found is null ? new(UpdateStep.None) : new(_found.IsInstalled ? UpdateStep.Ready : UpdateStep.Waits, _found.Version);
            IsChecking = false;
            if (_found is { IsInstalled: false } && Automatic.Takes(running, _found.Version))
            {
                await Download(_found, cancel);
            }
        }
        catch (Exception error) when (!cancel.IsCancellationRequested)
        {
            // No network, or a strange answer. The game works without it, and looks again later.
            CheckProblem = error.Message;
        }
        finally
        {
            IsChecking = false;
            _turn.Release();
        }
    }

    /// <summary>The player wants the version now. A quiet download that already runs goes on, and the player waits for it.</summary>
    public async Task Install(CancellationToken cancel)
    {
        _isWanted = true;
        await _turn.WaitAsync(cancel);
        try
        {
            if (_isWanted && _state.Step == UpdateStep.Waits)
            {
                await Download(_found!, cancel);
            }
            _isWanted &= _state.Step == UpdateStep.Ready;
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>The player plays on. What is here already stays for the next try.</summary>
    public void Stop()
    {
        _isWanted = false;
        try
        {
            _stop?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // It ended in this moment.
        }
    }

    public void Dispose() => _turn.Dispose();

    private async Task Download(FoundRelease release, CancellationToken cancel)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        (_stop, InstallProblem) = (stop, "");
        _state = new(UpdateStep.Downloads, release.Version);
        try
        {
            await releases.Install(release, (done, whole) => _state = new(whole > 0 && done >= whole ? UpdateStep.Unpacks : UpdateStep.Downloads, release.Version, done, whole), stop.Token);
            _state = new(UpdateStep.Ready, release.Version);
        }
        catch (Exception error)
        {
            _state = new(UpdateStep.Waits, release.Version);
            InstallProblem = stop.IsCancellationRequested ? "" : error.Message;
        }
        finally
        {
            _stop = null;
        }
    }
}
