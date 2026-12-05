using LeviMixer.Application.Devices;
using LeviMixer.Dsp.Buffers;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio;

public sealed class AsioConnectionFactory(IAudioConnectionFactory fallback, IAsioDrivers drivers) : IAudioConnectionFactory
{
    public IAudioConnection Open(AudioConnectionRequest request, IAudioBlockProcessor processor)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!AsioDriverInfo.IsAsio(request.Input.Id) && !AsioDriverInfo.IsAsio(request.Output.Id))
        {
            return fallback.Open(request, processor);
        }

        if (request.Input.Id != request.Output.Id)
        {
            throw new AudioDeviceException("Choose the same ASIO driver for both input and output.");
        }

        var driver = drivers.Installed().FirstOrDefault(installed => installed.DeviceId == request.Input.Id)
            ?? throw new AudioDeviceException($"The ASIO driver '{request.Input.Name}' is not installed.");
        return drivers.Open(driver, request, processor);
    }
}
