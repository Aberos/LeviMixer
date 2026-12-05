using System.Runtime.InteropServices;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio.Native;

[StructLayout(LayoutKind.Sequential, Pack = 4)]
internal unsafe struct AsioChannelInfo
{
    public const int NameLength = 32;

    public int Channel;
    public int IsInput;
    public int IsActive;
    public int ChannelGroup;
    public int SampleType;
    public fixed byte Name[NameLength];
}
