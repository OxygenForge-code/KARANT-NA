using UnityEngine;

public interface IInteractable
{
    string Prompt { get; }
    bool CanInteract { get; }
    void Interact();
}

public static class InteractableUtil
{
    public static GameObject MakeRoot(string name, Vector3 pos)
    {
        GameObject go = new GameObject(name);
        go.transform.position = pos;
        return go;
    }

    public static void AddTriggerSphere(GameObject go, float radius)
    {
        SphereCollider sc = go.AddComponent<SphereCollider>();
        sc.radius = radius;
        sc.isTrigger = true;
    }
}

public class FusePickup : MonoBehaviour, IInteractable
{
    public string Prompt { get { return "[E] Sigortayı al"; } }
    public bool CanInteract { get { return true; } }

    public static FusePickup Create(Vector3 pos)
    {
        GameObject root = InteractableUtil.MakeRoot("Fuse", pos);
        PropBuilder.Prim(PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.16f, 0.22f, 0.12f),
            Mat.Flat(new Color(0.8f, 0.75f, 0.55f), 0.6f, 0.6f), null, false, "Body");
        PropBuilder.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.1f, 0.05f, 0.1f),
            Mat.Glow(new Color(0.4f, 1f, 0.6f), 2.5f), null, false, "Cap");

        GameObject glow = new GameObject("Glow");
        glow.transform.SetParent(root.transform, false);
        Light l = glow.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 2.2f;
        l.intensity = 0.6f;
        l.color = new Color(0.5f, 1f, 0.7f);
        l.shadows = LightShadows.None;

        root.AddComponent<SphereCollider>().radius = 0.5f;
        root.GetComponent<SphereCollider>().isTrigger = true;
        return root.AddComponent<FusePickup>();
    }

    public void Interact()
    {
        GameManager.I.CollectFuse(transform.position);
        Destroy(gameObject);
    }
}

public class BatteryPickup : MonoBehaviour, IInteractable
{
    public string Prompt { get { return "[E] Pil al"; } }
    public bool CanInteract { get { return true; } }

    public static BatteryPickup Create(Vector3 pos)
    {
        GameObject root = InteractableUtil.MakeRoot("Battery", pos);
        PropBuilder.Prim(PrimitiveType.Cylinder, root.transform, Vector3.zero, new Vector3(0.09f, 0.14f, 0.09f),
            Mat.Flat(new Color(0.15f, 0.2f, 0.25f), 0.5f), null, false, "Cell");
        PropBuilder.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.05f, 0.02f, 0.05f),
            Mat.Flat(new Color(0.7f, 0.7f, 0.7f), 0.7f, 0.8f), null, false, "Tip");

        GameObject glow = new GameObject("Glow");
        glow.transform.SetParent(root.transform, false);
        Light l = glow.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 1.4f;
        l.intensity = 0.25f;
        l.color = new Color(0.6f, 0.8f, 1f);
        l.shadows = LightShadows.None;

        root.AddComponent<SphereCollider>().radius = 0.5f;
        root.GetComponent<SphereCollider>().isTrigger = true;
        return root.AddComponent<BatteryPickup>();
    }

    public void Interact()
    {
        GameManager.I.Stats.AddBattery(45f);
        GameManager.I.UI.ShowSubtitle("Pil bulundu. El feneri şarj edildi.", 3f);
        GameManager.I.Audio.PlayPickup();
        Destroy(gameObject);
    }
}

public class NoteItem : MonoBehaviour, IInteractable
{
    public string Text = "";
    public string Prompt { get { return "[E] Notu oku"; } }
    public bool CanInteract { get { return true; } }

    public static NoteItem Create(Vector3 pos, string text, float rotY)
    {
        GameObject root = InteractableUtil.MakeRoot("Note", pos);
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Paper";
        q.transform.SetParent(root.transform, false);
        q.transform.localRotation = Quaternion.Euler(90f, rotY, 0f);
        q.transform.localPosition = Vector3.zero;
        q.transform.localScale = new Vector3(0.3f, 0.42f, 1f);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.GetComponent<MeshRenderer>().sharedMaterial =
            Mat.Lit("", new Color(0.82f, 0.79f, 0.7f), 1f, 0.1f);

        root.AddComponent<SphereCollider>().radius = 0.6f;
        root.GetComponent<SphereCollider>().isTrigger = true;
        NoteItem note = root.AddComponent<NoteItem>();
        note.Text = text;
        return note;
    }

