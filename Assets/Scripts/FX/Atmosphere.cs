using UnityEngine;

public class Flicker : MonoBehaviour
{
    Light light;
    float minIntensity;
    float maxIntensity;
    float timer;
    float burstTimer;
    bool bursting;

    public void Setup(Light target, float min, float max)
    {
        light = target;
        minIntensity = min;
        maxIntensity = max;
    }

    public void TriggerBurst()
    {
        bursting = true;
        burstTimer = Random.Range(0.4f, 1.6f);
    }

    void Update()
    {
        if (light == null) return;
        timer -= Time.deltaTime;

        if (bursting)
        {
            burstTimer -= Time.deltaTime;
            if (burstTimer <= 0f) bursting = false;
            if (timer <= 0f)
            {
                timer = Random.Range(0.02f, 0.09f);
                light.enabled = Random.value > 0.35f;
            }
            return;
        }

        light.enabled = true;
        if (timer <= 0f)
        {
            timer = Random.Range(0.5f, 4.5f);
            light.intensity = Random.value < 0.25f ? minIntensity : Random.Range(minIntensity, maxIntensity);
        }
    }
}

public class Atmosphere : MonoBehaviour
{
    ParticleSystem dust;
    float cullTimer;
    float surgeTimer = 40f;

    public static Atmosphere Create()
    {
        GameObject go = new GameObject("Atmosphere");
        Atmosphere a = go.AddComponent<Atmosphere>();
        a.Init();
        return a;
    }

    void Init()
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.fogColor = new Color(0.012f, 0.014f, 0.017f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.055f, 0.058f, 0.07f);
        RenderSettings.skybox = null;
        RenderSettings.reflectionIntensity = 0.15f;

        dust = CreateDust();
    }

    ParticleSystem CreateDust()
    {
        GameObject go = new GameObject("Dust");
        go.transform.SetParent(transform, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 14f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.045f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.78f, 0.8f, 0.05f), new Color(0.9f, 0.9f, 0.85f, 0.12f));
        main.maxParticles = 120;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 7f;

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(14f, 3f, 14f);

        ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        vel.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.01f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.material = ParticleMaterial();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;

        ps.Play();
        return ps;
    }

    Material ParticleMaterial()
    {
        Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        Color[] px = new Color[64 * 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float u = (x + 0.5f) / 64f * 2f - 1f;
                float v = (y + 0.5f) / 64f * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                px[y * 64 + x] = new Color(1f, 1f, 1f, a * a);
            }
        tex.SetPixels(px);
        tex.Apply();
        return Mat.Transparent(tex, new Color(1f, 1f, 1f, 1f), true);
    }

    void Update()
    {
        if (GameManager.I == null) return;
        PlayerController player = GameManager.I.Player;
        if (player == null) return;

        if (dust != null)
        {
            dust.transform.position = player.transform.position + Vector3.up * 1.2f;
        }

        cullTimer -= Time.deltaTime;
        if (cullTimer <= 0f)
        {
            cullTimer = 0.4f;
            CullLights(player.transform.position);
        }

        surgeTimer -= Time.deltaTime;
        if (surgeTimer <= 0f)
        {
            surgeTimer = Random.Range(35f, 80f);
            PowerSurge();
        }
    }

    void CullLights(Vector3 playerPos)
    {
        var lights = GameManager.I.Level.Lights;
        int shadowBudget = 3;
        for (int i = 0; i < lights.Count; i++)
        {
            Light l = lights[i];
            if (l == null) continue;
            float d = (l.transform.position - playerPos).sqrMagnitude;
            bool near = d < 34f * 34f;
            l.enabled = near;
            if (near && shadowBudget > 0 && l.intensity > 0.5f)
            {
                l.shadows = LightShadows.Soft;
                shadowBudget--;
            }
            else
            {
                l.shadows = LightShadows.None;
            }
        }
    }

    void PowerSurge()
    {
        Flicker[] flickers = Object.FindObjectsByType<Flicker>(FindObjectsSortMode.None);
        for (int i = 0; i < flickers.Length; i++) flickers[i].TriggerBurst();
        if (GameManager.I.UI != null) GameManager.I.UI.FlickerHud();
    }
}
