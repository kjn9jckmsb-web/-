using System;
using System.IO;
using System.Media;
using System.Reflection;
using System.Text;

namespace CharacterDesktopPet
{
    internal sealed class PetSounds : IDisposable
    {
        private const int SampleRate = 24000;
        private const int PcmWaveHeaderBytes = 44;
        private static readonly string[] KeyFiles = { "key-w.wav", "key-a.wav", "key-s.wav", "key-d.wav" };
        private readonly MemoryStream tapWave = MakeTap();
        private readonly SoundPlayer[] keys = new SoundPlayer[KeyFiles.Length];
        private readonly SoundPlayer[] quietKeys = new SoundPlayer[KeyFiles.Length];
        private readonly SoundPlayer tap;
        private int cachedVolume = -1;

        internal PetSounds()
        {
            tap = Load(tapWave);
        }

        internal void PlayTap() { tap.Play(); }

        internal void PlayKey(Controls pressed, bool quiet, int volume)
        {
            if (volume <= 0) return;
            KeyPlayer(pressed, quiet, volume).Play();
        }

        private SoundPlayer KeyPlayer(Controls pressed, bool quiet, int volume)
        {
            if (cachedVolume != volume)
            {
                ReleaseKeys(keys);
                ReleaseKeys(quietKeys);
                cachedVolume = volume;
            }

            int voice = (pressed & Controls.D) != 0 ? 3 : (pressed & Controls.S) != 0 ? 2 : (pressed & Controls.A) != 0 ? 1 : 0;
            SoundPlayer[] group = quiet ? quietKeys : keys;
            if (group[voice] == null)
            {
                double gain = volume / 100.0 * (quiet ? .18 : 1);
                group[voice] = Load(ReadKeyWave(voice, gain));
            }
            return group[voice];
        }

        public void Dispose()
        {
            tap.Dispose();
            tapWave.Dispose();
            ReleaseKeys(keys);
            ReleaseKeys(quietKeys);
        }

        private static void ReleaseKeys(SoundPlayer[] group)
        {
            for (int index = 0; index < group.Length; index++)
            {
                SoundPlayer player = group[index];
                if (player == null) continue;
                Stream wave = player.Stream;
                player.Dispose();
                wave.Dispose();
                group[index] = null;
            }
        }

        private static SoundPlayer Load(MemoryStream source)
        {
            var sound = new SoundPlayer(source);
            sound.Load();
            return sound;
        }

        private static MemoryStream MakeTap()
        {
            const int samples = 3600;
            double phase = 0;
            return MakeWave(samples, index =>
            {
                double t = index / (double)SampleRate;
                double frequency = 570 + 290 * Math.Exp(-31 * t);
                phase += frequency * 2 * Math.PI / SampleRate;
                double envelope = Math.Min(1, t / .007) * Math.Exp(-28 * t) * Math.Min(1, (samples - index) / 440.0);
                double tone = Math.Sin(phase) + .18 * Math.Sin(phase * 2) * Math.Exp(-24 * t);
                return (short)(8200 * envelope * tone);
            });
        }

        private static MemoryStream ReadKeyWave(int voice, double gain)
        {
            using (var source = Assembly.GetExecutingAssembly().GetManifestResourceStream("CharacterDesktopPet." + KeyFiles[voice]))
            {
                if (source == null) return MakeKeyClick(voice, gain);
                var wave = new MemoryStream((int)source.Length);
                source.CopyTo(wave);

                if (gain != 1)
                {
                    // The embedded clips are 16-bit PCM with a standard 44-byte WAVE header.
                    byte[] bytes = wave.GetBuffer();
                    for (int offset = PcmWaveHeaderBytes; offset + 1 < wave.Length; offset += 2)
                    {
                        short sample = (short)(bytes[offset] | bytes[offset + 1] << 8);
                        short adjusted = (short)Math.Round(sample * gain);
                        bytes[offset] = (byte)adjusted;
                        bytes[offset + 1] = (byte)(adjusted >> 8);
                    }
                }
                wave.Position = 0;
                return wave;
            }
        }

        private static MemoryStream MakeKeyClick(int voice, double gain)
        {
            const int samples = 1536;
            var random = new Random(180 + voice);
            return MakeWave(samples, index =>
            {
                double time = index / (double)SampleRate;
                double phase = 2 * Math.PI * time;
                double body = Math.Sin(phase * (280 + 20 * voice)) * Math.Exp(-87 * time);
                double rim = Math.Sin(phase * (1510 + 71 * voice)) * Math.Exp(-218 * time);
                double snap = (random.NextDouble() * 2 - 1) * Math.Exp(-460 * time);
                double fade = Math.Min(1, time * 1200) * Math.Min(1, (samples - index - 1) / 220.0);
                return (short)(gain * 6600 * fade * (.60 * body + .21 * rim + .27 * snap));
            });
        }

        private static MemoryStream MakeWave(int samples, Func<int, short> sampleAt)
        {
            var stream = new MemoryStream(44 + samples * 2);
            using (var writer = new BinaryWriter(stream, Encoding.ASCII, true))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + samples * 2);
                writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(SampleRate);
                writer.Write(SampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(samples * 2);
                for (int index = 0; index < samples; index++) writer.Write(sampleAt(index));
            }
            stream.Position = 0;
            return stream;
        }
    }
}