    public void Interact()
    {
        GameManager.I.UI.ShowNote(Text);
        GameManager.I.Audio.PlayPaper();
    }
}

public class BreakerBox : MonoBehaviour, IInteractable
{
    public string Prompt
    {
        get
        {
            int have = GameManager.I.FusesCollected;
            int need = GameManager.I.FusesNeeded;
            return have >= need ? "[E] Sigortaları tak" : "Sigorta paneli (" + have + "/" + need + ")";
        }
    }

    public bool CanInteract { get { return !GameManager.I.PowerRestored; } }

    public static BreakerBox Create(Vector3 pos, float rotY)
    {
        GameObject root = InteractableUtil.MakeRoot("Breaker", pos);
        root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        PropBuilder.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, 1.4f, 0f), new Vector3(0.9f, 1.1f, 0.22f),
            Mat.Lit("Metal064", new Color(0.5f, 0.5f, 0.52f), 2f, 0.5f, 0.8f), null, false, "Panel");
        PropBuilder.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, 1.4f, 0.13f), new Vector3(0.7f, 0.85f, 0.04f),
            Mat.Flat(new Color(0.12f, 0.12f, 0.13f), 0.3f), null, false, "Face");
        for (int i = 0; i < 3; i++)
        {
            PropBuilder.Prim(PrimitiveType.Cube, root.transform, new Vector3(-0.2f + i * 0.2f, 1.15f, 0.17f),
                new Vector3(0.12f, 0.22f, 0.05f), Mat.Flat(new Color(0.75f, 0.7f, 0.5f), 0.5f), null, false, "Slot");
        }
        PropBuilder.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, 1.85f, 0.17f), new Vector3(0.5f, 0.06f, 0.03f),
            Mat.Glow(new Color(1f, 0.25f, 0.15f), 2f), null, false, "Led");

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 1.4f, 0f);
        bc.size = new Vector3(1.1f, 2.1f, 0.6f);
        bc.isTrigger = true;
        return root.AddComponent<BreakerBox>();
    }

    public void Interact()
    {
        if (GameManager.I.FusesCollected < GameManager.I.FusesNeeded)
        {
            GameManager.I.UI.ShowSubtitle("Panelde 3 sigorta yuvası var. Eksik: " +
                (GameManager.I.FusesNeeded - GameManager.I.FusesCollected), 3.5f);
            GameManager.I.Audio.PlayClick();
            return;
        }
        GameManager.I.RestorePower();
    }
}

public class ExitDoor : MonoBehaviour, IInteractable
{
    public string Prompt
    {
        get { return GameManager.I.PowerRestored ? "[E] Kapıyı aç ve kaç" : "Kapı kilitli — elektrik yok"; }
    }

    public bool CanInteract { get { return GameManager.I.PowerRestored; } }

    public static ExitDoor Create(Vector3 pos, float rotY)
    {
        GameObject root = InteractableUtil.MakeRoot("ExitDoor", pos);
        root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -0.62f : 0.62f;
            PropBuilder.Prim(PrimitiveType.Cube, root.transform, new Vector3(x, 1.35f, 0f), new Vector3(1.2f, 2.7f, 0.12f),
                Mat.Lit("Metal064", new Color(0.42f, 0.44f, 0.46f), 1.5f, 0.5f, 0.85f), null, false, "Door");
            PropBuilder.Prim(PrimitiveType.Cube, root.transform, new Vector3(x + (i == 0 ? 0.45f : -0.45f), 1.2f, 0.09f),
                new Vector3(0.1f, 0.5f, 0.06f), Mat.Flat(new Color(0.6f, 0.6f, 0.6f), 0.7f, 0.9f), null, false, "Bar");
        }
        PropBuilder.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, 2.95f, 0.1f), new Vector3(1.1f, 0.35f, 0.1f),
            Mat.Glow(new Color(0.2f, 1f, 0.45f), 3.5f), null, false, "ExitSign");
        PropBuilder.Prim(PrimitiveType.Cube, root.transform, new Vector3(0f, 3.3f, 0f), new Vector3(2.9f, 0.3f, 0.3f),
            Mat.Flat(new Color(0.2f, 0.2f, 0.2f), 0.3f), null, false, "Frame");

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 1.4f, 0f);
        bc.size = new Vector3(2.9f, 2.9f, 0.7f);
        bc.isTrigger = true;
        return root.AddComponent<ExitDoor>();
    }

    public void Interact()
    {
        GameManager.I.Win();
    }
}
