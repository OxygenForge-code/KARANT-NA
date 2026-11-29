using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MobileControls : MonoBehaviour
{
    public static MobileControls Create(Transform canvas)
    {
        GameObject go = new GameObject("MobileControls", typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        MobileControls mc = go.AddComponent<MobileControls>();
        mc.Build();
        return mc;
    }

    static RectTransform Node(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static Image Circle(Transform parent, string name, float size, Vector2 pos, Color color)
    {
        RectTransform rt = Node(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = pos;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    void Build()
    {
        RectTransform root = (RectTransform)transform;
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        // look area (full screen, behind everything else)
        RectTransform lookRt = Node("LookArea", transform);
        lookRt.anchorMin = Vector2.zero;
        lookRt.anchorMax = Vector2.one;
        lookRt.offsetMin = Vector2.zero;
        lookRt.offsetMax = Vector2.zero;
        Image lookImg = lookRt.gameObject.AddComponent<Image>();
        lookImg.color = new Color(0f, 0f, 0f, 0.02f);
        lookImg.raycastTarget = true;
        lookRt.gameObject.AddComponent<LookArea>();

        // joystick
        Image joyBg = Circle(transform, "JoystickBg", 260f, new Vector2(190f, 190f), new Color(1f, 1f, 1f, 0.10f));
        Image knob = Circle(joyBg.transform, "Knob", 110f, Vector2.zero, new Color(1f, 1f, 1f, 0.28f));
        joystick = joyBg.gameObject.AddComponent<VirtualJoystick>();
        joystick.Knob = (RectTransform)knob.transform;

        // action buttons
        ActionButton("FLASH", new Vector2(-120f, 330f), 120f, () => MobileInput.FlashlightPressed = true);
        HoldActionButton("SPRINT", new Vector2(-260f, 240f), 120f, () => MobileInput.Sprint = true, () => MobileInput.Sprint = false);
        HoldActionButton("CROUCH", new Vector2(-120f, 240f), 110f, () => crouchHeld = true, () => crouchHeld = false);
        ActionButton("USE", new Vector2(-190f, 120f), 150f, () => MobileInput.InteractPressed = true);
        ActionButton("II", new Vector2(-70f, -70f), 90f, () => GameManager.I.TogglePause(), true);
    }

    static bool crouchHeld;

    public static bool CrouchHeld { get { return crouchHeld; } }

    void ActionButton(string label, Vector2 pos, float size, UnityEngine.Events.UnityAction action, bool topRight = false)
    {
        RectTransform rt = Node("Btn_" + label, transform);
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = pos;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.12f);
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(action);

        RectTransform lt = Node("Label", rt);
        lt.anchorMin = Vector2.zero;
        lt.anchorMax = Vector2.one;
        lt.offsetMin = Vector2.zero;
        lt.offsetMax = Vector2.zero;
        Text t = lt.gameObject.AddComponent<Text>();
        t.font = Resources.Load<Font>("Fonts/DejaVuSans");
        t.text = label;
        t.fontSize = 20;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.9f, 0.92f, 0.95f, 0.8f);
        t.raycastTarget = false;
    }

    void HoldActionButton(string label, Vector2 pos, float size, UnityEngine.Events.UnityAction down, UnityEngine.Events.UnityAction up)
    {
        RectTransform rt = Node("Hold_" + label, transform);
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = pos;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0.12f);
        HoldHandler h = rt.gameObject.AddComponent<HoldHandler>();
        h.OnDown = down;
        h.OnUp = up;

        RectTransform lt = Node("Label", rt);
        lt.anchorMin = Vector2.zero;
        lt.anchorMax = Vector2.one;
        lt.offsetMin = Vector2.zero;
        lt.offsetMax = Vector2.zero;
        Text t = lt.gameObject.AddComponent<Text>();
        t.font = Resources.Load<Font>("Fonts/DejaVuSans");
        t.text = label;
        t.fontSize = 20;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.9f, 0.92f, 0.95f, 0.8f);
        t.raycastTarget = false;
    }

    VirtualJoystick joystick;
}

public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform Knob;
    RectTransform area;

    void Awake()
    {
        area = (RectTransform)transform;
    }

    public void OnPointerDown(PointerEventData eventData) { OnDrag(eventData); }
    public void OnPointerUp(PointerEventData eventData)
    {
        MobileInput.Move = Vector2.zero;
        if (Knob != null) Knob.anchoredPosition = Vector2.zero;
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out local);
        float radius = area.sizeDelta.x * 0.5f;
        Vector2 clamped = Vector2.ClampMagnitude(local, radius);
        if (Knob != null) Knob.anchoredPosition = clamped;
        MobileInput.Move = clamped / radius;
    }
}

public class LookArea : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    Vector2 last;

    public void OnPointerDown(PointerEventData eventData) { last = eventData.position; }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 delta = (eventData.position - last) * 0.06f;
        last = eventData.position;
        MobileInput.LookDelta += delta;
    }
}

public class HoldHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public UnityEngine.Events.UnityAction OnDown;
    public UnityEngine.Events.UnityAction OnUp;

    public void OnPointerDown(PointerEventData eventData) { if (OnDown != null) OnDown(); }
    public void OnPointerUp(PointerEventData eventData) { if (OnUp != null) OnUp(); }
}
