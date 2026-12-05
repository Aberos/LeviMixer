namespace LeviMixer.Infrastructure.SystemAudio.Windows.Tests;

public sealed class WindowsFactAttribute : FactAttribute
{
    private const string NotWindows = "Requires Windows";

    public WindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip = NotWindows;
        }
    }
}
