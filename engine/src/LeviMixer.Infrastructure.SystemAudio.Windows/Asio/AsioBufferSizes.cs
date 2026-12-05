using System.Numerics;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio;

internal readonly record struct AsioBufferSizes(int Minimum, int Maximum, int Preferred, int Granularity)
{
    private const int PowersOfTwo = -1;
    private const int PreferredOnly = 0;

    public int ClosestTo(int requestedFrames, int largestAllowed)
    {
        var upper = Math.Max(Minimum, Math.Min(Maximum, largestAllowed));
        if (Granularity == PreferredOnly || Minimum >= upper)
        {
            return Math.Clamp(Preferred, Minimum, upper);
        }

        var wanted = Math.Clamp(requestedFrames, Minimum, upper);
        return Granularity == PowersOfTwo ? NextPowerOfTwo(wanted, upper) : NextStep(wanted, upper);
    }

    private int NextPowerOfTwo(int wanted, int upper)
    {
        var candidate = (int)BitOperations.RoundUpToPowerOf2((uint)wanted);
        if (candidate <= upper)
        {
            return candidate;
        }

        var largest = (int)BitOperations.RoundUpToPowerOf2((uint)upper + 1) / 2;
        return largest >= Minimum ? largest : Preferred;
    }

    private int NextStep(int wanted, int upper)
    {
        var steps = (wanted - Minimum + Granularity - 1) / Granularity;
        var candidate = Minimum + (steps * Granularity);
        return candidate <= upper ? candidate : candidate - Granularity;
    }
}
