using LeviMixer.Application.Devices;
using LeviMixer.Infrastructure.SystemAudio.Windows.Asio;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Tests;

public sealed class AsioAwareDeviceCatalogTests
{
    private readonly MutableDeviceCatalog _inner = new();
    private readonly FakeAsioDrivers _drivers = new();

    [Fact]
    public void Adds_each_asio_driver_as_input_and_output()
    {
        var devices = new AsioAwareDeviceCatalog(_inner, _drivers).ListDevices();

        var input = Assert.Single(devices.Inputs, endpoint => AsioDriverInfo.IsAsio(endpoint.Id));
        var output = Assert.Single(devices.Outputs, endpoint => AsioDriverInfo.IsAsio(endpoint.Id));
        Assert.Equal("BEHRINGER USB AUDIO (ASIO)", input.Name);
        Assert.Equal(input.Id, output.Id);
        Assert.False(input.IsDefault);
    }

    [Fact]
    public void Keeps_the_regular_devices_and_their_defaults()
    {
        var devices = new AsioAwareDeviceCatalog(_inner, _drivers).ListDevices();

        Assert.Equal(WindowsDevices.InterfaceInput.Id, devices.DefaultInput?.Id);
        Assert.Equal(WindowsDevices.InterfaceOutput.Id, devices.DefaultOutput?.Id);
    }

    [Fact]
    public void Uses_the_channel_count_reported_by_the_driver()
    {
        _drivers.Channels[FakeAsioDrivers.Behringer.Key] = new AsioChannels(4, 2);

        var devices = new AsioAwareDeviceCatalog(_inner, _drivers).ListDevices();

        Assert.Equal(4, devices.FindInput(FakeAsioDrivers.Behringer.DeviceId)?.ChannelCount);
        Assert.Equal(2, devices.FindOutput(FakeAsioDrivers.Behringer.DeviceId)?.ChannelCount);
    }

    [Fact]
    public void Hides_drivers_that_fail_to_load()
    {
        _drivers.Drivers = [FakeAsioDrivers.Unplugged];

        var devices = new AsioAwareDeviceCatalog(_inner, _drivers).ListDevices();

        Assert.DoesNotContain(devices.Inputs, endpoint => AsioDriverInfo.IsAsio(endpoint.Id));
    }

    [Fact]
    public void Reports_a_missing_driver_when_none_is_installed()
    {
        _drivers.Drivers = [];

        Assert.Equal(AsioSupport.DriverMissing, new AsioAwareDeviceCatalog(_inner, _drivers).ListDevices().Asio);
    }

    [Fact]
    public void Reports_asio_as_ready_when_a_driver_is_installed() =>
        Assert.Equal(AsioSupport.Ready, new AsioAwareDeviceCatalog(_inner, _drivers).ListDevices().Asio);

    [Fact]
    public void Probes_a_working_driver_only_once()
    {
        var catalog = new AsioAwareDeviceCatalog(_inner, _drivers);

        catalog.ListDevices();
        catalog.ListDevices();

        Assert.Equal(1, _drivers.Probes);
    }
}
