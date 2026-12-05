using System.Buffers.Binary;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio;

internal static class AsioSampleConverter
{
    private const int Int24Bytes = 3;
    private const int Int24SignShift = 8;
    private const int Int16Bits = 16;
    private const int Int18Bits = 18;
    private const int Int20Bits = 20;
    private const int Int24Bits = 24;
    private const int Int32Bits = 32;
    private const int BitsPerByte = 8;

    public static bool IsSupported(AsioSampleType type) => Enum.IsDefined(type);

    public static int BytesPerSample(AsioSampleType type) => type switch
    {
        AsioSampleType.Int16 => sizeof(short),
        AsioSampleType.Int24 => Int24Bytes,
        AsioSampleType.Float64 => sizeof(double),
        _ => sizeof(int),
    };

    public static void ReadChannel(AsioSampleType type, ReadOnlySpan<byte> source, Span<float> interleaved, int channel, int channelCount)
    {
        var bytes = BytesPerSample(type);
        var frames = Math.Min(source.Length / bytes, interleaved.Length / channelCount);
        for (var frame = 0; frame < frames; frame++)
        {
            interleaved[(frame * channelCount) + channel] = Read(type, source.Slice(frame * bytes, bytes));
        }
    }

    public static void WriteChannel(AsioSampleType type, ReadOnlySpan<float> interleaved, int channel, int channelCount, Span<byte> destination)
    {
        var bytes = BytesPerSample(type);
        var frames = Math.Min(destination.Length / bytes, interleaved.Length / channelCount);
        for (var frame = 0; frame < frames; frame++)
        {
            Write(type, interleaved[(frame * channelCount) + channel], destination.Slice(frame * bytes, bytes));
        }
    }

    private static float Read(AsioSampleType type, ReadOnlySpan<byte> sample) => type switch
    {
        AsioSampleType.Int16 => BinaryPrimitives.ReadInt16LittleEndian(sample) / FullScale(Int16Bits),
        AsioSampleType.Int24 => ReadInt24(sample) / FullScale(Int24Bits),
        AsioSampleType.Float32 => BinaryPrimitives.ReadSingleLittleEndian(sample),
        AsioSampleType.Float64 => (float)BinaryPrimitives.ReadDoubleLittleEndian(sample),
        _ => (float)(BinaryPrimitives.ReadInt32LittleEndian(sample) / FullScale(SignificantBits(type))),
    };

    private static void Write(AsioSampleType type, float value, Span<byte> sample)
    {
        switch (type)
        {
            case AsioSampleType.Int16:
                BinaryPrimitives.WriteInt16LittleEndian(sample, (short)Quantize(value, Int16Bits));
                break;
            case AsioSampleType.Int24:
                WriteInt24(sample, (int)Quantize(value, Int24Bits));
                break;
            case AsioSampleType.Float32:
                BinaryPrimitives.WriteSingleLittleEndian(sample, value);
                break;
            case AsioSampleType.Float64:
                BinaryPrimitives.WriteDoubleLittleEndian(sample, value);
                break;
            default:
                BinaryPrimitives.WriteInt32LittleEndian(sample, (int)Quantize(value, SignificantBits(type)));
                break;
        }
    }

    private static int SignificantBits(AsioSampleType type) => type switch
    {
        AsioSampleType.Int32With16Bits => Int16Bits,
        AsioSampleType.Int32With18Bits => Int18Bits,
        AsioSampleType.Int32With20Bits => Int20Bits,
        AsioSampleType.Int32With24Bits => Int24Bits,
        _ => Int32Bits,
    };

    private static float FullScale(int bits) => (float)Math.ScaleB(1d, bits - 1);

    private static long Quantize(float value, int bits)
    {
        var fullScale = Math.ScaleB(1d, bits - 1);
        return (long)Math.Clamp(Math.Round(value * fullScale), -fullScale, fullScale - 1);
    }

    private static int ReadInt24(ReadOnlySpan<byte> sample) =>
        ((sample[0] | (sample[1] << BitsPerByte) | (sample[2] << (2 * BitsPerByte))) << Int24SignShift) >> Int24SignShift;

    private static void WriteInt24(Span<byte> sample, int value)
    {
        sample[0] = (byte)value;
        sample[1] = (byte)(value >> BitsPerByte);
        sample[2] = (byte)(value >> (2 * BitsPerByte));
    }
}
