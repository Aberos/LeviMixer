using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using LeviMixer.Application.Devices;
using LeviMixer.Dsp.Buffers;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio.Native;

[SupportedOSPlatform("windows")]
internal sealed unsafe class AsioDuplexConnection : IAudioConnection
{
    private const int OutputChannelCount = 2;
    private const int MaxFramesPerBlock = 8_192;
    private const int FirstHalf = 0;
    private const string ThreadName = "LeviMixer ASIO";

    private static AsioDuplexConnection? _running;

    private readonly ComStaThread _thread;
    private readonly IAudioBlockProcessor _processor;
    private AsioDriver? _driver;
    private AsioBufferInfo* _buffers;
    private AsioCallbacks* _callbacks;
    private AsioSampleType[] _inputTypes = [];
    private AsioSampleType[] _outputTypes = [];
    private float[] _input = [];
    private float[] _output = [];
    private int _frames;
    private int _inputCount;
    private int _outputCount;
    private bool _buffersCreated;
    private bool _isStarted;
    private bool _signalsOutputReady;
    private bool _isRendering;
    private int _isDisposed;

    private AsioDuplexConnection(ComStaThread thread, AudioConnectionRequest request, IAudioBlockProcessor processor)
    {
        _thread = thread;
        _processor = processor;
        Request = request;
    }

    public AudioConnectionRequest Request { get; }

    public static AsioDuplexConnection Open(AsioDriverInfo driver, AudioConnectionRequest request, IAudioBlockProcessor processor)
    {
        var connection = new AsioDuplexConnection(new ComStaThread(ThreadName), request, processor);
        try
        {
            connection._thread.Invoke(() => connection.Start(driver));
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) == 1)
        {
            return;
        }

        _thread.Invoke(Shutdown);
        _thread.Dispose();
    }

    private void Start(AsioDriverInfo info)
    {
        if (Interlocked.CompareExchange(ref _running, this, null) is not null)
        {
            throw new AudioDeviceException("Another ASIO driver is already running.");
        }

        var driver = AsioDriver.Load(info);
        _driver = driver;
        driver.UseSampleRate(Request.Format.SampleRate);
        DescribeChannels(driver);
        _frames = driver.BufferSizes().ClosestTo(Request.Format.BufferFrames, MaxFramesPerBlock);
        _input = new float[_frames * Math.Max(1, _inputCount)];
        _output = new float[_frames * OutputChannelCount];
        CreateBuffers(driver);
        _signalsOutputReady = driver.OutputReady();
        Volatile.Write(ref _isRendering, true);
        driver.Start();
        _isStarted = true;
    }

    private void DescribeChannels(AsioDriver driver)
    {
        var channels = driver.Channels();
        _inputCount = channels.Inputs;
        _outputCount = Math.Min(OutputChannelCount, channels.Outputs);
        if (_outputCount == 0)
        {
            throw new AudioDeviceException($"The ASIO driver '{driver.Name}' has no outputs.");
        }

        _inputTypes = [.. Enumerable.Range(0, _inputCount).Select(channel => driver.SampleTypeOf(channel, isInput: true))];
        _outputTypes = [.. Enumerable.Range(0, _outputCount).Select(channel => driver.SampleTypeOf(channel, isInput: false))];
    }

    private void CreateBuffers(AsioDriver driver)
    {
        var count = _inputCount + _outputCount;
        _buffers = (AsioBufferInfo*)NativeMemory.AllocZeroed((nuint)count, (nuint)sizeof(AsioBufferInfo));
        for (var channel = 0; channel < _inputCount; channel++)
        {
            _buffers[channel] = new AsioBufferInfo { IsInput = 1, ChannelNumber = channel };
        }

        for (var channel = 0; channel < _outputCount; channel++)
        {
            _buffers[_inputCount + channel] = new AsioBufferInfo { IsInput = 0, ChannelNumber = channel };
        }

        _callbacks = (AsioCallbacks*)NativeMemory.AllocZeroed((nuint)sizeof(AsioCallbacks));
        _callbacks->BufferSwitch = &OnBufferSwitch;
        _callbacks->SampleRateDidChange = &OnSampleRateChanged;
        _callbacks->Message = &OnMessage;
        _callbacks->BufferSwitchTimeInfo = &OnBufferSwitchTimeInfo;
        driver.CreateBuffers(_buffers, count, _frames, _callbacks);
        _buffersCreated = true;
    }

    private void Shutdown()
    {
        Volatile.Write(ref _isRendering, false);
        if (_driver is { } driver)
        {
            if (_isStarted)
            {
                driver.Stop();
            }

            if (_buffersCreated)
            {
                driver.DisposeBuffers();
            }

            driver.Dispose();
            _driver = null;
        }

        NativeMemory.Free(_buffers);
        NativeMemory.Free(_callbacks);
        _buffers = null;
        _callbacks = null;
        Interlocked.CompareExchange(ref _running, null, this);
    }

    private void Render(int half)
    {
        if (!Volatile.Read(ref _isRendering))
        {
            return;
        }

        ReadInputs(half);
        _output.AsSpan().Clear();
        var input = _inputCount == 0 ? InterleavedInput.None : new InterleavedInput(_input, _inputCount);
        _processor.Process(new AudioBlock(input, InterleavedInput.None, new InterleavedOutput(_output, OutputChannelCount)));
        WriteOutputs(half);
        if (_signalsOutputReady)
        {
            _driver!.OutputReady();
        }
    }

    private void ReadInputs(int half)
    {
        for (var channel = 0; channel < _inputCount; channel++)
        {
            var type = _inputTypes[channel];
            var source = new ReadOnlySpan<byte>(HalfOf(channel, half), _frames * AsioSampleConverter.BytesPerSample(type));
            AsioSampleConverter.ReadChannel(type, source, _input, channel, _inputCount);
        }
    }

    private void WriteOutputs(int half)
    {
        for (var channel = 0; channel < _outputCount; channel++)
        {
            var type = _outputTypes[channel];
            var destination = new Span<byte>(HalfOf(_inputCount + channel, half), _frames * AsioSampleConverter.BytesPerSample(type));
            AsioSampleConverter.WriteChannel(type, _output, channel, OutputChannelCount, destination);
        }
    }

    private void* HalfOf(int buffer, int half) =>
        (void*)(half == FirstHalf ? _buffers[buffer].FirstHalf : _buffers[buffer].SecondHalf);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnBufferSwitch(int half, int directProcess) => Volatile.Read(ref _running)?.Render(half);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static nint OnBufferSwitchTimeInfo(nint time, int half, int directProcess)
    {
        Volatile.Read(ref _running)?.Render(half);
        return time;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static void OnSampleRateChanged(double sampleRate)
    {
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int OnMessage(int selector, int value, nint message, double* options) => AsioMessages.Answer(selector, value);
}
