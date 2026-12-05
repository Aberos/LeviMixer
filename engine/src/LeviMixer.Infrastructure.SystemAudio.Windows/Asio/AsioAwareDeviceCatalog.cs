using System.Collections.Immutable;
using LeviMixer.Application.Devices;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio;

public sealed class AsioAwareDeviceCatalog(IAudioDeviceCatalog inner, IAsioDrivers drivers) : IAudioDeviceCatalog
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, AsioChannels> _knownChannels = [];

    public AudioDeviceList ListDevices()
    {
        var devices = inner.ListDevices();
        var installed = drivers.Installed();
        var available = AvailableDrivers(installed);
        return new AudioDeviceList(
            [.. devices.Inputs, .. EndpointsOf(available, channels => channels.Inputs)],
            [.. devices.Outputs, .. EndpointsOf(available, channels => channels.Outputs)])
        {
            Asio = installed.IsEmpty ? AsioSupport.DriverMissing : AsioSupport.Ready,
        };
    }

    private static IEnumerable<AudioEndpoint> EndpointsOf(ImmutableArray<(AsioDriverInfo Driver, AsioChannels Channels)> available, Func<AsioChannels, int> channelCount) =>
        available
            .Where(entry => channelCount(entry.Channels) > 0)
            .Select(entry => new AudioEndpoint(entry.Driver.DeviceId, entry.Driver.DisplayName, channelCount(entry.Channels), false));

    private ImmutableArray<(AsioDriverInfo Driver, AsioChannels Channels)> AvailableDrivers(ImmutableArray<AsioDriverInfo> installed)
    {
        var available = ImmutableArray.CreateBuilder<(AsioDriverInfo, AsioChannels)>();
        foreach (var driver in installed)
        {
            if (ChannelsOf(driver) is { } channels)
            {
                available.Add((driver, channels));
            }
        }

        return available.ToImmutable();
    }

    private AsioChannels? ChannelsOf(AsioDriverInfo driver)
    {
        lock (_gate)
        {
            if (_knownChannels.TryGetValue(driver.Key, out var known))
            {
                return known;
            }

            try
            {
                var channels = drivers.ChannelsOf(driver);
                _knownChannels[driver.Key] = channels;
                return channels;
            }
            catch (AudioDeviceException)
            {
                return null;
            }
        }
    }
}
