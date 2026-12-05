using LeviMixer.Infrastructure.SystemAudio.Windows.Asio;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Tests;

public sealed class AsioBufferSizesTests
{
    private const int Unbounded = 8_192;

    [Theory]
    [InlineData(128, 128)]
    [InlineData(100, 128)]
    [InlineData(16, 64)]
    [InlineData(4_096, 2_048)]
    public void Powers_of_two_round_up_within_the_driver_limits(int requested, int expected)
    {
        var sizes = new AsioBufferSizes(64, 2_048, 256, -1);

        Assert.Equal(expected, sizes.ClosestTo(requested, Unbounded));
    }

    [Theory]
    [InlineData(128, 144)]
    [InlineData(144, 144)]
    [InlineData(1_000, 960)]
    public void Fixed_steps_round_up_to_the_next_step(int requested, int expected)
    {
        var sizes = new AsioBufferSizes(48, 960, 480, 48);

        Assert.Equal(expected, sizes.ClosestTo(requested, Unbounded));
    }

    [Fact]
    public void A_driver_with_a_single_size_keeps_its_preferred_size()
    {
        var sizes = new AsioBufferSizes(512, 512, 512, 0);

        Assert.Equal(512, sizes.ClosestTo(128, Unbounded));
    }

    [Fact]
    public void The_mixer_block_limit_caps_the_size()
    {
        var sizes = new AsioBufferSizes(64, 16_384, 256, -1);

        Assert.Equal(8_192, sizes.ClosestTo(16_384, 8_192));
    }
}
