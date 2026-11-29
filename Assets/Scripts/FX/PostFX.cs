using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class PostFX : MonoBehaviour
{
    Volume volume;
    Bloom bloom;
    Vignette vignette;
    FilmGrain grain;
    ChromaticAberration ca;
    ColorAdjustments color;
    Tonemapping tonemapping;
    MotionBlur motionBlur;
    DepthOfField dof;

    float fear;
    float damage;
    float warp;

    public void Setup()
    {
        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
        profile.name = "HorrorProfile";

        bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 1.35f;
        bloom.intensity.value = 0.05f;
        bloom.scatter.value = 0.55f;
        bloom.highQualityFiltering.value = true;

        vignette = profile.Add<Vignette>(true);
        vignette.intensity.value = 0.28f;
        vignette.smoothness.value = 0.55f;
        vignette.color.value = new Color(0f, 0f, 0f);

        grain = profile.Add<FilmGrain>(true);
        grain.type.value = FilmGrainLookup.Medium2;
        grain.intensity.value = 0.35f;
        grain.response.value = 0.85f;

        ca = profile.Add<ChromaticAberration>(true);
        ca.intensity.value = 0.08f;

        color = profile.Add<ColorAdjustments>(true);
        color.postExposure.value = -0.55f;
        color.contrast.value = 12f;
        color.saturation.value = -22f;
        color.colorFilter.value = new Color(0.86f, 0.9f, 1f);

        tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.value = TonemappingMode.ACES;

        motionBlur = profile.Add<MotionBlur>(true);
        motionBlur.mode.value = MotionBlurMode.CameraOnly;
        motionBlur.quality.value = MotionBlurQuality.Low;
        motionBlur.intensity.value = 0f;
        motionBlur.active = false;

        dof = profile.Add<DepthOfField>(true);
        dof.mode.value = DepthOfFieldMode.Off;
        dof.gaussianStart.value = 6f;
        dof.gaussianEnd.value = 30f;
        dof.gaussianMaxRadius.value = 0.7f;
        dof.highQualitySampling.value = false;

        volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        volume.weight = 1f;
        volume.profile = profile;
    }

    public void SetFear(float value01)
    {
        fear = Mathf.Clamp01(value01);
    }

    public void FlashDamage(float amount)
    {
        damage = Mathf.Clamp01(damage + amount);
    }

    public void SetWarp(float amount)
    {
        warp = Mathf.Clamp01(amount);
    }

    void Update()
    {
        if (vignette == null) return;
        float dt = Time.unscaledDeltaTime;
        damage = Mathf.Max(0f, damage - dt * 1.1f);

        float pulse = Mathf.Sin(Time.time * Mathf.Lerp(2.2f, 5.5f, fear)) * 0.5f + 0.5f;
        vignette.intensity.value = Mathf.Lerp(0.26f, 0.66f, fear) + pulse * 0.06f * fear + damage * 0.35f;
        vignette.smoothness.value = Mathf.Lerp(0.5f, 0.82f, fear);

        grain.intensity.value = Mathf.Lerp(0.28f, 0.72f, fear) + damage * 0.2f;
        ca.intensity.value = Mathf.Lerp(0.06f, 0.45f, fear) + warp * 0.5f;

        color.saturation.value = Mathf.Lerp(-18f, -62f, fear);
        color.contrast.value = Mathf.Lerp(10f, 26f, fear);
        color.postExposure.value = Mathf.Lerp(-0.55f, -1.1f, fear) + damage * 0.25f;

        Color baseFilter = new Color(0.86f, 0.9f, 1f);
        color.colorFilter.value = Color.Lerp(baseFilter, new Color(1f, 0.32f, 0.28f), damage);

        bloom.intensity.value = Mathf.Lerp(0.35f, 0.7f, fear);
        motionBlur.intensity.value = Mathf.Lerp(0.1f, 0.4f, fear);
        
    }
}
