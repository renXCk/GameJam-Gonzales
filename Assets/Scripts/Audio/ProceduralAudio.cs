using System;
using System.Collections.Generic;
using UnityEngine;

namespace RudolphGame
{
    /// <summary>
    /// Tiny offline synthesizer. Generates all of the game's music and sound effects as AudioClips
    /// at startup, so the project ships with 100% original audio and no external audio files.
    /// </summary>
    public static class ProceduralAudio
    {
        public const int SampleRate = 44100;

        private enum Wave { Sine, Square, Triangle, Saw }

        // ------------------------------------------------------------------ helpers

        private static AudioClip ToClip(string name, float[] data, float normalizeTo = 0.85f)
        {
            float peak = 0f;
            for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            if (peak > 0.0001f)
            {
                float gain = normalizeTo / peak;
                for (int i = 0; i < data.Length; i++) data[i] *= gain;
            }
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Osc(Wave wave, double phase, float duty = 0.5f)
        {
            double p = phase - Math.Floor(phase);
            switch (wave)
            {
                case Wave.Square: return p < duty ? 0.6f : -0.6f;
                case Wave.Triangle: return (float)(p < 0.5 ? 4.0 * p - 1.0 : 3.0 - 4.0 * p);
                case Wave.Saw: return (float)(2.0 * p - 1.0) * 0.5f;
                default: return (float)Math.Sin(phase * 2.0 * Math.PI);
            }
        }

        private static float MidiToFreq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        private static readonly Dictionary<string, int> NoteOffsets = new Dictionary<string, int>
        {
            { "C", 0 }, { "C#", 1 }, { "Db", 1 }, { "D", 2 }, { "D#", 3 }, { "Eb", 3 }, { "E", 4 }, { "F", 5 },
            { "F#", 6 }, { "Gb", 6 }, { "G", 7 }, { "G#", 8 }, { "Ab", 8 }, { "A", 9 }, { "A#", 10 }, { "Bb", 10 }, { "B", 11 }
        };

        /// <summary>Parses "D5" into a MIDI note number.</summary>
        private static int ParseNote(string token)
        {
            int split = token.Length - 1;
            while (split > 0 && (char.IsDigit(token[split - 1]))) split--;
            string name = token.Substring(0, split);
            int octave = int.Parse(token.Substring(split));
            return 12 * (octave + 1) + NoteOffsets[name];
        }

        private struct NoteEvent
        {
            public int Step;
            public int Length;
            public int Midi;
        }

        /// <summary>Parses a melody string such as "D5:2 F5:2 R:4" (lengths in 16th steps).</summary>
        private static List<NoteEvent> ParseMelody(string melody)
        {
            var events = new List<NoteEvent>();
            int step = 0;
            foreach (string raw in melody.Split(new[] { ' ', '\n', '\r', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = raw.Split(':');
                int length = int.Parse(parts[1]);
                if (parts[0] != "R")
                    events.Add(new NoteEvent { Step = step, Length = length, Midi = ParseNote(parts[0]) });
                step += length;
            }
            return events;
        }

        /// <summary>Simple ADSR-ish envelope, returns 0 after release.</summary>
        private static float Envelope(double t, double noteLength, float attack, float decay, float sustain, float release)
        {
            if (t < 0) return 0f;
            if (t < attack) return (float)(t / attack);
            if (t < attack + decay) return Mathf.Lerp(1f, sustain, (float)((t - attack) / decay));
            if (t < noteLength) return sustain;
            double r = t - noteLength;
            if (r < release) return sustain * (1f - (float)(r / release));
            return 0f;
        }

        /// <summary>Renders a tone into a looping buffer (wraps around the end for seamless loops).</summary>
        private static void RenderTone(float[] buffer, double startSec, double lengthSec, float freq, float volume, Wave wave,
            float attack, float decay, float sustain, float release, float duty = 0.5f, float vibrato = 0f, bool wrap = true)
        {
            int start = (int)(startSec * SampleRate);
            int total = (int)((lengthSec + release) * SampleRate);
            double phase = 0;
            for (int i = 0; i < total; i++)
            {
                double t = (double)i / SampleRate;
                float env = Envelope(t, lengthSec, attack, decay, sustain, release);
                double f = freq * (1.0 + vibrato * Math.Sin(t * 2.0 * Math.PI * 5.5) * Math.Min(1.0, t * 3.0));
                phase += f / SampleRate;
                int index = start + i;
                if (index >= buffer.Length)
                {
                    if (!wrap) break;
                    index %= buffer.Length;
                }
                buffer[index] += Osc(wave, phase, duty) * env * volume;
            }
        }

        /// <summary>Bell / music box tone: sine with inharmonic partials and exponential decay.</summary>
        private static void RenderBell(float[] buffer, double startSec, float freq, float volume, float decayTime, bool wrap = true)
        {
            int start = (int)(startSec * SampleRate);
            int total = (int)(decayTime * 4f * SampleRate);
            for (int i = 0; i < total; i++)
            {
                double t = (double)i / SampleRate;
                float env = Mathf.Exp((float)(-t / decayTime)) * Mathf.Min(1f, (float)(t * 400.0));
                double w = t * 2.0 * Math.PI * freq;
                float s = (float)(Math.Sin(w) + 0.35 * Math.Sin(w * 2.76) * Math.Exp(-t * 6) + 0.18 * Math.Sin(w * 5.4) * Math.Exp(-t * 10));
                int index = start + i;
                if (index >= buffer.Length)
                {
                    if (!wrap) break;
                    index %= buffer.Length;
                }
                buffer[index] += s * env * volume;
            }
        }

        private static void RenderKick(float[] buffer, double startSec, float volume)
        {
            int start = (int)(startSec * SampleRate);
            int total = (int)(0.25 * SampleRate);
            double phase = 0;
            for (int i = 0; i < total && start + i < buffer.Length; i++)
            {
                double t = (double)i / SampleRate;
                double f = 45 + 110 * Math.Exp(-t * 30);
                phase += f / SampleRate;
                float env = Mathf.Exp((float)(-t * 14));
                buffer[start + i] += (float)Math.Sin(phase * 2 * Math.PI) * env * volume;
            }
        }

        private static void RenderNoiseHit(float[] buffer, double startSec, float length, float volume, float tone, float highpass, System.Random rng, bool wrap = true)
        {
            int start = (int)(startSec * SampleRate);
            int total = (int)(length * SampleRate);
            float prevIn = 0f, hp = 0f, lp = 0f;
            double phase = 0;
            for (int i = 0; i < total; i++)
            {
                double t = (double)i / SampleRate;
                float env = Mathf.Exp((float)(-t / (length * 0.25f)));
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                // one-pole high-pass then mild low-pass to shape the noise
                hp = highpass * (hp + n - prevIn);
                prevIn = n;
                lp += (hp - lp) * 0.6f;
                phase += tone / SampleRate;
                float s = lp + (tone > 0 ? (float)Math.Sin(phase * 2 * Math.PI) * 0.5f : 0f);
                int index = start + i;
                if (index >= buffer.Length)
                {
                    if (!wrap) break;
                    index %= buffer.Length;
                }
                buffer[index] += s * env * volume;
            }
        }

        /// <summary>Sleigh-bell style jingle: short bursts of metallic partials.</summary>
        private static void RenderJingle(float[] buffer, double startSec, float volume, System.Random rng, bool wrap = true)
        {
            int start = (int)(startSec * SampleRate);
            int total = (int)(0.18 * SampleRate);
            float[] partials = { 5200f, 6870f, 8300f, 9650f };
            for (int i = 0; i < total; i++)
            {
                double t = (double)i / SampleRate;
                float env = Mathf.Exp((float)(-t * 28)) * (0.7f + 0.3f * (float)rng.NextDouble());
                float s = 0f;
                for (int p = 0; p < partials.Length; p++)
                    s += (float)Math.Sin(t * 2 * Math.PI * partials[p] * (1 + 0.002 * p)) * 0.25f;
                int index = start + i;
                if (index >= buffer.Length)
                {
                    if (!wrap) break;
                    index %= buffer.Length;
                }
                buffer[index] += s * env * volume;
            }
        }

        private static int[] Triad(string root, bool minor)
        {
            int r = ParseNote(root);
            return new[] { r, r + (minor ? 3 : 4), r + 7 };
        }

        // ------------------------------------------------------------------ music

        /// <summary>Original up-tempo chase theme in D minor (16 bars, loops seamlessly).</summary>
        public static AudioClip CreateChaseMusic()
        {
            const float bpm = 152f;
            double stepSec = 60.0 / bpm / 4.0;
            const int bars = 16;
            var buffer = new float[(int)(bars * 16 * stepSec * SampleRate)];
            var rng = new System.Random(1224);

            string melody =
                "D5:2 F5:2 A5:3 G5:1 F5:2 E5:2 D5:4 " +
                "F5:2 D5:2 A#4:2 D5:2 F5:4 E5:2 D5:2 " +
                "E5:2 G5:2 C6:3 A#5:1 A5:2 G5:2 E5:4 " +
                "A5:4 G5:2 F5:2 E5:4 C#5:4 " +
                "D5:2 F5:2 A5:3 G5:1 F5:2 A5:2 D6:4 " +
                "C6:2 A#5:2 A5:2 G5:2 F5:4 D5:4 " +
                "G5:3 A5:1 A#5:2 A5:2 G5:2 F5:2 E5:4 " +
                "E5:2 F5:2 G5:2 A5:2 C#5:4 R:4 " +
                "A5:4 C6:4 A5:2 G5:2 F5:4 " +
                "G5:4 E5:4 C5:2 D5:2 E5:4 " +
                "F5:2 G5:2 A5:2 F5:2 D5:4 A4:4 " +
                "A#4:2 D5:2 F5:2 A#5:2 A5:4 F5:4 " +
                "G5:2 A#5:2 D6:4 C6:2 A#5:2 A5:4 " +
                "G5:2 E5:2 C5:2 E5:2 G5:4 C6:4 " +
                "A5:2 C#6:2 E6:4 D6:2 C#6:2 A5:4 " +
                "E5:2 G5:2 A5:2 C#6:2 E6:4 R:4";

            var chords = new[]
            {
                Triad("D3", true), Triad("A#2", false), Triad("C3", false), Triad("A2", false),
                Triad("D3", true), Triad("A#2", false), Triad("G2", true), Triad("A2", false),
                Triad("F3", false), Triad("C3", false), Triad("D3", true), Triad("A#2", false),
                Triad("G2", true), Triad("C3", false), Triad("A2", false), Triad("A2", false)
            };

            // Lead
            foreach (var n in ParseMelody(melody))
                RenderTone(buffer, n.Step * stepSec, n.Length * stepSec * 0.92, MidiToFreq(n.Midi), 0.22f, Wave.Square,
                    0.005f, 0.08f, 0.55f, 0.06f, 0.25f, 0.004f);

            for (int bar = 0; bar < bars; bar++)
            {
                int[] chord = chords[bar];
                double barStart = bar * 16 * stepSec;
                bool sectionB = bar >= 8;

                // Bass: driving octave eighths
                for (int e = 0; e < 8; e++)
                {
                    int midi = chord[0] - 12 + (e % 2 == 1 ? 12 : 0);
                    RenderTone(buffer, barStart + e * 2 * stepSec, stepSec * 1.7, MidiToFreq(midi), 0.32f, Wave.Triangle,
                        0.004f, 0.05f, 0.7f, 0.04f);
                }

                // Arpeggio pad (soft)
                for (int s = 0; s < 16; s++)
                {
                    int midi = chord[s % 3] + 12 + (s / 3 % 2 == 1 ? 12 : 0);
                    RenderTone(buffer, barStart + s * stepSec, stepSec * 0.8, MidiToFreq(midi), sectionB ? 0.06f : 0.045f, Wave.Sine,
                        0.003f, 0.05f, 0.4f, 0.05f);
                }

                // Drums
                for (int s = 0; s < 16; s++)
                {
                    double t = barStart + s * stepSec;
                    if (s == 0 || s == 8 || (s == 10 && bar % 2 == 1)) RenderKick(buffer, t, 0.55f);
                    if (s == 4 || s == 12) RenderNoiseHit(buffer, t, 0.16f, 0.32f, 190f, 0.75f, rng);
                    if (s % 2 == 0) RenderNoiseHit(buffer, t, 0.035f, 0.08f, 0f, 0.98f, rng);
                    if (sectionB && s % 2 == 0) RenderJingle(buffer, t + stepSec * 0.5, 0.12f, rng);
                    else if (!sectionB && s % 4 == 2) RenderJingle(buffer, t, 0.08f, rng);
                }
            }

            return ToClip("ChaseTheme", buffer, 0.8f);
        }

        /// <summary>Original calm music-box theme in D major for the main menu.</summary>
        public static AudioClip CreateMenuMusic()
        {
            const float bpm = 96f;
            double stepSec = 60.0 / bpm / 4.0;
            const int bars = 8;
            var buffer = new float[(int)(bars * 16 * stepSec * SampleRate)];
            var rng = new System.Random(2512);

            string melody =
                "F#5:4 A5:4 D6:4 A5:4 " +
                "B5:4 G5:4 D5:4 G5:4 " +
                "C#6:4 A5:4 E5:4 A5:4 " +
                "D6:6 C#6:2 A5:8 " +
                "B5:4 F#5:4 D5:4 F#5:4 " +
                "G5:4 B5:4 D6:4 B5:4 " +
                "A5:4 E6:4 C#6:4 A5:4 " +
                "D6:12 R:4";

            var chords = new[]
            {
                Triad("D3", false), Triad("G2", false), Triad("A2", false), Triad("D3", false),
                Triad("B2", true), Triad("G2", false), Triad("A2", false), Triad("D3", false)
            };

            foreach (var n in ParseMelody(melody))
                RenderBell(buffer, n.Step * stepSec, MidiToFreq(n.Midi), 0.3f, 0.55f);

            for (int bar = 0; bar < bars; bar++)
            {
                int[] chord = chords[bar];
                double barStart = bar * 16 * stepSec;
                RenderTone(buffer, barStart, 16 * stepSec * 0.95, MidiToFreq(chord[0] - 12), 0.22f, Wave.Sine, 0.05f, 0.4f, 0.6f, 0.3f);
                for (int s = 0; s < 16; s += 2)
                {
                    int midi = chord[(s / 2) % 3] + 12;
                    RenderBell(buffer, barStart + s * stepSec, MidiToFreq(midi), 0.07f, 0.35f);
                }
                for (int s = 0; s < 16; s += 4)
                    RenderJingle(buffer, barStart + s * stepSec + stepSec * 2, 0.05f, rng);
            }

            return ToClip("MenuTheme", buffer, 0.7f);
        }

        /// <summary>Lub-dub heartbeat loop used as the "Santa is close" danger layer.</summary>
        public static AudioClip CreateHeartbeatLoop()
        {
            var buffer = new float[(int)(0.75f * SampleRate)];
            RenderTone(buffer, 0.0, 0.06, 55f, 1f, Wave.Sine, 0.005f, 0.05f, 0.4f, 0.1f, wrap: false);
            RenderTone(buffer, 0.22, 0.05, 48f, 0.75f, Wave.Sine, 0.005f, 0.05f, 0.4f, 0.1f, wrap: false);
            return ToClip("Heartbeat", buffer, 0.9f);
        }

        // ------------------------------------------------------------------ sound effects

        public static AudioClip CreateSfx(SfxId id)
        {
            var rng = new System.Random((int)id * 97 + 11);
            float[] b;
            switch (id)
            {
                case SfxId.Jump:
                    b = Sweep(0.16f, 320f, 720f, Wave.Square, 0.3f);
                    break;
                case SfxId.Land:
                    b = new float[(int)(0.18f * SampleRate)];
                    RenderNoiseHit(b, 0, 0.16f, 0.8f, 90f, 0.4f, rng, false);
                    break;
                case SfxId.Bell:
                    b = new float[(int)(0.9f * SampleRate)];
                    RenderBell(b, 0.0, MidiToFreq(88), 0.6f, 0.22f, false);  // E6
                    RenderBell(b, 0.07, MidiToFreq(95), 0.5f, 0.3f, false);  // B6
                    RenderJingle(b, 0.0, 0.25f, rng, false);
                    break;
                case SfxId.Checkpoint:
                    b = new float[(int)(1.0f * SampleRate)];
                    RenderBell(b, 0.00, MidiToFreq(84), 0.5f, 0.25f, false);
                    RenderBell(b, 0.09, MidiToFreq(88), 0.5f, 0.25f, false);
                    RenderBell(b, 0.18, MidiToFreq(91), 0.5f, 0.25f, false);
                    RenderBell(b, 0.27, MidiToFreq(96), 0.6f, 0.35f, false);
                    break;
                case SfxId.Caught:
                    b = Sweep(0.7f, 440f, 110f, Wave.Square, 0.35f);
                    break;
                case SfxId.Win:
                    b = new float[(int)(2.2f * SampleRate)];
                    int[] fanfare = { 74, 78, 81, 86 };
                    for (int i = 0; i < fanfare.Length; i++)
                        RenderTone(b, i * 0.13, i == 3 ? 0.9 : 0.11, MidiToFreq(fanfare[i]), 0.3f, Wave.Square, 0.005f, 0.05f, 0.6f, 0.2f, 0.3f, 0.006f, false);
                    RenderTone(b, 0.39, 0.9, MidiToFreq(78), 0.18f, Wave.Triangle, 0.01f, 0.1f, 0.6f, 0.3f, wrap: false);
                    RenderTone(b, 0.39, 0.9, MidiToFreq(81), 0.18f, Wave.Triangle, 0.01f, 0.1f, 0.6f, 0.3f, wrap: false);
                    for (int i = 0; i < 10; i++) RenderJingle(b, 0.39 + i * 0.1, 0.2f, rng, false);
                    break;
                case SfxId.Click:
                    b = new float[(int)(0.08f * SampleRate)];
                    RenderTone(b, 0, 0.03, 950f, 0.5f, Wave.Sine, 0.002f, 0.02f, 0.3f, 0.03f, wrap: false);
                    break;
                case SfxId.Countdown:
                    b = new float[(int)(0.25f * SampleRate)];
                    RenderTone(b, 0, 0.12, 660f, 0.5f, Wave.Square, 0.004f, 0.03f, 0.6f, 0.06f, 0.5f, wrap: false);
                    break;
                case SfxId.Go:
                    b = new float[(int)(0.5f * SampleRate)];
                    RenderTone(b, 0, 0.3, 1320f, 0.5f, Wave.Square, 0.004f, 0.05f, 0.6f, 0.12f, 0.5f, wrap: false);
                    RenderJingle(b, 0, 0.3f, rng, false);
                    break;
                case SfxId.Stumble:
                    b = new float[(int)(0.45f * SampleRate)];
                    RenderNoiseHit(b, 0, 0.4f, 0.9f, 0f, 0.55f, rng, false);
                    break;
                case SfxId.Splash:
                    b = new float[(int)(1.0f * SampleRate)];
                    RenderNoiseHit(b, 0, 0.9f, 0.9f, 0f, 0.85f, rng, false);
                    float[] drop = Sweep(0.5f, 600f, 150f, Wave.Sine, 0.4f);
                    for (int i = 0; i < drop.Length && i < b.Length; i++) b[i] += drop[i];
                    break;
                case SfxId.SantaLaugh:
                    b = SantaLaugh();
                    break;
                case SfxId.SnowFall:
                    b = new float[(int)(0.6f * SampleRate)];
                    RenderNoiseHit(b, 0, 0.55f, 0.7f, 0f, 0.6f, rng, false);
                    break;
                case SfxId.Slide:
                    // Soft snow "shhh": long, bright noise with a slow decay.
                    b = new float[(int)(0.6f * SampleRate)];
                    RenderNoiseHit(b, 0, 0.75f, 0.55f, 0f, 0.92f, rng, false);
                    break;
                case SfxId.Steam:
                    b = new float[(int)(0.9f * SampleRate)];
                    RenderNoiseHit(b, 0, 1.1f, 0.6f, 0f, 0.97f, rng, false);
                    break;
                case SfxId.Throw:
                    b = Sweep(0.3f, 300f, 900f, Wave.Triangle, 0.25f);
                    break;
                case SfxId.Thud:
                    b = new float[(int)(0.35f * SampleRate)];
                    RenderNoiseHit(b, 0, 0.3f, 0.9f, 70f, 0.3f, rng, false);
                    RenderJingle(b, 0.02, 0.2f, rng, false);
                    break;
                case SfxId.Whip:
                {
                    // Candy-cane hook: a bright whoosh into a sharp crack.
                    b = Sweep(0.22f, 500f, 1700f, Wave.Triangle, 0.18f);
                    float[] crack = new float[b.Length];
                    RenderNoiseHit(crack, 0.1, 0.1f, 0.85f, 0f, 0.95f, rng, false);
                    for (int i = 0; i < b.Length; i++) b[i] += crack[i];
                    break;
                }
                default:
                    b = new float[256];
                    break;
            }
            return ToClip(id.ToString(), b, 0.9f);
        }

        private static float[] Sweep(float length, float fromHz, float toHz, Wave wave, float volume)
        {
            var b = new float[(int)(length * SampleRate)];
            double phase = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = (float)i / b.Length;
                float f = Mathf.Lerp(fromHz, toHz, t);
                phase += f / SampleRate;
                float env = Mathf.Min(1f, t * 40f) * (1f - t);
                b[i] = Osc(wave, phase, 0.5f) * env * volume;
            }
            return b;
        }

        /// <summary>Three low "HO" vocal-ish bursts (low-passed saw with pitch fall).</summary>
        private static float[] SantaLaugh()
        {
            var b = new float[(int)(1.0f * SampleRate)];
            for (int h = 0; h < 3; h++)
            {
                int start = (int)((h * 0.27f) * SampleRate);
                int len = (int)(0.22f * SampleRate);
                double phase = 0;
                float lp1 = 0f, lp2 = 0f;
                for (int i = 0; i < len && start + i < b.Length; i++)
                {
                    float t = (float)i / len;
                    float f = Mathf.Lerp(130f, 98f, t) - h * 6f;
                    phase += f / SampleRate;
                    float saw = (float)(2.0 * (phase - Math.Floor(phase)) - 1.0);
                    lp1 += (saw - lp1) * 0.09f;
                    lp2 += (lp1 - lp2) * 0.09f;
                    float env = Mathf.Sin(t * Mathf.PI);
                    b[start + i] += (lp2 * 1.6f + lp1 * 0.3f) * env;
                }
            }
            return b;
        }
    }
}
