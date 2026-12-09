using UnityEngine;

/// <summary>
/// Sound effects generated from math (no audio files needed).
/// Later you can swap these for real sounds: drag .wav files into the project and use
/// public AudioClip fields instead.
/// </summary>
public static class Sfx
{
    const int SampleRate = 44100;

    static AudioSource source;
    public static bool Enabled = true;

    public static AudioClip Coin, Crash, NearMiss, Click, NewBest;

    public static void Init(GameObject host)
    {
        source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // plain 2D sound, same volume everywhere
        source.volume = 1f;

        // Coin: two quick high notes ("bling")
        Coin = Make("Coin", 0.15f, (t, d) =>
        {
            float f = t < 0.05f ? 988f : 1319f;
            return Sine(f, t) * (1f - t / d) * 0.6f;
        });

        // Click: very short soft blip
        Click = Make("Click", 0.04f, (t, d) => Sine(600f, t) * (1f - t / d) * 0.45f);

        // Near miss: rising "whoosh" from 300 Hz to 1200 Hz
        NearMiss = Make("NearMiss", 0.18f, (t, d) =>
        {
            float phase = 2f * Mathf.PI * (300f * t + 450f * t * t / d);
            return Mathf.Sin(phase) * (1f - t / d) * 0.5f;
        });

        // Crash: noise burst + low thump
        var rng = new System.Random(7);
        Crash = Make("Crash", 0.5f, (t, d) =>
        {
            float env = Mathf.Pow(1f - t / d, 2f);
            float noise = (float)rng.NextDouble() * 2f - 1f;
            return (noise * 0.5f + Sine(70f, t) * 0.5f) * env * 0.9f;
        });

        // New best: happy 4-note arpeggio (C E G C)
        float[] notes = { 523f, 659f, 784f, 1047f };
        NewBest = Make("NewBest", 0.44f, (t, d) =>
        {
            int i = Mathf.Min((int)(t / 0.11f), notes.Length - 1);
            float local = t - i * 0.11f;
            return Sine(notes[i], t) * (1f - local / 0.11f) * 0.55f;
        });
    }

    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (Enabled && source != null && clip != null) source.PlayOneShot(clip, volume);
    }

    static float Sine(float freq, float t) => Mathf.Sin(2f * Mathf.PI * freq * t);

    /// Builds an AudioClip by calling wave(time, duration) for every sample.
    static AudioClip Make(string name, float duration, System.Func<float, float, float> wave)
    {
        int count = Mathf.CeilToInt(SampleRate * duration);
        var data = new float[count];
        for (int i = 0; i < count; i++)
            data[i] = wave(i / (float)SampleRate, duration);

        var clip = AudioClip.Create(name, count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
