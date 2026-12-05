using LeviMixer.Application.Devices;
using LeviMixer.Dsp.Buffers;
using LeviMixer.Infrastructure.SystemAudio.Windows.Asio;
using LeviMixer.Testing.Fakes;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Tests;

public sealed class AsioConnectionFactoryTests
{
    private static readonly AudioEndpoint AsioInput = new(FakeAsioDrivers.Behringer.DeviceId, FakeAsioDrivers.Behringer.DisplayName, 2, false);
    private static readonly AudioEndpoint AsioOutput = AsioInput;

    private readonly FakeAudioConnectionFactory _fallback = new();
    private readonly FakeAsioDrivers _drivers = new();
    private readonly IAudioBlockProcessor _processor = new SilentProcessor();

    [Fact]
    public void Regular_devices_open_through_the_fallback()
    {
        var connection = Factory().Open(Request(WindowsDevices.InterfaceInput, WindowsDevices.InterfaceOutput), _processor);

        Assert.Same(_fallback.Current, connection);
        Assert.Empty(_drivers.Opened);
    }

    [Fact]
    public void Asio_input_and_output_open_the_driver()
    {
        Factory().Open(Request(AsioInput, AsioOutput), _processor);

        var opened = Assert.Single(_drivers.Opened);
        Assert.Equal(FakeAsioDrivers.Behringer, opened.Driver);
        Assert.Empty(_fallback.Opened);
    }

    [Fact]
    public void Mixing_asio_with_a_regular_device_is_refused()
    {
        var failure = Assert.Throws<AudioDeviceException>(() => Factory().Open(Request(AsioInput, WindowsDevices.InterfaceOutput), _processor));

        Assert.Contains("same ASIO driver", failure.Message, StringComparison.Ordinal);
        Assert.Empty(_drivers.Opened);
        Assert.Empty(_fallback.Opened);
    }

    [Fact]
    public void An_uninstalled_driver_is_reported()
    {
        _drivers.Drivers = [];

        Assert.Throws<AudioDeviceException>(() => Factory().Open(Request(AsioInput, AsioOutput), _processor));
    }

    private AsioConnectionFactory Factory() => new(_fallback, _drivers);

    private static AudioConnectionRequest Request(AudioEndpoint input, AudioEndpoint output) => new(input, output, StreamFormat.Default);

    private sealed class SilentProcessor : IAudioBlockProcessor
    {
        public void Process(AudioBlock block)
        {
        }
    }
}
