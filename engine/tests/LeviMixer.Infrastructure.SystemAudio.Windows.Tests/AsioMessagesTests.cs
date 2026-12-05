using LeviMixer.Infrastructure.SystemAudio.Windows.Asio.Native;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Tests;

public sealed class AsioMessagesTests
{
    private const int SelectorSupported = 1;
    private const int EngineVersion = 2;
    private const int ResetRequest = 3;
    private const int SupportsTimeInfo = 7;

    [Fact]
    public void Reports_asio_2_as_the_host_version() =>
        Assert.Equal(2, AsioMessages.Answer(EngineVersion, 0));

    [Fact]
    public void Declines_reset_requests_and_time_info() =>
        Assert.Equal([0, 0], [AsioMessages.Answer(SelectorSupported, ResetRequest), AsioMessages.Answer(SelectorSupported, SupportsTimeInfo)]);

    [Fact]
    public void Announces_support_for_the_engine_version_query() =>
        Assert.Equal(1, AsioMessages.Answer(SelectorSupported, EngineVersion));
}
