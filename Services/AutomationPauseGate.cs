namespace AutoClickSelector.Services;

/// <summary>Shared pause switch for every automated click workflow.</summary>
public static class AutomationPauseGate
{
    private static volatile bool isPaused;
    public static bool IsPaused
    {
        get => isPaused;
        set => isPaused = value;
    }

    public static async Task WaitIfPausedAsync(CancellationToken token)
    {
        while (isPaused)
            await Task.Delay(100, token);
    }
}
