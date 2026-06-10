using System.Media;

namespace PrismaticVault;

public sealed class AudioEngine : IDisposable
{
    private SoundPlayer? _player;
    private string _lastKey = "";
    private bool _disposed;

    public void Apply(GameState? state)
    {
        if (_disposed || state is null)
        {
            return;
        }

        var biome = GameData.GetBiome(state.CurrentBiomeId);
        var volume = Math.Clamp(state.Settings.Volume, 0, 100);
        var key = $"{biome.Id}:{volume}";
        if (key == _lastKey)
        {
            return;
        }

        _lastKey = key;
        Stop();
        if (volume <= 0)
        {
            return;
        }

        try
        {
            var path = Path.Combine(Path.GetTempPath(), $"prismatic_vault_{biome.Id}_{volume}.wav");
            if (!File.Exists(path))
            {
                File.WriteAllBytes(path, BuildLoop(biome, volume));
            }

            _player = new SoundPlayer(path);
            _player.LoadAsync();
            _player.PlayLooping();
        }
        catch
        {
            Stop();
        }
    }

    public void Stop()
    {
        try
        {
            _player?.Stop();
            _player?.Dispose();
        }
        catch
        {
            // Audio is cosmetic; never interrupt the campaign for it.
        }
        finally
        {
            _player = null;
        }
    }

    public void Dispose()
    {
        _disposed = true;
        Stop();
    }

    private static byte[] BuildLoop(Biome biome, int volume)
    {
        const int sampleRate = 22050;
        const int seconds = 3;
        var samples = sampleRate * seconds;
        var data = new short[samples];
        var freqs = FrequenciesFor(biome.Id);
        var amplitude = (short)(Math.Clamp(volume, 0, 100) * 70);

        for (var i = 0; i < samples; i++)
        {
            var t = i / (double)sampleRate;
            var fade = Math.Min(1.0, Math.Min(t / 0.08, (seconds - t) / 0.08));
            var pulse = 0.55 + 0.45 * Math.Sin(2 * Math.PI * 0.5 * t);
            var value = 0.0;
            for (var f = 0; f < freqs.Length; f++)
            {
                value += Math.Sin(2 * Math.PI * freqs[f] * t + f * 0.7) / freqs.Length;
            }

            data[i] = (short)(value * amplitude * pulse * fade);
        }

        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        var byteRate = sampleRate * 2;
        var dataSize = samples * 2;

        writer.Write("RIFF"u8.ToArray());
        writer.Write(36 + dataSize);
        writer.Write("WAVE"u8.ToArray());
        writer.Write("fmt "u8.ToArray());
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(sampleRate);
        writer.Write(byteRate);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8.ToArray());
        writer.Write(dataSize);
        foreach (var sample in data)
        {
            writer.Write(sample);
        }

        return stream.ToArray();
    }

    private static double[] FrequenciesFor(string biomeId) => biomeId switch
    {
        "city" => new[] { 220.0, 277.18, 329.63 },
        "dungeon" => new[] { 82.41, 123.47, 146.83 },
        "forest" => new[] { 196.0, 246.94, 392.0 },
        "mountain" => new[] { 174.61, 261.63, 349.23 },
        "swamp" => new[] { 98.0, 185.0, 233.08 },
        "desert" => new[] { 146.83, 220.0, 369.99 },
        "crystal" => new[] { 261.63, 392.0, 523.25 },
        "graveyard" => new[] { 110.0, 164.81, 220.0 },
        "temple" => new[] { 73.42, 146.83, 293.66 },
        "final" => new[] { 55.0, 207.65, 415.3 },
        _ => new[] { 130.81, 196.0, 261.63 }
    };
}
