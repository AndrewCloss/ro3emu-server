namespace Ro3Emu.Server.Game;

/// <summary>"!afktime": the GM's own Bonus Time bank set by hand (TEST AID, not original).</summary>
public sealed partial class WildAfkService
{
    /// <summary>
    /// Sets the GM's own Bonus Time to <paramref name="minutes"/> (the OnHookFightTimeLimit cap when null) and
    /// syncs 5035. The running interval is settled first, so nothing already consumed is charged twice. TEST AID,
    /// not original: the client has no such request; the bank otherwise refills only at the daily reset.
    /// </summary>
    public async Task<string> GmSetTimeAsync(GameSession s, int? minutes)
    {
        if (s.Activities.WildAfk is not { } state) return "Bonus Time is not loaded for this role.";
        long seconds = minutes is { } m ? Math.Max(0, m) * 60L : CapSeconds;
        using var fieldHold = await FieldGainsService.HoldAsync(s); // written at once below
        using var scope = await EnterStateScopeAsync(s, state, "gm");
        if (_loop.Owners != null && scope == null) return "The role is busy; try again.";
        await state.Gate.WaitAsync();
        try
        {
            if (!Owns(s, state)) return "The role changed; try again.";
            await ReconcileCoreAsync(s, Now);
            state.Info.HighMultiplierTimeSeconds = seconds;
            state.RemainderMs = 0;
            Save(s);
            s.Synced.Remove(Sync);
            await SyncAsync(s);
            return $"Bonus Time: {seconds / 60} min left (daily refill at the reset, cap {CapSeconds / 60} min).";
        }
        finally { state.Gate.Release(); }
    }
}
