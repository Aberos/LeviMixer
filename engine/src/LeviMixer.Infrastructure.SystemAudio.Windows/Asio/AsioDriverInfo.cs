using LeviMixer.Application.Devices;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio;

public sealed record AsioDriverInfo(string Key, string Name, Guid ClassId)
{
    private const string IdPrefix = "asio:";
    private const string NameSuffix = " (ASIO)";

    public AudioDeviceId DeviceId => new(IdPrefix + Key);

    public string DisplayName => Name + NameSuffix;

    public static bool IsAsio(AudioDeviceId id) => id.Value.StartsWith(IdPrefix, StringComparison.Ordinal);
}
