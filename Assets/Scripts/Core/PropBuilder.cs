using UnityEngine;

public static class PropBuilder
{
    public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat,
        Quaternion? rot = null, bool collider = true, string name = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name ?? type.ToString();
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        go.transform.localScale = scale;
        MeshRenderer r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        r.receiveShadows = true;
        if (!collider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }
        return go;
    }

    static Material WallMat { get { return Mat.Lit("Concrete046", new Color(0.62f, 0.60f, 0.56f), 1f, 0.25f); } }
    static Material DarkMetal { get { return Mat.Lit("Metal064", new Color(0.55f, 0.57f, 0.6f), 2f, 0.55f, 0.85f); } }
    static Material RustMetal { get { return Mat.Lit("Metal064", new Color(0.45f, 0.3f, 0.22f), 2f, 0.4f, 0.7f); } }
    static Material Wood { get { return Mat.Lit("Planks037A", new Color(0.55f, 0.45f, 0.36f), 2f, 0.3f); } }
    static Material Fabric { get { return Mat.Flat(new Color(0.30f, 0.31f, 0.30f), 0.05f); } }
    static Material DirtyWhite { get { return Mat.Flat(new Color(0.55f, 0.55f, 0.52f), 0.2f); } }

    public static void Bed(Transform p, Vector3 pos, float rotY)
    {
        Transform t = new GameObject("Bed").transform;
        t.SetParent(p, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, rotY, 0f);

        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.42f, 0f), new Vector3(0.95f, 0.12f, 2.0f), DarkMetal);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.52f, 0f), new Vector3(0.88f, 0.12f, 1.9f), Fabric, null, false, "Mattress");
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.62f, 0.78f), new Vector3(0.6f, 0.1f, 0.32f), DirtyWhite, null, false, "Pillow");
        for (int i = 0; i < 4; i++)
        {
            float x = (i == 0 || i == 3) ? 0.4f : -0.4f;
            float z = (i < 2) ? 0.9f : -0.9f;
            Prim(PrimitiveType.Cube, t, new Vector3(x, 0.2f, z), new Vector3(0.07f, 0.42f, 0.07f), DarkMetal, null, false, "Leg");
        }
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.75f, -1.02f), new Vector3(0.95f, 0.55f, 0.06f), DarkMetal, null, false, "Headboard");
    }

    public static void Locker(Transform p, Vector3 pos, float rotY)
    {
        Transform t = new GameObject("Locker").transform;
        t.SetParent(p, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, rotY, 0f);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 1.0f, 0f), new Vector3(0.7f, 2.0f, 0.45f), DarkMetal);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 1.0f, 0.24f), new Vector3(0.06f, 1.85f, 0.02f), Mat.Flat(new Color(0.2f, 0.2f, 0.2f), 0.5f), null, false, "Gap");
        Prim(PrimitiveType.Cube, t, new Vector3(0.22f, 1.05f, 0.24f), new Vector3(0.04f, 0.16f, 0.03f), Mat.Flat(new Color(0.7f, 0.65f, 0.5f), 0.6f, 0.8f), null, false, "Handle");
    }

    public static void Desk(Transform p, Vector3 pos, float rotY)
    {
        Transform t = new GameObject("Desk").transform;
        t.SetParent(p, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, rotY, 0f);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.75f, 0f), new Vector3(1.6f, 0.08f, 0.8f), Wood);
        Prim(PrimitiveType.Cube, t, new Vector3(0.7f, 0.38f, 0f), new Vector3(0.08f, 0.75f, 0.7f), DarkMetal, null, false, "Leg");
        Prim(PrimitiveType.Cube, t, new Vector3(-0.7f, 0.38f, 0f), new Vector3(0.08f, 0.75f, 0.7f), DarkMetal, null, false, "Leg");
        Prim(PrimitiveType.Cube, t, new Vector3(0.3f, 0.83f, 0.1f), new Vector3(0.32f, 0.06f, 0.24f), Mat.Flat(new Color(0.1f, 0.1f, 0.1f), 0.6f), null, false, "Papers");
    }

    public static void Chair(Transform p, Vector3 pos, float rotY)
    {
        Transform t = new GameObject("Chair").transform;
        t.SetParent(p, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, rotY, 0f);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.06f, 0.45f), Wood);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.75f, -0.2f), new Vector3(0.45f, 0.5f, 0.05f), Wood, null, false, "Back");
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.22f, 0f), new Vector3(0.06f, 0.45f, 0.06f), DarkMetal, null, false, "Leg");
    }

    public static void Crate(Transform p, Vector3 pos, float s, float rotY)
    {
        Prim(PrimitiveType.Cube, p, pos + Vector3.up * (0.35f * s), new Vector3(0.7f, 0.7f, 0.7f) * s, Wood,
            Quaternion.Euler(0f, rotY, 0f), true, "Crate");
    }

    public static void Shelf(Transform p, Vector3 pos, float rotY)
    {
        Transform t = new GameObject("Shelf").transform;
        t.SetParent(p, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, rotY, 0f);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.9f, 0f), new Vector3(1.8f, 0.06f, 0.5f), RustMetal, null, false, "Board");
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 1.5f, 0f), new Vector3(1.8f, 0.06f, 0.5f), RustMetal, null, false, "Board");
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.4f, 0f), new Vector3(1.8f, 0.06f, 0.5f), RustMetal, null, false, "Board");
        Prim(PrimitiveType.Cube, t, new Vector3(-0.88f, 0.8f, 0f), new Vector3(0.05f, 1.7f, 0.5f), RustMetal, null, false, "Post");
        Prim(PrimitiveType.Cube, t, new Vector3(0.88f, 0.8f, 0f), new Vector3(0.05f, 1.7f, 0.5f), RustMetal, null, false, "Post");
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 1.9f, 0f), new Vector3(1.8f, 0.06f, 0.5f), RustMetal);
    }

    public static void Gurney(Transform p, Vector3 pos, float rotY)
    {
        Transform t = new GameObject("Gurney").transform;
        t.SetParent(p, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0f, rotY, 0f);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.75f, 0f), new Vector3(0.8f, 0.07f, 1.9f), DarkMetal);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.82f, 0f), new Vector3(0.72f, 0.08f, 1.8f), Fabric, null, false, "Pad");
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.38f, 0f), new Vector3(0.06f, 0.75f, 0.06f), DarkMetal, null, false, "Pole");
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.05f, 0f), new Vector3(0.7f, 0.05f, 1.2f), DarkMetal, null, false, "Base");
    }

    public static void Pipe(Transform p, Vector3 from, Vector3 to, float radius)
    {
        Vector3 dir = to - from;
        float len = dir.magnitude;
        if (len < 0.01f) return;
        GameObject go = Prim(PrimitiveType.Cylinder, p, (from + to) * 0.5f, new Vector3(radius * 2f, len * 0.5f, radius * 2f), RustMetal,
            Quaternion.FromToRotation(Vector3.up, dir.normalized), false, "Pipe");
        go.GetComponent<MeshRenderer>().receiveShadows = false;
    }

    public static void CeilingLamp(Transform p, Vector3 pos, bool broken, out Light light)
    {
        Transform t = new GameObject("Lamp").transform;
        t.SetParent(p, false);
        t.localPosition = pos;
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.1f, 0f), new Vector3(1.5f, 0.1f, 0.35f), Mat.Flat(new Color(0.15f, 0.15f, 0.15f), 0.4f), null, false, "Housing");
        Material tube = broken ? Mat.Flat(new Color(0.08f, 0.09f, 0.1f), 0.3f) : Mat.Glow(new Color(0.85f, 0.9f, 1f), 1.0f);
        Prim(PrimitiveType.Cube, t, new Vector3(0f, 0.02f, 0f), new Vector3(1.35f, 0.06f, 0.22f), tube, null, false, "Tube");

        GameObject lg = new GameObject("Light");
        lg.transform.SetParent(t, false);
        lg.transform.localPosition = new Vector3(0f, -0.15f, 0f);
        light = lg.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = broken ? 8f : 19f;
        light.intensity = broken ? 25f : 130f;
        light.color = new Color(0.85f, 0.9f, 1f);
        light.shadows = LightShadows.None;
        light.renderMode = LightRenderMode.ForcePixel;
    }

    public static Texture2D BloodTexture()
    {
        const int S = 256;
        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        Color[] px = new Color[S * S];
        System.Random rng = new System.Random(9182);
        Vector2[] blobs = new Vector2[26];
        float[] radii = new float[26];
        for (int i = 0; i < blobs.Length; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float d = (float)rng.NextDouble() * 0.42f;
            blobs[i] = new Vector2(0.5f + Mathf.Cos(a) * d, 0.5f + Mathf.Sin(a) * d);
            radii[i] = 0.03f + (float)rng.NextDouble() * 0.11f;
        }
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float u = x / (float)S, v = y / (float)S;
                float alpha = 0f;
                for (int i = 0; i < blobs.Length; i++)
                {
                    float dist = Vector2.Distance(new Vector2(u, v), blobs[i]);
                    float f = Mathf.Clamp01(1f - dist / radii[i]);
                    alpha = Mathf.Max(alpha, f * f);
                }
                float edge = Mathf.Clamp01(1f - (Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) - 0.35f) * 6f);
                alpha *= edge;
                px[y * S + x] = new Color(0.28f, 0.02f, 0.02f, alpha * 0.85f);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    public static Texture2D CookieTexture()
    {
        const int S = 128;
        Texture2D tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] px = new Color[S * S];
        System.Random rng = new System.Random(77);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float u = (x + 0.5f) / S * 2f - 1f;
                float v = (y + 0.5f) / S * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Clamp01(1f - Mathf.Pow(r, 2.2f));
                a *= 0.95f + 0.05f * Mathf.Sin(u * 6f) * Mathf.Cos(v * 5f);
                px[y * S + x] = new Color(a, a, a, 1f);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }
}
