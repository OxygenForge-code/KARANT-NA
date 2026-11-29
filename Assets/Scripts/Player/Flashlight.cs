using UnityEngine;

public class Flashlight : MonoBehaviour
{
    public Light Spot;
    public bool IsOn { get; private set; }

    PlayerStats stats;
    float flickerTimer;
    float baseIntensity = 380f;
    float targetIntensity;
    float swaySeed;

    public static Flashlight Create(Transform parent, PlayerStats stats)
    {
        GameObject go = new GameObject("Flashlight");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0.16f, -0.12f, 0.1f);

        Light l = go.AddComponent<Light>();
        l.type = LightType.Spot;
        l.range = 35f;
        l.spotAngle = 62f;
        l.innerSpotAngle = 34f;
        l.intensity = 0f;
        l.color = new Color(0.92f, 0.94f, 1f);
        l.shadows = LightShadows.Soft;
        l.shadowStrength = 0.92f;
        l.shadowBias = 0.03f;
        l.shadowNormalBias = 0.35f;
        l.cookie = PropBuilder.CookieTexture();
        l.renderMode = LightRenderMode.ForcePixel;

        Flashlight f = go.AddComponent<Flashlight>();
        f.Spot = l;
        f.stats = stats;
        f.swaySeed = Random.value * 10f;
        f.IsOn = true;
        l.intensity = 380f;
        return f;
    }

    public void Toggle()
    {
        if (!IsOn && stats.Battery <= 0.5f)
        {
            AudioDirector.I.PlayClick();
            GameManager.I.UI.ShowSubtitle("Pil bitti.", 2f);
            return;
        }
        IsOn = !IsOn;
        AudioDirector.I.PlayClick();
    }

    public void ForceOff()
    {
        IsOn = false;
    }

    void Update()
    {
        if (stats == null) return;

        if (IsOn)
        {
            stats.DrainBattery(1.25f * Time.deltaTime);
            if (stats.Battery <= 0f)
            {
                IsOn = false;
                AudioDirector.I.PlayClick();
                GameManager.I.UI.ShowSubtitle("El feneri söndü.", 2.5f);
            }
        }

        targetIntensity = IsOn ? baseIntensity : 0f;

        if (IsOn && stats.Battery < 25f)
        {
            flickerTimer -= Time.deltaTime;
            if (flickerTimer <= 0f)
            {
                flickerTimer = Random.Range(0.05f, 0.5f);
                targetIntensity *= Random.value < 0.35f ? 0.15f : 1f;
            }
        }

        Spot.intensity = Mathf.Lerp(Spot.intensity, targetIntensity, Time.deltaTime * 16f);

        // hand sway: subtle lag and drift, stronger with fear
        float fear = stats.Fear * 0.0004f;
        float t = Time.time + swaySeed;
        Quaternion sway = Quaternion.Euler(
            Mathf.Sin(t * 1.3f) * (0.6f + fear * 6f),
            Mathf.Sin(t * 0.9f) * (0.8f + fear * 8f),
            Mathf.Sin(t * 1.7f) * 0.5f);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, sway, Time.deltaTime * 6f);
    }
}
