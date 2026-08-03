using System.Media;

namespace PomodoroTimer;

/// <summary>
/// Synthesizes short, soft notification chimes entirely offline (no audio assets)
/// so office-appropriate sounds don't depend on any external file.
/// </summary>
public static class ToneGenerator
{
    private const int SampleRate = 44100;

    public static SoundPlayer CreateWorkEndChime()
    {
        // Gentle ascending two-note chime: C5 -> E5.
        var bytes = BuildTonesWav(
            (523.25, 150),
            (659.25, 150));
        return LoadPlayer(bytes);
    }

    public static SoundPlayer CreateBreakEndChime()
    {
        // Gentle descending two-note chime: E5 -> C5 (distinguishable by ear from work-end).
        var bytes = BuildTonesWav(
            (659.25, 150),
            (523.25, 150));
        return LoadPlayer(bytes);
    }

    private static SoundPlayer LoadPlayer(byte[] wavBytes)
    {
        var stream = new MemoryStream(wavBytes);
        var player = new SoundPlayer(stream);
        player.Load();
        return player;
    }

    private static byte[] BuildTonesWav(params (double freqHz, int durationMs)[] tones)
    {
        var allSamples = new List<short>();
        foreach (var (freqHz, durationMs) in tones)
        {
            allSamples.AddRange(GenerateSine(freqHz, durationMs));
            allSamples.AddRange(new short[SampleRate * 20 / 1000]); // 20ms silence gap
        }

        return BuildWavFile(allSamples.ToArray());
    }

    private static short[] GenerateSine(double freqHz, int durationMs, double amplitude = 0.25, int fadeMs = 25)
    {
        var totalSamples = SampleRate * durationMs / 1000;
        var fadeSamples = Math.Max(1, SampleRate * fadeMs / 1000);
        var samples = new short[totalSamples];

        for (var i = 0; i < totalSamples; i++)
        {
            var t = i / (double)SampleRate;
            var envelope = amplitude;

            if (i < fadeSamples)
                envelope *= i / (double)fadeSamples;
            else if (i > totalSamples - fadeSamples)
                envelope *= (totalSamples - i) / (double)fadeSamples;

            samples[i] = (short)(envelope * short.MaxValue * Math.Sin(2 * Math.PI * freqHz * t));
        }

        return samples;
    }

    private static byte[] BuildWavFile(short[] samples)
    {
        const int bitsPerSample = 16;
        const int channels = 1;
        var dataSize = samples.Length * sizeof(short);
        var byteRate = SampleRate * channels * bitsPerSample / 8;
        var blockAlign = channels * bitsPerSample / 8;

        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write("RIFF"u8.ToArray());
            writer.Write(36 + dataSize);
            writer.Write("WAVE"u8.ToArray());

            writer.Write("fmt "u8.ToArray());
            writer.Write(16);
            writer.Write((short)1); // PCM
            writer.Write((short)channels);
            writer.Write(SampleRate);
            writer.Write(byteRate);
            writer.Write((short)blockAlign);
            writer.Write((short)bitsPerSample);

            writer.Write("data"u8.ToArray());
            writer.Write(dataSize);
            foreach (var sample in samples)
                writer.Write(sample);
        }

        return stream.ToArray();
    }
}
