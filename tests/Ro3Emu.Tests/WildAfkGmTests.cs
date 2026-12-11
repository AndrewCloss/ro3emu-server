using Romsg;
using Ro3Emu.Bot;
using Ro3Emu.Server.Game;

namespace Ro3Emu.Tests;

/// <summary>The "!afktime" GM command (test aid): the GM's own Bonus Time set by hand, here through the loopback /ro3emu/gm.</summary>
public sealed class WildAfkGmTests : IAsyncLifetime
{
    private TestServer _server = null!;

    public async Task InitializeAsync() => _server = await TestServer.StartSyntheticAsync();

    public async Task DisposeAsync() => await _server.DisposeAsync();

    private Task<long> BonusSeconds(BotClient bot) =>
        _server.Loop.InvokeAsync(() => Task.FromResult(_server.Session(bot).Activities.WildAfk!.Info.HighMultiplierTimeSeconds));

    private static async Task<long> Synced(BotClient bot, long seconds) =>
        (await TestServer.NextAsync(bot, WildAfkService.Sync, DBWildAFKInfoIncrement.Parser,
            m => m.HighMultiplierTimeSeconds == seconds)).HighMultiplierTimeSeconds;

    [Fact]
    public async Task AMinuteCountSetsTheBankAndNoCountFillsItToTheCap()
    {
        await using var bot = await _server.InWorldAsync("AfkGm");
        await bot.Inbox.WaitAsync(e => e.IsGame(WildAfkService.Sync), TestServer.DefaultWait);

        await _server.GmAsync(bot, "!afktime 5");
        Assert.Equal(300, await Synced(bot, 300));
        Assert.Equal(300, await BonusSeconds(bot));

        await _server.GmAsync(bot, "!afktime"); // the synthetic data sets no OnHookFightTimeLimit: the 180 minute default cap
        Assert.Equal(180 * 60, await Synced(bot, 180 * 60));
        Assert.Equal(180 * 60, await BonusSeconds(bot));
    }
}
