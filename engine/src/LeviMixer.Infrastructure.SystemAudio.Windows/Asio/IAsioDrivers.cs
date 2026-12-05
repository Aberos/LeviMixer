using System.Collections.Immutable;
using LeviMixer.Application.Devices;
using LeviMixer.Dsp.Buffers;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio;

public interface IAsioDrivers
{
    ImmutableArray<AsioDriverInfo> Installed();

    AsioChannels ChannelsOf(AsioDriverInfo driver);

    IAudioConnection Open(AsioDriverInfo driver, AudioConnectionRequest request, IAudioBlockProcessor processor);
}
