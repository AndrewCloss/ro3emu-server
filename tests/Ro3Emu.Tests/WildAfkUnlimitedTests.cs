using Ro3Emu.Server.Game;

namespace Ro3Emu.Tests;

/// <summary>The UnlimitedBonusTime host option (not original): field Bonus Time keeps its bank at the cap.</summary>
public sealed class WildAfkUnlimitedTests : IAsyncLifetime
{
    private const long CapSeconds = 180 * 60; // the synthetic data sets no OnHookFightTimeLimit: the 180 minute default

    private TestServer _server = null!;

    public async Task InitializeAsync() => _server = await TestServer.StartSyntheticAsync(o => o.UnlimitedBonusTime = true);

    public async Task DisposeAsync() => await _server.DisposeAsync();

    [Fact]
    public async Task TheBankStartsFullAndStaysFullWhileTheConsumedSecondsStillCount()
    {
        await using var bot = await _server.InWorldAsync("AfkUnlimited");
        await bot.Inbox.WaitAsync(e => e.IsGame(WildAfkService.Sync), TestServer.DefaultWait);
        var session = _server.Session(bot);
        var afk = _server.Service<WildAfkService>();

        var (start, bank, active, today) = await _server.Loop.InvokeAsync(async () =>
        {
            var state = session.Activities.WildAfk!;
            long start = state.Info.HighMultiplierTimeSeconds;
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            state.Info.HighMultiplierTimeSeconds = 1; // the last second, which would end Bonus Time without the option
            state.Info.IsHighMagnification = true; state.Info.IsSuspended = false;
            state.LastKillAtMs = now; state.AccountedAtMs = now - 5000; state.RemainderMs = 0; state.ConsumedTodaySeconds = 0;
            await afk.ReconcileAsync(session);
            return (start, state.Info.HighMultiplierTimeSeconds, state.Info.IsHighMagnification, state.ConsumedTodaySeconds);
        });

        Assert.Equal(CapSeconds, start);
        Assert.Equal(CapSeconds, bank);
        Assert.True(active);
        Assert.Equal(1, today);
    }
}
