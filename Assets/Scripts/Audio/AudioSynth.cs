using UnityEngine;

public static class AudioSynth
{
    const int SR = 22050;

    static AudioClip Make(string name, float[] data, bool loopCrossfade = false)
    {
        if (loopCrossfade)
        {
            int fade = Mathf.Min(SR / 12, data.Length / 4);
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                data[i] = data[i] * t + data[data.Length - fade + i] * (1f - t);
            }
            float[] trimmed = new float[data.Length - fade];
            System.Array.Copy(data, trimmed, trimmed.Length);
            data = trimmed;
        }
        AudioClip clip = AudioClip.Create(name, data.Length, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float[] Buffer(float seconds)
    {
        return new float[Mathf.CeilToInt(seconds * SR)];
    }

    static void LowPass(float[] d, float cutoff)
    {
        float a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / SR);
        float y = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            y += a * (d[i] - y);
            d[i] = y;
        }
    }

    static void HighPass(float[] d, float cutoff)
    {
        float a = Mathf.Exp(-2f * Mathf.PI * cutoff / SR);
        float prevIn = d[0], prevOut = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float x = d[i];
            prevOut = a * (prevOut + x - prevIn);
            prevIn = x;
            d[i] = prevOut;
        }
    }

    static void Normalize(float[] d, float peak)
    {
        float max = 0.0001f;
        for (int i = 0; i < d.Length; i++) max = Mathf.Max(max, Mathf.Abs(d[i]));
        float g = peak / max;
        for (int i = 0; i < d.Length; i++) d[i] *= g;
    }

    static void Fade(float[] d, float seconds)
    {
        int n = Mathf.Min(d.Length / 2, Mathf.CeilToInt(seconds * SR));
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            d[i] *= t;
            d[d.Length - 1 - i] *= t;
        }
    }

    public static AudioClip Footstep()
    {
        float[] d = Buffer(0.22f);
        System.Random rng = new System.Random(4242);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Exp(-t * 34f);
            d[i] = ((float)rng.NextDouble() * 2f - 1f) * env;
            d[i] += Mathf.Sin(2f * Mathf.PI * 62f * t) * env * 0.7f;
        }
        LowPass(d, 900f);
        HighPass(d, 70f);
        Normalize(d, 0.85f);
        Fade(d, 0.02f);
        return Make("Footstep", d);
    }

    public static AudioClip Growl()
    {
        float[] d = Buffer(2f);
        System.Random rng = new System.Random(99);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float lfo = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 3f * t);
            float s = Mathf.Sin(2f * Mathf.PI * 47f * t) * 0.5f
                    + Mathf.Sin(2f * Mathf.PI * 52.5f * t) * 0.35f
                    + Mathf.Sin(2f * Mathf.PI * 94f * t) * 0.12f;
            d[i] = (s + ((float)rng.NextDouble() * 2f - 1f) * 0.45f) * lfo;
        }
        LowPass(d, 620f);
        HighPass(d, 40f);
        Normalize(d, 0.8f);
        return Make("Growl", d, true);
    }

    public static AudioClip Drone()
    {
        float[] d = Buffer(10f);
        System.Random rng = new System.Random(7);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float swell = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 0.1f * t);
            float s = Mathf.Sin(2f * Mathf.PI * 31f * t) * 0.45f
                    + Mathf.Sin(2f * Mathf.PI * 46.5f * t) * 0.22f
                    + Mathf.Sin(2f * Mathf.PI * 93f * t) * 0.08f;
            d[i] = (s + ((float)rng.NextDouble() * 2f - 1f) * 0.25f) * swell;
        }
        LowPass(d, 420f);
        Normalize(d, 0.55f);
        return Make("Drone", d, true);
    }

    public static AudioClip Heartbeat()
    {
        float[] d = Buffer(1.0f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float a = Mathf.Exp(-Mathf.Pow((t - 0.06f) * 26f, 2f)) * 0.9f;
            float b = Mathf.Exp(-Mathf.Pow((t - 0.30f) * 22f, 2f)) * 0.6f;
            d[i] = Mathf.Sin(2f * Mathf.PI * 48f * t) * (a + b);
            d[i] += Mathf.Sin(2f * Mathf.PI * 26f * t) * a * 0.5f;
        }
        Normalize(d, 0.9f);
        Fade(d, 0.03f);
        return Make("Heartbeat", d);
    }

    public static AudioClip Whisper()
    {
        float[] d = Buffer(3.2f);
        System.Random rng = new System.Random(1234);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float syll = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 3.2f * t));
            syll *= 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 0.7f * t);
            d[i] = ((float)rng.NextDouble() * 2f - 1f) * syll;
        }
        LowPass(d, 3200f);
        HighPass(d, 700f);
        Normalize(d, 0.5f);
        Fade(d, 0.4f);
        return Make("Whisper", d);
    }

    public static AudioClip Stinger()
    {
        float[] d = Buffer(2.4f);
        System.Random rng = new System.Random(555);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Exp(-t * 2.2f);
            float cluster = Mathf.Sin(2f * Mathf.PI * 220f * t)
                          + Mathf.Sin(2f * Mathf.PI * 233f * t) * 0.8f
                          + Mathf.Sin(2f * Mathf.PI * 311f * t) * 0.6f
                          + Mathf.Sin(2f * Mathf.PI * 466f * t) * 0.4f;
            float hit = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 22f);
            d[i] = (cluster * 0.25f + hit) * env;
        }
        LowPass(d, 5200f);
        Normalize(d, 0.95f);
        Fade(d, 0.03f);
        return Make("Stinger", d);
    }

    public static AudioClip Breathing()
    {
        float[] d = Buffer(5f);
        System.Random rng = new System.Random(31);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float inhale = Mathf.Clamp01(Mathf.Sin(2f * Mathf.PI * 0.2f * t));
            d[i] = ((float)rng.NextDouble() * 2f - 1f) * inhale * inhale;
        }
        LowPass(d, 1400f);
        HighPass(d, 250f);
        Normalize(d, 0.45f);
        return Make("Breathing", d, true);
    }

    public static AudioClip Click()
    {
        float[] d = Buffer(0.09f);
        System.Random rng = new System.Random(2);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            d[i] = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 160f);
        }
        HighPass(d, 1200f);
        Normalize(d, 0.7f);
        return Make("Click", d);
    }

    public static AudioClip Paper()
    {
        float[] d = Buffer(0.55f);
        System.Random rng = new System.Random(88);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Sin(Mathf.Clamp01(t / 0.55f) * Mathf.PI);
            d[i] = ((float)rng.NextDouble() * 2f - 1f) * env;
        }
        HighPass(d, 1800f);
        Normalize(d, 0.4f);
        return Make("Paper", d);
    }

    public static AudioClip Pickup()
    {
        float[] d = Buffer(0.5f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Exp(-t * 7f);
            d[i] = (Mathf.Sin(2f * Mathf.PI * 660f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 990f * t) * 0.3f) * env;
        }
        Normalize(d, 0.55f);
        return Make("Pickup", d);
    }

    public static AudioClip DoorCreak()
    {
        float[] d = Buffer(2.0f);
        System.Random rng = new System.Random(66);
        float phase = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float freq = Mathf.Lerp(180f, 95f, t / 2f) * (1f + 0.03f * Mathf.Sin(2f * Mathf.PI * 7f * t));
            phase += 2f * Mathf.PI * freq / SR;
            float env = Mathf.Sin(Mathf.Clamp01(t / 2f) * Mathf.PI);
            d[i] = (Mathf.Sin(phase) * 0.4f + ((float)rng.NextDouble() * 2f - 1f) * 0.5f) * env;
        }
        LowPass(d, 2200f);
        HighPass(d, 120f);
        Normalize(d, 0.7f);
        return Make("DoorCreak", d);
    }

    public static AudioClip PowerOn()
    {
        float[] d = Buffer(2.4f);
        System.Random rng = new System.Random(19);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float clunk = Mathf.Exp(-t * 18f);
            float hum = Mathf.Clamp01(t / 0.6f) * (0.35f + 0.1f * Mathf.Sin(2f * Mathf.PI * 100f * t));
            d[i] = Mathf.Sin(2f * Mathf.PI * 50f * t) * hum * 0.5f
                 + ((float)rng.NextDouble() * 2f - 1f) * clunk
                 + Mathf.Sin(2f * Mathf.PI * 140f * t) * clunk * 0.4f;
        }
        LowPass(d, 1800f);
        Normalize(d, 0.8f);
        Fade(d, 0.05f);
        return Make("PowerOn", d);
    }
}
