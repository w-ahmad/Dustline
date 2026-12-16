using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using static System.Math;

namespace Dustline;

// Small PCM stream. The audio thread owns the native blocks for their entire queue lifetime.
sealed unsafe partial class AudioMixer : IDisposable
{
    const int Rate = 24000, Samples = 480, Blocks = 4;
    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    struct Format
    {
        public ushort Tag, Channels;
        public uint Frequency, Bytes;
        public ushort Align, Bits, Extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Header
    {
        public short* Data;
        public uint Length, Used;
        public nuint User;
        public volatile uint Flags;
        public uint Loops;
        public nint Next, Reserved;
    }
    [LibraryImport("winmm")] private static partial uint waveOutOpen(out nint output, uint id, Format* format, nint callback, nint instance, uint flags);
    [LibraryImport("winmm")] private static partial uint waveOutPrepareHeader(nint output, Header* header, int size);
    [LibraryImport("winmm")] private static partial uint waveOutUnprepareHeader(nint output, Header* header, int size);
    [LibraryImport("winmm")] private static partial uint waveOutWrite(nint output, Header* header, int size);
    [LibraryImport("winmm")] private static partial uint waveOutReset(nint output);
    [LibraryImport("winmm")] private static partial uint waveOutClose(nint output);

    public volatile float Engine;
    volatile bool stopped;
    readonly Thread thread;
    readonly ConcurrentQueue<Cue> queue = new();
    readonly List<(Cue cue, int age)> voices = [];
    readonly Random random = new();
    double phase;
    public AudioMixer()
    {
        thread = new Thread(Stream) { IsBackground = true };
        thread.Start();
    }
    public void Play(Cue cue)
    {
        if (queue.Count < 12) queue.Enqueue(cue);
    }
    void Stream()
    {
        Format format = new() { Tag = 1, Channels = 1, Frequency = Rate, Bytes = Rate * 2, Align = 2, Bits = 16 };
        if (waveOutOpen(out nint output, uint.MaxValue, &format, 0, 0, 0) != 0) return;
        Header* headers = stackalloc Header[Blocks];
        short* samples = stackalloc short[Blocks * Samples];
        int ready = 0;
        try
        {
            for (; ready < Blocks; ready++)
            {
                headers[ready] = new() { Data = samples + ready * Samples, Length = Samples * 2 };
                if (waveOutPrepareHeader(output, headers + ready, sizeof(Header)) != 0) return;
            }
            int i = 0;
            while (!stopped)
            {
                Header* block = headers + i;
                if ((block->Flags & 16) != 0) { Thread.Sleep(3); continue; }
                Mix(block->Data);
                if (waveOutWrite(output, block, sizeof(Header)) != 0) break;
                i = (i + 1) % Blocks;
            }
        }
        finally
        {
            waveOutReset(output);
            for (int i = 0; i < ready; i++) waveOutUnprepareHeader(output, headers + i, sizeof(Header));
            waveOutClose(output);
        }
    }
    void Mix(short* data)
    {
        while (queue.TryDequeue(out var cue)) voices.Add((cue, 0));
        float hz = Engine;
        for (int i = 0; i < Samples; i++)
        {
            phase = (phase + Tau * hz / Rate) % Tau;
            double sample = hz == 0 ? 0 : 1100 * (Sin(phase) + .5 * Sin(phase * 2) + .3 * Sin(phase * 4));
            for (int j = voices.Count - 1; j >= 0; j--)
            {
                var (cue, n) = voices[j];
                double t = n / (double)Rate;
                if (t > .5) { voices.RemoveAt(j); continue; }
                voices[j] = (cue, n + 1);
                double tone = cue switch
                {
                    Cue.Coin => Sin(Tau * t * (t < .06 ? 880 : 1320)),
                    Cue.Buy or Cue.Fuel => Sin(Tau * t * (440 + t * 720)),
                    Cue.Thud => Sin(Tau * t * 75),
                    Cue.Crash => 2 * random.NextDouble() - 1,
                    Cue.Empty => Sin(Tau * t * (340 - 300 * t)),
                    _ => Sin(Tau * t * 540)
                };
                sample += 5200 * tone * Exp(-t * (cue == Cue.Click ? 65 : cue == Cue.Crash ? 7 : 13));
            }
            data[i] = (short)Clamp(sample, -32767, 32767);
        }
    }
    public void Dispose() { stopped = true; thread.Join(); }
}
