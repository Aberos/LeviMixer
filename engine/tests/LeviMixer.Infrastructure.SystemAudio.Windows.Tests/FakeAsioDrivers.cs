using System.Collections.Immutable;
using LeviMixer.Application.Devices;
using LeviMixer.Dsp.Buffers;
using LeviMixer.Infrastructure.SystemAudio.Windows.Asio;
using LeviMixer.Testing.Fakes;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Tests;

internal sealed class FakeAsioDrivers : IAsioDrivers
{
    public static AsioDriverInfo Behringer { get; } = new("BEHRINGER USB AUDIO", "BEHRINGER USB AUDIO", Guid.Parse("0351302f-b1f1-4a5d-8613-787f77c20ea4"));

    public static AsioDriverInfo Unplugged { get; } = new("ASIO4ALL v2", "ASIO4ALL v2", Guid.Parse("232685c6-6548-49d8-846d-4141a3ef7560"));

    public ImmutableArray<AsioDriverInfo> Drivers { get; set; } = [Behringer];

    public Dictionary<string, AsioChannels> Channels { get; } = new() { [Behringer.Key] = new AsioChannels(2, 2) };

    public int Probes { get; private set; }

    public List<(AsioDriverInfo Driver, AudioConnectionRequest Request)> Opened { get; } = [];

    public ImmutableArray<AsioDriverInfo> Installed() => Drivers;

    public AsioChannels ChannelsOf(AsioDriverInfo driver)
    {
        Probes++;
        return Channels.TryGetValue(driver.Key, out var channels)
            ? channels
            : throw new AudioDeviceException($"{driver.Name} has no device.");
    }

    public IAudioConnection Open(AsioDriverInfo driver, AudioConnectionRequest request, IAudioBlockProcessor processor)
    {
        Opened.Add((driver, request));
        return new FakeAudioConnection(request, processor);
    }
}
