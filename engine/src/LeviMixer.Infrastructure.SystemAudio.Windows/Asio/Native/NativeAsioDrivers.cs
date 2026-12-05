using System.Collections.Immutable;
using System.Runtime.Versioning;
using LeviMixer.Application.Devices;
using LeviMixer.Dsp.Buffers;
using Microsoft.Win32;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio.Native;

[SupportedOSPlatform("windows")]
public sealed class NativeAsioDrivers : IAsioDrivers
{
    private const string RegistryPath = @"SOFTWARE\ASIO";
    private const string ClassIdValue = "CLSID";
    private const string DescriptionValue = "Description";
    private const string ProbeThreadName = "LeviMixer ASIO probe";

    public ImmutableArray<AsioDriverInfo> Installed()
    {
        using var root = Registry.LocalMachine.OpenSubKey(RegistryPath);
        if (root is null)
        {
            return [];
        }

        var drivers = ImmutableArray.CreateBuilder<AsioDriverInfo>();
        foreach (var key in root.GetSubKeyNames())
        {
            if (Describe(root, key) is { } driver)
            {
                drivers.Add(driver);
            }
        }

        return drivers.ToImmutable();
    }

    public AsioChannels ChannelsOf(AsioDriverInfo driver)
    {
        using var thread = new ComStaThread(ProbeThreadName);
        return thread.Invoke(() =>
        {
            using var loaded = AsioDriver.Load(driver);
            return loaded.Channels();
        });
    }

    public IAudioConnection Open(AsioDriverInfo driver, AudioConnectionRequest request, IAudioBlockProcessor processor) =>
        AsioDuplexConnection.Open(driver, request, processor);

    private static AsioDriverInfo? Describe(RegistryKey root, string key)
    {
        using var entry = root.OpenSubKey(key);
        if (entry?.GetValue(ClassIdValue) is not string classId || !Guid.TryParse(classId, out var parsed))
        {
            return null;
        }

        var name = entry.GetValue(DescriptionValue) as string;
        return new AsioDriverInfo(key, string.IsNullOrWhiteSpace(name) ? key : name, parsed);
    }
}
