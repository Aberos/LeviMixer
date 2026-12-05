using System.Runtime.InteropServices;

namespace LeviMixer.Infrastructure.SystemAudio.Windows.Asio.Native;

[StructLayout(LayoutKind.Sequential, Pack = 4)]
internal unsafe struct AsioCallbacks
{
    public delegate* unmanaged[Cdecl]<int, int, void> BufferSwitch;
    public delegate* unmanaged[Cdecl]<double, void> SampleRateDidChange;
    public delegate* unmanaged[Cdecl]<int, int, nint, double*, int> Message;
    public delegate* unmanaged[Cdecl]<nint, int, int, nint> BufferSwitchTimeInfo;
}
