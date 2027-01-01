using Terra.Updates;
using Xunit;

namespace Terra.Updates.Tests;

public sealed class UpdateDeskTests
{
    private readonly FakeReleases _releases = new();

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private sealed class FakeReleases : IReleases
    {
        public FoundRelease? Newest { get; set; }

        public Exception? Fault { get; set; }

        /// <summary>The download waits for it.</summary>
        public TaskCompletionSource Gate { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public List<string> Installed { get; } = [];

        public Task<FoundRelease?> Find(CancellationToken cancel) =>
            Fault is null ? Task.FromResult(Newest) : Task.FromException<FoundRelease?>(Fault);

        public async Task Install(FoundRelease release, Action<long, long> tell, CancellationToken cancel)
        {
            tell(30, 100);
            await Gate.Task.WaitAsync(cancel);
            if (Fault is not null)
            {
                throw Fault;
            }
            tell(100, 100);
            Installed.Add(release.Version);
        }
    }

    private UpdateDesk Desk(AutomaticUpdates automatic, string newest, bool isInstalled = false)
    {
        _releases.Newest = new(newest, isInstalled);
        return new(_releases, "1.2.3") { Automatic = automatic };
    }

    [Theory]
    [InlineData(AutomaticUpdates.Off, "1.2.4", false)]
    [InlineData(AutomaticUpdates.Fixes, "1.2.4", true)]
    [InlineData(AutomaticUpdates.Fixes, "1.3.0", false)]
    [InlineData(AutomaticUpdates.Fixes, "1.3.1", false)]
    [InlineData(AutomaticUpdates.All, "1.2.4", true)]
    [InlineData(AutomaticUpdates.All, "1.3.0", true)]
    [InlineData(AutomaticUpdates.All, "2.0.0", false)]
    [InlineData(AutomaticUpdates.Fixes, "2.2.4", false)]
    public async Task The_player_chooses_what_comes_alone_and_a_major_version_never_does(AutomaticUpdates automatic, string newest, bool isAlone)
    {
        _releases.Gate.SetResult();
        var desk = Desk(automatic, newest);
        await desk.Check(Cancel);
        Assert.Equal(isAlone ? UpdateStep.Ready : UpdateStep.Waits, desk.State.Step);
        Assert.Equal(newest, desk.State.Version);
        Assert.Equal(isAlone ? [newest] : [], _releases.Installed);
        Assert.False(desk.IsWanted);
    }

    [Fact]
    public async Task With_nothing_newer_there_is_nothing_to_show()
    {
        var desk = new UpdateDesk(_releases, "1.2.3");
        Assert.False(desk.HasChecked);
        await desk.Check(Cancel);
        Assert.Equal(UpdateStep.None, desk.State.Step);
        Assert.True(desk.HasChecked);
        Assert.Empty(desk.CheckProblem);
    }

    [Fact]
    public async Task A_version_from_before_waits_only_for_the_restart()
    {
        var desk = Desk(AutomaticUpdates.Off, "1.3.0", isInstalled: true);
        await desk.Check(Cancel);
        Assert.Equal(UpdateStep.Ready, desk.State.Step);
        await desk.Install(Cancel);
        Assert.True(desk.IsWanted);
        Assert.Empty(_releases.Installed);
    }

    [Fact]
    public async Task The_player_sees_how_far_the_download_is()
    {
        var desk = Desk(AutomaticUpdates.Off, "2.0.0");
        await desk.Check(Cancel);
        var work = desk.Install(Cancel);
        Assert.Equal(new UpdateState(UpdateStep.Downloads, "2.0.0", 30, 100), desk.State);
        Assert.True(desk.IsWanted);
        _releases.Gate.SetResult();
        await work;
        Assert.Equal(UpdateStep.Ready, desk.State.Step);
        Assert.True(desk.IsWanted);
    }

    [Fact]
    public async Task A_click_during_a_quiet_download_waits_for_that_one()
    {
        var desk = Desk(AutomaticUpdates.All, "1.3.0");
        var check = desk.Check(Cancel);
        var click = desk.Install(Cancel);
        Assert.Equal(UpdateStep.Downloads, desk.State.Step);
        _releases.Gate.SetResult();
        await Task.WhenAll(check, click);
        Assert.Equal(["1.3.0"], _releases.Installed);
        Assert.True(desk.IsWanted);
    }

    [Fact]
    public async Task The_player_can_stop_and_install_later()
    {
        var desk = Desk(AutomaticUpdates.Off, "1.3.0");
        await desk.Check(Cancel);
        var work = desk.Install(Cancel);
        desk.Stop();
        await work;
        Assert.Equal(UpdateStep.Waits, desk.State.Step);
        Assert.False(desk.IsWanted);
        Assert.Empty(desk.InstallProblem);
        _releases.Gate.SetResult();
        await desk.Install(Cancel);
        Assert.Equal(UpdateStep.Ready, desk.State.Step);
    }

    [Fact]
    public async Task A_bad_download_frees_the_game_and_can_be_tried_again()
    {
        var desk = Desk(AutomaticUpdates.Off, "1.3.0");
        await desk.Check(Cancel);
        _releases.Fault = new IOException("no network");
        _releases.Gate.SetResult();
        await desk.Install(Cancel);
        Assert.Equal(UpdateStep.Waits, desk.State.Step);
        Assert.Equal("no network", desk.InstallProblem);
        Assert.False(desk.IsWanted);
        _releases.Fault = null;
        await desk.Install(Cancel);
        Assert.Equal(UpdateStep.Ready, desk.State.Step);
        Assert.Empty(desk.InstallProblem);
    }

    [Fact]
    public async Task A_check_with_no_network_keeps_what_the_game_knew()
    {
        var desk = Desk(AutomaticUpdates.Off, "1.3.0");
        await desk.Check(Cancel);
        _releases.Fault = new HttpRequestException("no network");
        await desk.Check(Cancel);
        Assert.Equal("1.3.0", desk.State.Version);
        Assert.Equal("no network", desk.CheckProblem);

        // The player did not try to install, so no page may say that it failed.
        Assert.Empty(desk.InstallProblem);
    }
}
