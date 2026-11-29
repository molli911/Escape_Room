using UnityEngine;

/// <summary>
/// Lightweight procedural SFX / ambient so the project has feedback without external audio assets.
/// </summary>
public static class GameAudio
{
    public static void PlayCoinJingle(Vector3 position)
    {
        PlayClipAtPoint(BuildCoinJingle(), position, 0.7f);
    }

    public static void PlayDoorUnlock(Vector3 position)
    {
        PlayClipAtPoint(BuildDoorUnlock(), position, 0.85f);
    }

    public static AudioSource EnsureForestAmbience(Transform parent)
    {
        var existing = GameObject.Find("ForestAmbience");
        if (existing != null)
            return existing.GetComponent<AudioSource>();

        var go = new GameObject("ForestAmbience");
        if (parent != null)
            go.transform.SetParent(parent, false);

        var source = go.AddComponent<AudioSource>();
        source.clip = BuildForestLoop();
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0.28f;
        source.playOnAwake = true;
        source.Play();
        return source;
    }

    static void PlayClipAtPoint(AudioClip clip, Vector3 position, float volume)
    {
        var go = new GameObject("OneShotAudio");
        go.transform.position = position;
        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.spatialBlend = 0.35f;
        source.volume = volume;
        source.Play();
        Object.Destroy(go, clip.length + 0.1f);
    }

    static AudioClip BuildCoinJingle()
    {
        const int sampleRate = 44100;
        const float length = 0.28f;
        var samples = new float[Mathf.CeilToInt(sampleRate * length)];
        float[] freqs = { 988f, 1319f, 1568f };

        for (int i = 0; i < samples.Length; i++)
        {
            var t = i / (float)sampleRate;
            var env = Mathf.Exp(-t * 8f);
            float sample = 0f;
            for (int n = 0; n < freqs.Length; n++)
            {
                var localT = t - n * 0.05f;
                if (localT < 0f)
                    continue;
                sample += Mathf.Sin(2f * Mathf.PI * freqs[n] * localT) * Mathf.Exp(-localT * 10f);
            }

            samples[i] = sample * env * 0.28f;
        }

        var clip = AudioClip.Create("CoinJingle", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    static AudioClip BuildDoorUnlock()
    {
        const int sampleRate = 44100;
        const float length = 0.75f;
        var samples = new float[Mathf.CeilToInt(sampleRate * length)];

        for (int i = 0; i < samples.Length; i++)
        {
            var t = i / (float)sampleRate;
            var click = t < 0.05f ? Mathf.Sin(2f * Mathf.PI * 180f * t) * Mathf.Exp(-t * 40f) : 0f;
            var wood = Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 3.5f) * 0.55f;
            var creak = Mathf.Sin(2f * Mathf.PI * (140f + t * 40f) * t) * Mathf.Exp(-(t - 0.12f) * 4f) * (t > 0.1f ? 0.4f : 0f);
            samples[i] = (click + wood + creak) * 0.5f;
        }

        var clip = AudioClip.Create("DoorUnlock", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    static AudioClip BuildForestLoop()
    {
        const int sampleRate = 22050;
        const float length = 6f;
        var samples = new float[Mathf.CeilToInt(sampleRate * length)];
        var rand = new System.Random(17);

        for (int i = 0; i < samples.Length; i++)
        {
            var t = i / (float)sampleRate;
            // Soft wind noise bed
            var wind = ((float)rand.NextDouble() * 2f - 1f) * 0.04f;
            wind += Mathf.Sin(2f * Mathf.PI * 0.15f * t) * 0.01f;

            // Sparse bird-like chirps
            float birds = 0f;
            birds += Chirp(t, 0.6f, 2400f, 0.18f);
            birds += Chirp(t, 1.8f, 2800f, 0.12f);
            birds += Chirp(t, 3.1f, 2100f, 0.16f);
            birds += Chirp(t, 4.4f, 3100f, 0.1f);
            birds += Chirp(t, 5.2f, 2600f, 0.14f);

            samples[i] = wind + birds * 0.22f;
        }

        var clip = AudioClip.Create("ForestLoop", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    static float Chirp(float t, float start, float freq, float dur)
    {
        var local = t - start;
        if (local < 0f || local > dur)
            return 0f;

        var env = Mathf.Sin((local / dur) * Mathf.PI);
        var sweep = freq + local * 700f;
        return Mathf.Sin(2f * Mathf.PI * sweep * local) * env;
    }
}
