namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio.Native;

internal static class AsioMessages
{
    private const int SelectorSupported = 1;
    private const int EngineVersion = 2;
    private const int ResyncRequest = 5;
    private const int LatenciesChanged = 6;
    private const int SupportedEngineVersion = 2;
    private const int Handled = 1;
    private const int Unhandled = 0;

    public static int Answer(int selector, int value) => selector switch
    {
        SelectorSupported => value is EngineVersion or ResyncRequest or LatenciesChanged ? Handled : Unhandled,
        EngineVersion => SupportedEngineVersion,
        ResyncRequest or LatenciesChanged => Handled,
        _ => Unhandled,
    };
}
