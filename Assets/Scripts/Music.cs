using UnityEngine;

/// <summary>
/// Generates an ORIGINAL background music loop in an Ethiopian style (no audio file needed):
/// - Melody on a krar-like plucked string, using the Tizita minor scale (one of the Ethiopian "qenet" modes)
/// - Kebero-style drum in a 6/8 rhythm
/// - A soft low drone underneath
///
/// Want to use a real song instead? Put an audio file you have the rights to at
/// Assets/Resources/Music.mp3 (or .ogg / .wav). GameManager uses it automatically.
/// </summary>
public static class Music
{
    const int Rate = 44100;
    const float Eighth = 0.19f;        // length of one eighth note in seconds (smaller = faster)
    const int EighthsPerBar = 6;       // 6/8 time

    // Tizita minor on A: A B C E F (semitones above A). Index 0..10 is used in the melody below.
    static readonly int[] Scale = { 0, 2, 3, 7, 8, 12, 14, 15, 19, 20, 24 };

    // Melody, one string per bar, one character per eighth note.
    // '0'-'9' and 'a' (=10) are positions in Scale, '.' means "let the string ring".
    static readonly string[] Melody =
    {
        "5.67.6", "5..43.", "4.56.5", "4.....",
        "7.89.8", "7.65.6", "765543", "5.....",
        "3.45.4", "3.21.2", "3.4565", "4.....",
        "8.76.7", "8.9a.9", "876543", "5.....",
    };

    // Bass note for each bar (semitones relative to A2)
    static readonly int[] BassRoots = { 0, 0, 0, 0, -4, -4, -5, 0, 3, 3, -5, 0, -4, 3, -5, 0 };

    public static AudioClip Generate()
    {
        int bars = Melody.Length;
        int samplesPerEighth = Mathf.RoundToInt(Eighth * Rate);
        int total = bars * EighthsPerBar * samplesPerEighth;
        float seconds = total / (float)Rate;
        var mix = new float[total];
        var rng = new System.Random(2024);

        for (int bar = 0; bar < bars; bar++)
        {
            int barStart = bar * EighthsPerBar * samplesPerEighth;

            // --- Melody (krar) ---
            string line = Melody[bar];
            for (int e = 0; e < EighthsPerBar; e++)
            {
                char ch = line[e];
                if (ch == '.') continue;
                int idx = ch == 'a' ? 10 : ch - '0';
                float freq = 220f * Mathf.Pow(2f, Scale[idx] / 12f);
                AddPluck(mix, barStart + e * samplesPerEighth, freq, 0.32f, 0.996f, 1.1f, rng);
            }

            // --- Bass pluck on the two main beats of the bar ---
            float bassFreq = 110f * Mathf.Pow(2f, BassRoots[bar] / 12f);
            AddPluck(mix, barStart, bassFreq, 0.28f, 0.998f, 1.6f, rng);
            AddPluck(mix, barStart + 3 * samplesPerEighth, bassFreq, 0.18f, 0.998f, 1.2f, rng);

            // --- Kebero drum, 6/8 pattern:  DOUM . slap DOUM ghost slap ---
            AddDrumLow(mix, barStart, 0.55f);
            AddGhost(mix, barStart + 1 * samplesPerEighth, rng);
            AddSlap(mix, barStart + 2 * samplesPerEighth, 0.35f, rng);
            AddDrumLow(mix, barStart + 3 * samplesPerEighth, 0.4f);
            AddGhost(mix, barStart + 4 * samplesPerEighth, rng);
            AddSlap(mix, barStart + 5 * samplesPerEighth, 0.3f, rng);
        }

        // --- Soft drone (A + E). Frequencies are nudged so the loop has no click. ---
        float d1 = Mathf.Round(110f * seconds) / seconds;
        float d2 = Mathf.Round(164.8f * seconds) / seconds;
        float wobble = Mathf.Round(0.25f * seconds) / seconds;
        for (int i = 0; i < total; i++)
        {
            float t = i / (float)Rate;
            float amp = 0.035f * (0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * wobble * t));
            mix[i] += amp * (Mathf.Sin(2f * Mathf.PI * d1 * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * d2 * t));
        }

        // Normalise so it's loud but never clips
        float peak = 0.0001f;
        for (int i = 0; i < total; i++) peak = Mathf.Max(peak, Mathf.Abs(mix[i]));
        float gain = 0.85f / peak;
        for (int i = 0; i < total; i++) mix[i] *= gain;

        var clip = AudioClip.Create("EthiopianStyleLoop", total, 1, Rate, false);
        clip.SetData(mix, 0);
        return clip;
    }

    /// Plucked string (Karplus-Strong): a burst of noise that bounces around a short loop
    /// and slowly smooths out, which sounds a lot like a plucked krar string.
    static void AddPluck(float[] mix, int start, float freq, float amp, float decay, float seconds, System.Random rng)
    {
        int n = Mathf.Max(2, Mathf.RoundToInt(Rate / freq));
        var ring = new float[n];
        for (int i = 0; i < n; i++) ring[i] = (float)(rng.NextDouble() * 2.0 - 1.0);
        for (int i = 1; i < n; i++) ring[i] = (ring[i] + ring[i - 1]) * 0.5f; // softer attack

        int len = Mathf.RoundToInt(seconds * Rate);
        int fadeLen = Rate / 20;
        int total = mix.Length;
        int idx = 0;
        for (int i = 0; i < len; i++)
        {
            float s = ring[idx];
            int next = idx + 1 == n ? 0 : idx + 1;
            ring[idx] = decay * 0.5f * (s + ring[next]);
            idx = next;

            float fade = i > len - fadeLen ? (len - i) / (float)fadeLen : 1f;
            mix[(start + i) % total] += s * amp * fade; // wraps around so the loop is seamless
        }
    }

    /// Deep drum hit: a sine wave whose pitch drops quickly.
    static void AddDrumLow(float[] mix, int start, float amp)
    {
        int len = Mathf.RoundToInt(0.35f * Rate);
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float f = 55f + 75f * Mathf.Exp(-t * 30f);
            phase += 2f * Mathf.PI * f / Rate;
            mix[(start + i) % mix.Length] += Mathf.Sin(phase) * Mathf.Exp(-t * 9f) * amp;
        }
    }

    /// Sharp hand slap on the drum skin.
    static void AddSlap(float[] mix, int start, float amp, System.Random rng)
    {
        int len = Mathf.RoundToInt(0.12f * Rate);
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float s = noise * Mathf.Exp(-t * 45f) * 0.7f + Mathf.Sin(2f * Mathf.PI * 330f * t) * Mathf.Exp(-t * 25f) * 0.4f;
            mix[(start + i) % mix.Length] += s * amp;
        }
    }

    /// Very soft tap between the main hits.
    static void AddGhost(float[] mix, int start, System.Random rng)
    {
        int len = Mathf.RoundToInt(0.05f * Rate);
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            mix[(start + i) % mix.Length] += noise * Mathf.Exp(-t * 70f) * 0.08f;
        }
    }
}
