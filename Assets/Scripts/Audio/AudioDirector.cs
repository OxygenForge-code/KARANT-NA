using UnityEngine;

public class AudioDirector : MonoBehaviour
{
    public static AudioDirector I;

    AudioSource ambience;
    AudioSource heartbeat;
    AudioSource breathing;
    AudioSource ui;
    AudioSource[] pool;
    int poolIndex;

    AudioClip footstep;
    AudioClip whisper;
    AudioClip stinger;
    AudioClip click;
    AudioClip paper;
    AudioClip pickup;
    AudioClip creak;
    AudioClip powerOn;

    float whisperTimer = 12f;
    float fear;

    public static AudioDirector Create()
    {
        GameObject go = new GameObject("AudioDirector");
        AudioDirector a = go.AddComponent<AudioDirector>();
        a.Init();
        return a;
    }

    void Init()
    {
        I = this;
        footstep = AudioSynth.Footstep();
        whisper = AudioSynth.Whisper();
        stinger = AudioSynth.Stinger();
        click = AudioSynth.Click();
        paper = AudioSynth.Paper();
        pickup = AudioSynth.Pickup();
        creak = AudioSynth.DoorCreak();
        powerOn = AudioSynth.PowerOn();

        ambience = MakeSource("Ambience", AudioSynth.Drone(), true, 0f, 0.5f);
        heartbeat = MakeSource("Heartbeat", AudioSynth.Heartbeat(), true, 0f, 0.5f);
        breathing = MakeSource("Breathing", AudioSynth.Breathing(), true, 0f, 0.4f);
        ui = MakeSource("UI", null, false, 0f, 0.8f);

        pool = new AudioSource[10];
        for (int i = 0; i < pool.Length; i++)
        {
            AudioSource s = MakeSource("SFX" + i, null, false, 0f, 1f);
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.5f;
            s.maxDistance = 28f;
            pool[i] = s;
        }

        ambience.volume = 0.42f;
        ambience.Play();
    }

    AudioSource MakeSource(string name, AudioClip clip, bool loop, float volume, float spatial)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        AudioSource s = go.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = loop;
        s.volume = volume;
        s.spatialBlend = spatial;
        s.playOnAwake = false;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 2f;
        s.maxDistance = 25f;
        return s;
    }

    AudioSource Next()
    {
        AudioSource s = pool[poolIndex];
        poolIndex = (poolIndex + 1) % pool.Length;
        return s;
    }

    public void SetFear(float value)
    {
        fear = Mathf.Clamp01(value / 100f);
        if (!heartbeat.isPlaying && fear > 0.15f) heartbeat.Play();
        if (!breathing.isPlaying && fear > 0.35f) breathing.Play();
        heartbeat.volume = Mathf.Lerp(0f, 0.55f, Mathf.Clamp01((fear - 0.1f) / 0.9f));
        heartbeat.pitch = 0.85f + fear * 0.55f;
        breathing.volume = Mathf.Lerp(0f, 0.35f, Mathf.Clamp01((fear - 0.3f) / 0.7f));
        ambience.volume = Mathf.Lerp(0.38f, 0.55f, fear);
    }

    public void PlayFootstep(Vector3 pos, float volume, bool sprint)
    {
        AudioSource s = Next();
        s.transform.position = pos;
        s.pitch = Random.Range(0.85f, 1.15f) * (sprint ? 1.1f : 1f);
        s.PlayOneShot(footstep, volume * 0.55f);
    }

    public void PlayStinger(float intensity)
    {
        AudioSource s = Next();
        s.transform.position = GameManager.I != null && GameManager.I.Player != null
            ? GameManager.I.Player.transform.position : transform.position;
        s.pitch = Random.Range(0.92f, 1.08f);
        s.PlayOneShot(stinger, 0.55f * intensity);
    }

    public void PlayClick()
    {
        ui.PlayOneShot(click, 0.6f);
    }

    public void PlayPaper()
    {
        ui.PlayOneShot(paper, 0.5f);
    }

    public void PlayPickup()
    {
        ui.PlayOneShot(pickup, 0.5f);
    }

    public void PlayDoorCreak()
    {
        AudioSource s = Next();
        s.transform.position = GameManager.I.Player.transform.position;
        s.PlayOneShot(creak, 0.7f);
    }

    public void PlayPowerOn()
    {
        ui.PlayOneShot(powerOn, 0.8f);
    }

    void Update()
    {
        if (GameManager.I == null || GameManager.I.Current != GameManager.GameState.Playing) return;

        whisperTimer -= Time.deltaTime;
        if (whisperTimer <= 0f)
        {
            whisperTimer = Mathf.Lerp(22f, 6f, fear) + Random.Range(0f, 6f);
            if (fear > 0.12f && GameManager.I.Player != null)
            {
                AudioSource s = Next();
                s.transform.position = GameManager.I.Player.transform.position
                                       + new Vector3(Random.Range(-3f, 3f), Random.Range(-0.5f, 1.5f), Random.Range(-3f, 3f));
                s.pitch = Random.Range(0.8f, 1.2f);
                s.PlayOneShot(whisper, Mathf.Lerp(0.15f, 0.6f, fear));
            }
        }
    }
}
