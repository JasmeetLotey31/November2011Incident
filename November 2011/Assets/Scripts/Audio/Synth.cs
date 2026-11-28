using UnityEngine;

/// <summary>Tiny sounds made in code (menu blips, the alarm's low whoop, a drone, a heartbeat), each built once.</summary>
public static class Synth
{
    const int Rate = 22050;
    static AudioClip blipMove, blipOk, whoop, drone, heart;

    public static AudioClip BlipMove => blipMove != null ? blipMove : blipMove = Square("Blip Move", 660f, 660f, .05f);
    public static AudioClip BlipOk => blipOk != null ? blipOk : blipOk = Square("Blip Ok", 520f, 1040f, .11f);

    /// <summary>A short square-wave beep sliding from one pitch to another, like an old console menu.</summary>
    static AudioClip Square(string name, float from, float to, float seconds)
    {
        int n = Mathf.CeilToInt(Rate * seconds);
        var data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)n;
            phase += Mathf.Lerp(from, to, k) / Rate;
            data[i] = (phase % 1f < .5f ? .25f : -.25f) * (1f - k);
        }
        return Make(name, data);
    }

    /// <summary>The alarm heard through a bulkhead: one slow rising swell.</summary>
    public static AudioClip Whoop
    {
        get
        {
            if (whoop != null) return whoop;
            int n = Rate * 12 / 10;
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                phase += Mathf.Lerp(300f, 470f, k * k) / Rate;
                float env = Mathf.Sin(k * Mathf.PI);
                data[i] = (Mathf.Sin(phase * 2f * Mathf.PI) + .3f * Mathf.Sin(phase * 4f * Mathf.PI)) * .3f * env * env;
            }
            return whoop = Make("Alarm Whoop", data);
        }
    }

    /// <summary>A low engine-room drone (no sub-bass: that rattles headphones) that loops cleanly (whole numbers of cycles in 6 seconds).</summary>
    public static AudioClip Drone
    {
        get
        {
            if (drone != null) return drone;
            int n = Rate * 6;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float swell = .75f + .25f * Mathf.Sin(t * 2f * Mathf.PI * .5f);
                float slow = .8f + .2f * Mathf.Sin(t * 2f * Mathf.PI / 6f);
                data[i] = (Mathf.Sin(t * 2f * Mathf.PI * 82f) * .3f
                           + Mathf.Sin(t * 2f * Mathf.PI * 123f) * .22f * swell
                           + Mathf.Sin(t * 2f * Mathf.PI * 164.5f) * .1f) * .5f * slow;
            }
            return drone = Make("Deck Drone", data);
        }
    }

    /// <summary>Two dull thumps.</summary>
    public static AudioClip Heartbeat
    {
        get
        {
            if (heart != null) return heart;
            int n = Rate * 6 / 10;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                data[i] = Thump(t) + Thump(t - .26f) * .7f;
            }
            return heart = Make("Heartbeat", data);
        }
    }

    static float Thump(float t) => t < 0f ? 0f : Mathf.Sin(t * 2f * Mathf.PI * 70f) * Mathf.Exp(-t * 22f) * .6f;

    static AudioClip Make(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { blipMove = blipOk = whoop = drone = heart = null; }
}
