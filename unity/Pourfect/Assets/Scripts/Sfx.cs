using UnityEngine;

// Procedural sound effects (no audio files needed).
public static class Sfx
{
    const int Rate = 44100;

    public static AudioClip Tone(float freq, float dur, float vol = 0.25f, float slide = 0f)
    {
        int n = (int)(Rate * dur);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            phase += 2f * Mathf.PI * (freq + slide * t) / Rate;
            float env = Mathf.Exp(-5f * t / dur) * Mathf.Min(1f, i / 200f);
            d[i] = Mathf.Sin(phase) * env * vol;
        }
        var c = AudioClip.Create("tone", n, 1, Rate, false);
        c.SetData(d, 0);
        return c;
    }

    public static AudioClip Arpeggio(float[] freqs, float noteDur, float vol = 0.22f)
    {
        int per = (int)(Rate * noteDur);
        int n = per * freqs.Length + per;
        var d = new float[n];
        for (int k = 0; k < freqs.Length; k++)
        {
            float phase = 0f;
            for (int i = 0; i < per * 2 && k * per + i < n; i++)
            {
                float t = i / (float)Rate;
                phase += 2f * Mathf.PI * freqs[k] / Rate;
                float env = Mathf.Exp(-6f * t / (noteDur * 2f)) * Mathf.Min(1f, i / 200f);
                d[k * per + i] += Mathf.Sin(phase) * env * vol;
            }
        }
        var c = AudioClip.Create("arp", n, 1, Rate, false);
        c.SetData(d, 0);
        return c;
    }
}
