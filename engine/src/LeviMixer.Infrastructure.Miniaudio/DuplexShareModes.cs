using Hexa.NET.MiniAudio;

namespace LeviMixer.Infrastructure.Miniaudio;

internal readonly record struct DuplexShareModes(MaShareMode Capture, MaShareMode Playback);
