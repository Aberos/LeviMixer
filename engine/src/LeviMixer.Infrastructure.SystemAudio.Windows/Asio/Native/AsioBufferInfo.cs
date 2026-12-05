using System.Runtime.InteropServices;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio.Native;

[StructLayout(LayoutKind.Sequential, Pack = 4)]
internal struct AsioBufferInfo
{
    public int IsInput;
    public int ChannelNumber;
    public nint FirstHalf;
    public nint SecondHalf;
}
