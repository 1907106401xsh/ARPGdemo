using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TinySwordsARPG.EditorTools
{
    public static class TinySwordsAudioSynth
    {
        private const int SampleRate = 44100;

        public static void GenerateAllAudioAssets()
        {
            string sfxDir = Path.Combine(Application.dataPath, "Audio/SFX");
            string bgmDir = Path.Combine(Application.dataPath, "Audio/BGM");
            Directory.CreateDirectory(sfxDir);
            Directory.CreateDirectory(bgmDir);

            WriteWav(Path.Combine(sfxDir, "SFX_Slash.wav"), GenerateSlash(false));
            WriteWav(Path.Combine(sfxDir, "SFX_HeavySlash.wav"), GenerateSlash(true));
            WriteWav(Path.Combine(sfxDir, "SFX_Hit.wav"), GenerateHit());
            WriteWav(Path.Combine(sfxDir, "SFX_Parry.wav"), GenerateParry());
            WriteWav(Path.Combine(sfxDir, "SFX_Dash.wav"), GenerateDash());
            WriteWav(Path.Combine(sfxDir, "SFX_Arrow.wav"), GenerateArrow());
            WriteWav(Path.Combine(sfxDir, "SFX_Explosion.wav"), GenerateExplosion());
            WriteWav(Path.Combine(sfxDir, "SFX_Heal.wav"), GenerateHeal());
            WriteWav(Path.Combine(sfxDir, "SFX_PickupGold.wav"), GeneratePickupGold());
            WriteWav(Path.Combine(sfxDir, "SFX_PickupMeat.wav"), GeneratePickupMeat());
            WriteWav(Path.Combine(sfxDir, "SFX_LevelUp.wav"), GenerateFanfare(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.12f, 0.28f));
            WriteWav(Path.Combine(sfxDir, "SFX_WaveHorn.wav"), GenerateWaveHorn());
            WriteWav(Path.Combine(sfxDir, "SFX_Victory.wav"), GenerateFanfare(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 0.14f, 0.45f));
            WriteWav(Path.Combine(sfxDir, "SFX_Defeat.wav"), GenerateFanfare(new[] { 392.0f, 349.23f, 311.13f, 261.63f }, 0.20f, 0.45f));
            WriteWav(Path.Combine(sfxDir, "SFX_UIClick.wav"), GenerateUIClick());
            WriteWav(Path.Combine(bgmDir, "BGM_BastionTheme.wav"), GenerateMedievalBgmLoop());

            AssetDatabase.Refresh();
        }

        private static float[] GenerateSlash(bool heavy)
        {
            float dur = heavy ? 0.24f : 0.16f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            System.Random rng = new System.Random(heavy ? 102 : 101);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.65f)) * Mathf.Exp(-u * 2.4f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float cutoff = heavy ? 0.14f : 0.24f;
                lp += (white - lp) * cutoff;
                float freq = Mathf.Lerp(heavy ? 360f : 560f, heavy ? 110f : 180f, u);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.35f;
                buf[i] = (lp * 0.85f + tone) * env * 0.72f;
            }
            ApplyFade(buf);
            return buf;
        }

        private static float[] GenerateHit()
        {
            float dur = 0.14f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            System.Random rng = new System.Random(201);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float env = Mathf.Exp(-u * 6.5f);
                float freq = Mathf.Lerp(190f, 52f, u);
                float thump = Mathf.Sin(2f * Mathf.PI * freq * t);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.35f;
                buf[i] = (thump * 0.7f + lp * 0.55f) * env * 0.8f;
            }
            ApplyFade(buf);
            return buf;
        }

        private static float[] GenerateParry()
        {
            float dur = 0.38f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float env = Mathf.Exp(-u * 4.8f);
                float s1 = Mathf.Sin(2f * Mathf.PI * 1175f * t);
                float s2 = Mathf.Sin(2f * Mathf.PI * 2349f * t) * 0.55f;
                float s3 = Mathf.Sin(2f * Mathf.PI * 3520f * t) * 0.3f;
                float s4 = Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.4f;
                buf[i] = (s1 + s2 + s3 + s4) * 0.35f * env;
            }
            ApplyFade(buf);
            return buf;
        }

        private static float[] GenerateDash()
        {
            float dur = 0.17f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            System.Random rng = new System.Random(305);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float u = (float)i / n;
                float env = Mathf.Sin(Mathf.PI * u) * Mathf.Exp(-u * 1.6f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * Mathf.Lerp(0.32f, 0.08f, u);
                buf[i] = lp * env * 0.75f;
            }
            ApplyFade(buf);
            return buf;
        }

        private static float[] GenerateArrow()
        {
            float dur = 0.13f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float env = Mathf.Exp(-u * 5.2f);
                float freq = Mathf.Lerp(950f, 340f, u);
                buf[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.55f;
            }
            ApplyFade(buf);
            return buf;
        }

        private static float[] GenerateExplosion()
        {
            float dur = 0.42f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            System.Random rng = new System.Random(409);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float env = Mathf.Exp(-u * 4.2f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * Mathf.Lerp(0.28f, 0.05f, u);
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 34f, u) * t);
                buf[i] = (lp * 0.75f + sub * 0.65f) * env * 0.75f;
            }
            ApplyFade(buf);
            return buf;
        }

        private static float[] GenerateHeal()
        {
            float dur = 0.45f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float env = Mathf.Sin(Mathf.PI * u) * Mathf.Exp(-u * 1.4f);
                float f1 = Mathf.Lerp(523.25f, 783.99f, u);
                float f2 = Mathf.Lerp(659.25f, 1046.5f, u);
                buf[i] = (Mathf.Sin(2f * Mathf.PI * f1 * t) + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.6f) * 0.35f * env;
            }
            ApplyFade(buf);
            return buf;
        }

        private static float[] GeneratePickupGold()
        {
            float dur = 0.11f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float freq = Mathf.Lerp(880f, 1320f, Mathf.Min(1f, u * 1.6f));
                float env = Mathf.Exp(-u * 4.5f);
                buf[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * freq * t)) * env * 0.48f;
            }
            ApplyFade(buf);
            return buf;
        }

        private static float[] GeneratePickupMeat()
        {
            return GenerateFanfare(new[] { 440f, 554.37f, 659.25f }, 0.06f, 0.10f);
        }

        private static float[] GenerateWaveHorn()
        {
            float dur = 0.75f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float env = Mathf.Min(1f, u * 6f) * Mathf.Exp(-Mathf.Max(0f, u - 0.35f) * 3.2f);
                float f = u < 0.35f ? 220f : 293.66f;
                float s = Mathf.Sin(2f * Mathf.PI * f * t)
                        + 0.45f * Mathf.Sin(4f * Mathf.PI * f * t)
                        + 0.20f * Mathf.Sin(6f * Mathf.PI * f * t);
                buf[i] = s * 0.32f * env;
            }
            ApplyFade(buf);
            return buf;
        }

        private static float[] GenerateUIClick()
        {
            float dur = 0.028f;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            System.Random rng = new System.Random(701);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SampleRate;
                float u = (float)i / n;
                float env = Mathf.Exp(-u * 7f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.4f;
                float pop = Mathf.Sin(2f * Mathf.PI * 760f * t) * 0.5f;
                buf[i] = (lp * 0.5f + pop) * env * 0.6f;
            }
            ApplyFade(buf, 0.002f);
            return buf;
        }

        private static float[] GenerateFanfare(float[] notes, float noteSpacing, float tail)
        {
            float dur = notes.Length * noteSpacing + tail;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                float start = k * noteSpacing;
                float noteLen = noteSpacing + tail * 0.7f;
                float freq = notes[k];
                int i0 = Mathf.RoundToInt(start * SampleRate);
                int i1 = Mathf.Min(n, Mathf.RoundToInt((start + noteLen) * SampleRate));
                for (int i = i0; i < i1; i++)
                {
                    float lt = (i - i0) / (float)SampleRate;
                    float u = lt / noteLen;
                    float env = Mathf.Min(1f, lt / 0.012f) * Mathf.Exp(-u * 3.2f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * lt)
                               + 0.30f * Mathf.Sin(4f * Mathf.PI * freq * lt)
                               + 0.12f * Mathf.Sin(6f * Mathf.PI * freq * lt);
                    buf[i] += wave * 0.34f * env;
                }
            }
            Normalize(buf, 0.82f);
            ApplyFade(buf);
            return buf;
        }

        private static float[] GenerateMedievalBgmLoop()
        {
            // 16-bar gentle heroic medieval lute/harp loop at 120 BPM (16 seconds seamless)
            float beatDur = 0.5f;
            int totalBeats = 32;
            float dur = totalBeats * beatDur;
            int n = Mathf.RoundToInt(SampleRate * dur);
            float[] buf = new float[n];

            // D Dorian progression: Dm - C - Bb - C - Dm - F - C - A
            float[] bassRoots = { 146.83f, 130.81f, 116.54f, 130.81f, 146.83f, 174.61f, 130.81f, 110.00f };
            float[][] chords =
            {
                new[] { 293.66f, 349.23f, 440.00f, 587.33f },
                new[] { 261.63f, 329.63f, 392.00f, 523.25f },
                new[] { 233.08f, 293.66f, 349.23f, 466.16f },
                new[] { 261.63f, 329.63f, 392.00f, 523.25f },
                new[] { 293.66f, 349.23f, 440.00f, 587.33f },
                new[] { 349.23f, 440.00f, 523.25f, 698.46f },
                new[] { 261.63f, 329.63f, 392.00f, 523.25f },
                new[] { 220.00f, 293.66f, 329.63f, 440.00f }
            };
            float[] melody =
            {
                587.33f, 0f, 659.25f, 698.46f,
                659.25f, 587.33f, 523.25f, 0f,
                587.33f, 0f, 523.25f, 466.16f,
                523.25f, 0f, 392.00f, 0f,
                587.33f, 659.25f, 698.46f, 880.00f,
                783.99f, 698.46f, 659.25f, 587.33f,
                523.25f, 587.33f, 659.25f, 523.25f,
                440.00f, 0f, 587.33f, 0f
            };

            // Warm bass pad per 4-beat bar
            for (int bar = 0; bar < 8; bar++)
            {
                float start = bar * 4f * beatDur;
                float len = 4f * beatDur;
                float root = bassRoots[bar];
                int i0 = Mathf.RoundToInt(start * SampleRate);
                int i1 = Mathf.Min(n, Mathf.RoundToInt((start + len) * SampleRate));
                for (int i = i0; i < i1; i++)
                {
                    float lt = (i - i0) / (float)SampleRate;
                    float env = Mathf.Min(1f, lt / 0.08f) * Mathf.Min(1f, (len - lt) / 0.12f);
                    float bass = Mathf.Sin(2f * Mathf.PI * root * lt) + 0.25f * Mathf.Sin(4f * Mathf.PI * root * lt);
                    buf[i] += bass * 0.22f * env;
                }

                // Pluck harp arpeggio every half-beat
                for (int step = 0; step < 8; step++)
                {
                    float noteStart = start + step * (beatDur * 0.5f);
                    float noteFreq = chords[bar][step % 4];
                    AddPluck(buf, noteStart, 0.42f, noteFreq, 0.16f);
                }
            }

            // Heroic flute/harp melody
            for (int b = 0; b < melody.Length; b++)
            {
                if (melody[b] <= 1f) continue;
                AddPluck(buf, b * beatDur, 0.58f, melody[b], 0.22f);
            }

            Normalize(buf, 0.68f);
            ApplyFade(buf, 0.02f);
            return buf;
        }

        private static void AddPluck(float[] buf, float startSec, float lenSec, float freq, float gain)
        {
            int i0 = Mathf.RoundToInt(startSec * SampleRate);
            int i1 = Mathf.Min(buf.Length, Mathf.RoundToInt((startSec + lenSec) * SampleRate));
            for (int i = i0; i < i1; i++)
            {
                float lt = (i - i0) / (float)SampleRate;
                float u = lt / lenSec;
                float env = Mathf.Min(1f, lt / 0.01f) * Mathf.Exp(-u * 3.8f);
                float s = Mathf.Sin(2f * Mathf.PI * freq * lt) + 0.25f * Mathf.Sin(4f * Mathf.PI * freq * lt);
                buf[i] += s * gain * env;
            }
        }

        private static void ApplyFade(float[] buf, float fadeSec = 0.005f)
        {
            int fadeSamples = Mathf.Min(buf.Length / 4, Mathf.RoundToInt(SampleRate * fadeSec));
            for (int i = 0; i < fadeSamples; i++)
            {
                float g = (float)i / Mathf.Max(1, fadeSamples);
                buf[i] *= g;
                buf[buf.Length - 1 - i] *= g;
            }
        }

        private static void Normalize(float[] buf, float peakTarget)
        {
            float max = 0.0001f;
            for (int i = 0; i < buf.Length; i++)
            {
                float a = Mathf.Abs(buf[i]);
                if (a > max) max = a;
            }
            float scale = peakTarget / max;
            for (int i = 0; i < buf.Length; i++)
            {
                buf[i] *= scale;
            }
        }

        private static void WriteWav(string path, float[] samples)
        {
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                int byteRate = SampleRate * 2;
                int dataSize = samples.Length * 2;

                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataSize);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(SampleRate);
                bw.Write(byteRate);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(dataSize);

                for (int i = 0; i < samples.Length; i++)
                {
                    short val = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                    bw.Write(val);
                }
            }
        }
    }
}
