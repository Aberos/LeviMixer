using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using LeviMixer.Application.Devices;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio.Native;

[SupportedOSPlatform("windows")]
internal sealed unsafe partial class AsioDriver : IDisposable
{
    private const uint InProcessServer = 1;
    private const int Success = 0;
    private const int AlternativeSuccess = 0x3f4847a0;
    private const int ErrorMessageLength = 128;

    private const int ReleaseSlot = 2;
    private const int InitSlot = 3;
    private const int GetErrorMessageSlot = 6;
    private const int StartSlot = 7;
    private const int StopSlot = 8;
    private const int GetChannelsSlot = 9;
    private const int GetBufferSizeSlot = 11;
    private const int CanSampleRateSlot = 12;
    private const int GetSampleRateSlot = 13;
    private const int SetSampleRateSlot = 14;
    private const int GetChannelInfoSlot = 18;
    private const int CreateBuffersSlot = 19;
    private const int DisposeBuffersSlot = 20;
    private const int OutputReadySlot = 23;

    private nint _instance;

    private AsioDriver(nint instance) => _instance = instance;

    public string Name { get; private init; } = string.Empty;

    public static AsioDriver Load(AsioDriverInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        var classId = info.ClassId;
        var result = CoCreateInstance(in classId, 0, InProcessServer, in classId, out var instance);
        if (result < 0 || instance == 0)
        {
            throw new AudioDeviceException($"Loading the ASIO driver '{info.Name}' failed (HRESULT 0x{result:X8}).");
        }

        var driver = new AsioDriver(instance) { Name = info.Name };
        try
        {
            driver.Initialize();
            return driver;
        }
        catch
        {
            driver.Dispose();
            throw;
        }
    }

    public AsioChannels Channels()
    {
        int inputs;
        int outputs;
        Ensure(((delegate* unmanaged[Thiscall]<nint, int*, int*, int>)Slot(GetChannelsSlot))(_instance, &inputs, &outputs), "Reading the ASIO channels");
        return new AsioChannels(inputs, outputs);
    }

    public AsioBufferSizes BufferSizes()
    {
        int minimum;
        int maximum;
        int preferred;
        int granularity;
        Ensure(((delegate* unmanaged[Thiscall]<nint, int*, int*, int*, int*, int>)Slot(GetBufferSizeSlot))(_instance, &minimum, &maximum, &preferred, &granularity), "Reading the ASIO buffer sizes");
        return new AsioBufferSizes(minimum, maximum, preferred, granularity);
    }

    public void UseSampleRate(int sampleRate)
    {
        double current;
        Ensure(((delegate* unmanaged[Thiscall]<nint, double*, int>)Slot(GetSampleRateSlot))(_instance, &current), "Reading the ASIO sample rate");
        if ((int)current == sampleRate)
        {
            return;
        }

        if (!IsSuccess(((delegate* unmanaged[Thiscall]<nint, double, int>)Slot(CanSampleRateSlot))(_instance, sampleRate)))
        {
            throw new AudioDeviceException($"The ASIO driver '{Name}' does not support {sampleRate} Hz.");
        }

        Ensure(((delegate* unmanaged[Thiscall]<nint, double, int>)Slot(SetSampleRateSlot))(_instance, sampleRate), "Changing the ASIO sample rate");
    }

    public AsioSampleType SampleTypeOf(int channel, bool isInput)
    {
        var info = new AsioChannelInfo { Channel = channel, IsInput = isInput ? 1 : 0 };
        Ensure(((delegate* unmanaged[Thiscall]<nint, AsioChannelInfo*, int>)Slot(GetChannelInfoSlot))(_instance, &info), "Reading the ASIO channel format");
        var type = (AsioSampleType)info.SampleType;
        return AsioSampleConverter.IsSupported(type)
            ? type
            : throw new AudioDeviceException($"The ASIO driver '{Name}' uses an unsupported sample format ({info.SampleType}).");
    }

    public void CreateBuffers(AsioBufferInfo* buffers, int count, int frames, AsioCallbacks* callbacks) =>
        Ensure(((delegate* unmanaged[Thiscall]<nint, AsioBufferInfo*, int, int, AsioCallbacks*, int>)Slot(CreateBuffersSlot))(_instance, buffers, count, frames, callbacks), "Creating the ASIO buffers");

    public void DisposeBuffers() => ((delegate* unmanaged[Thiscall]<nint, int>)Slot(DisposeBuffersSlot))(_instance);

    public void Start() => Ensure(((delegate* unmanaged[Thiscall]<nint, int>)Slot(StartSlot))(_instance), "Starting the ASIO driver");

    public void Stop() => ((delegate* unmanaged[Thiscall]<nint, int>)Slot(StopSlot))(_instance);

    public bool OutputReady() => IsSuccess(((delegate* unmanaged[Thiscall]<nint, int>)Slot(OutputReadySlot))(_instance));

    public void Dispose()
    {
        if (_instance == 0)
        {
            return;
        }

        ((delegate* unmanaged[Thiscall]<nint, uint>)Slot(ReleaseSlot))(_instance);
        _instance = 0;
    }

    private void Initialize()
    {
        if (((delegate* unmanaged[Thiscall]<nint, nint, int>)Slot(InitSlot))(_instance, 0) == 0)
        {
            throw new AudioDeviceException($"The ASIO driver '{Name}' could not start: {ErrorMessage()}");
        }
    }

    private string ErrorMessage()
    {
        var message = stackalloc byte[ErrorMessageLength];
        message[0] = 0;
        ((delegate* unmanaged[Thiscall]<nint, byte*, void>)Slot(GetErrorMessageSlot))(_instance, message);
        message[ErrorMessageLength - 1] = 0;
        return Marshal.PtrToStringAnsi((nint)message) ?? string.Empty;
    }

    private void Ensure(int result, string operation)
    {
        if (!IsSuccess(result))
        {
            throw new AudioDeviceException($"{operation} for '{Name}' failed (ASIO error {result}).");
        }
    }

    private static bool IsSuccess(int result) => result is Success or AlternativeSuccess;

    private void* Slot(int slot) => (*(void***)_instance)[slot];

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(in Guid classId, nint outer, uint context, in Guid interfaceId, out nint instance);
}
