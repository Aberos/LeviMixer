using LeviMixer.Infrastructure.SystemAudio.Windows.Asio;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Tests;

public sealed class AsioSampleConverterTests
{
    private const float Tolerance = 1e-4f;

    [Theory]
    [InlineData((int)AsioSampleType.Int16)]
    [InlineData((int)AsioSampleType.Int24)]
    [InlineData((int)AsioSampleType.Int32)]
    [InlineData((int)AsioSampleType.Float32)]
    [InlineData((int)AsioSampleType.Float64)]
    [InlineData((int)AsioSampleType.Int32With24Bits)]
    public void Samples_survive_a_round_trip(int sampleType)
    {
        var type = (AsioSampleType)sampleType;
        float[] original = [0f, 0.5f, -0.5f, 0.25f, -1f];
        var bytes = new byte[original.Length * AsioSampleConverter.BytesPerSample(type)];
        var restored = new float[original.Length];

        AsioSampleConverter.WriteChannel(type, original, 0, 1, bytes);
        AsioSampleConverter.ReadChannel(type, bytes, restored, 0, 1);

        Assert.All(original.Zip(restored), pair => Assert.Equal(pair.First, pair.Second, Tolerance));
    }

    [Fact]
    public void Reading_fills_only_the_requested_channel_of_the_interleaved_block()
    {
        var bytes = new byte[2 * sizeof(short)];
        AsioSampleConverter.WriteChannel(AsioSampleType.Int16, [0.5f, -0.5f], 0, 1, bytes);
        var interleaved = new float[4];

        AsioSampleConverter.ReadChannel(AsioSampleType.Int16, bytes, interleaved, 1, 2);

        Assert.Equal([0f, 0.5f, 0f, -0.5f], interleaved, new ToleranceComparer());
    }

    [Fact]
    public void Writing_takes_the_requested_channel_from_the_interleaved_block()
    {
        var bytes = new byte[2 * sizeof(int)];
        var restored = new float[2];

        AsioSampleConverter.WriteChannel(AsioSampleType.Int32, [0.1f, 0.9f, 0.2f, -0.9f], 1, 2, bytes);
        AsioSampleConverter.ReadChannel(AsioSampleType.Int32, bytes, restored, 0, 1);

        Assert.Equal([0.9f, -0.9f], restored, new ToleranceComparer());
    }

    [Theory]
    [InlineData((int)AsioSampleType.Int16)]
    [InlineData((int)AsioSampleType.Int24)]
    [InlineData((int)AsioSampleType.Int32)]
    public void Integer_formats_clip_instead_of_wrapping(int sampleType)
    {
        var type = (AsioSampleType)sampleType;
        var bytes = new byte[2 * AsioSampleConverter.BytesPerSample(type)];
        var restored = new float[2];

        AsioSampleConverter.WriteChannel(type, [1.5f, -1.5f], 0, 1, bytes);
        AsioSampleConverter.ReadChannel(type, bytes, restored, 0, 1);

        Assert.Equal(1f, restored[0], Tolerance);
        Assert.Equal(-1f, restored[1], Tolerance);
    }

    [Fact]
    public void Unknown_formats_are_not_supported() =>
        Assert.False(AsioSampleConverter.IsSupported((AsioSampleType)0));

    private sealed class ToleranceComparer : IEqualityComparer<float>
    {
        public bool Equals(float x, float y) => Math.Abs(x - y) <= Tolerance;

        public int GetHashCode(float obj) => 0;
    }
}
