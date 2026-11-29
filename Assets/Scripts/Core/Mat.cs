using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class Mat
{
    static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
    static Material baseLit;
    static Material baseUnlit;

    static Material BaseLit
    {
        get
        {
            if (baseLit == null)
            {
                baseLit = Resources.Load<Material>("Materials/BaseLit");
                if (baseLit == null) baseLit = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            }
            return baseLit;
        }
    }

    static Material BaseUnlit
    {
        get
        {
            if (baseUnlit == null)
            {
                baseUnlit = Resources.Load<Material>("Materials/BaseUnlit");
                if (baseUnlit == null) baseUnlit = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            }
            return baseUnlit;
        }
    }

    static string Key(string tex, Color c, float tiling, float smoothness, float metallic, float emission)
    {
        return tex + "|" + ColorUtility.ToHtmlStringRGBA(c) + "|" + tiling + "|" + smoothness + "|" + metallic + "|" + emission;
    }

    public static Material Lit(string tex, Color tint, float tiling = 1f, float smoothness = 0.3f, float metallic = 0f, float emission = 0f)
    {
        string key = Key(tex, tint, tiling, smoothness, metallic, emission);
        if (Cache.TryGetValue(key, out Material cached)) return cached;

        Material m = new Material(BaseLit);
        Texture2D color = Resources.Load<Texture2D>("Textures/" + tex + "_Color");
        if (color != null) m.SetTexture("_BaseMap", color);

        Texture2D normal = Resources.Load<Texture2D>("Textures/" + tex + "_Normal");
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", 1f);
        }

        Texture2D gloss = Resources.Load<Texture2D>("Textures/" + tex + "_MetallicGloss");
        if (gloss != null)
        {
            m.SetTexture("_MetallicGlossMap", gloss);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 1f);
        }
        else
        {
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
        }

        m.SetColor("_BaseColor", tint);
        m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", tint * emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        Cache[key] = m;
        return m;
    }

    public static Material Flat(Color color, float smoothness = 0.25f, float metallic = 0f)
    {
        string key = "flat|" + ColorUtility.ToHtmlStringRGBA(color) + smoothness + metallic;
        if (Cache.TryGetValue(key, out Material cached)) return cached;

        Material m = new Material(BaseLit);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_Metallic", metallic);
        Cache[key] = m;
        return m;
    }

    public static Material Glow(Color color, float intensity = 3f)
    {
        Material m = new Material(BaseLit);
        m.SetColor("_BaseColor", color);
        m.SetColor("_EmissionColor", color * intensity);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetFloat("_Smoothness", 0.6f);
        return m;
    }

    public static Material Transparent(Texture2D tex, Color tint, bool additive = false, float tiling = 1f)
    {
        Material m = new Material(BaseUnlit);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_AlphaClip", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        if (tex != null)
        {
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
        }
        m.SetColor("_BaseColor", tint);
        return m;
    }
}
