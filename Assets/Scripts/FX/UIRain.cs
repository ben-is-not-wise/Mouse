using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fake rain for UI canvases (title menu). Add to a full-screen RectTransform under the Canvas,
/// above the background image and below the menu window. Draws flat streaks and pixel splashes
/// as quads, no particles. Units are canvas pixels (640x360 reference). Set Raycast Target off.
/// Splashes land on "ground lines": add RectTransforms (e.g. rooftop tops) to Splash Surfaces;
/// drops crossing a surface's top edge within its width splash there. With none, drops splash at the bottom.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class UIRain : MaskableGraphic
{
    [System.Serializable]
    public class Layer
    {
        public int count = 60;
        public float speed = 360f;      // px/s
        public int length = 16;         // px
        public Color colour = new Color32(0xac, 0xb6, 0xcc, 0xff);
        public bool splashes = true;
    }

    [SerializeField] Layer far = new Layer { count = 90, speed = 220f, length = 8, colour = new Color32(0x5d, 0x68, 0x78, 0xff), splashes = false };
    [SerializeField] Layer near = new Layer();
    [SerializeField] float slant = 0.12f;           // x per unit of fall
    [SerializeField] int width = 1;
    [SerializeField] RectTransform[] splashSurfaces = new RectTransform[0];
    [SerializeField, Range(0, 1)] float splashChance = 0.5f;
    [SerializeField] Color splashColour = new Color32(0xac, 0xb6, 0xcc, 0xff);
    [SerializeField] float splashGravity = 900f;    // px/s^2
    [SerializeField] Vector2 splashSpeed = new Vector2(60f, 120f);
    [SerializeField] bool unscaledTime = true;
    [SerializeField, Tooltip("Start raining on enable. Off = wait for SetRaining(true), e.g. from the main menu.")]
    bool playOnEnable = false;

    bool raining;
    public bool Raining => raining;

    /// <summary>Start or stop the rain. Never runs in edit mode (Graphic is ExecuteAlways).</summary>
    public void SetRaining(bool on)
    {
        raining = on;
        if (!on) { farDrops.Clear(); nearDrops.Clear(); bits.Clear(); }
        SetVerticesDirty();
    }

    struct Drop { public Vector2 pos; public float stopY; public bool splash; }
    struct Bit { public Vector2 pos, vel; public float life; }

    readonly List<Drop> farDrops = new List<Drop>(), nearDrops = new List<Drop>();
    readonly List<Bit> bits = new List<Bit>();
    readonly List<Rect> surfaces = new List<Rect>();

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false;
        SetRaining(Application.isPlaying && playOnEnable);
    }

    void Update()
    {
        if (!raining || !Application.isPlaying) return;
        var r = rectTransform.rect;
        if (r.width <= 0) return;
        float dt = unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        CacheSurfaces();
        Step(farDrops, far, r, dt);
        Step(nearDrops, near, r, dt);
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i];
            b.life -= dt; b.vel.y -= splashGravity * dt; b.pos += b.vel * dt;
            if (b.life <= 0) bits.RemoveAt(i); else bits[i] = b;
        }
        SetVerticesDirty();
    }

    void CacheSurfaces()
    {
        surfaces.Clear();
        foreach (var s in splashSurfaces)
        {
            if (s == null || !s.gameObject.activeInHierarchy) continue;
            var c = new Vector3[4]; s.GetWorldCorners(c);
            Vector2 a = rectTransform.InverseTransformPoint(c[1]), b = rectTransform.InverseTransformPoint(c[2]);
            surfaces.Add(new Rect(a.x, a.y, b.x - a.x, 0));
        }
    }

    void Step(List<Drop> drops, Layer l, Rect r, float dt)
    {
        while (drops.Count < l.count) drops.Add(Spawn(l, r, r.yMin + Random.value * r.height));
        while (drops.Count > l.count) drops.RemoveAt(drops.Count - 1);
        Vector2 v = new Vector2(slant, -1f).normalized * l.speed;
        for (int i = 0; i < drops.Count; i++)
        {
            var d = drops[i];
            d.pos += v * dt;
            if (d.pos.y <= d.stopY)
            {
                if (d.splash) Splash(new Vector2(d.pos.x, d.stopY));
                d = Spawn(l, r, r.yMax + Random.value * 40f);
            }
            drops[i] = d;
        }
    }

    Drop Spawn(Layer l, Rect r, float y)
    {
        var d = new Drop { pos = new Vector2(r.xMin - 40f + Random.value * (r.width + 40f), y), stopY = r.yMin - l.length };
        if (!l.splashes) return d;
        float fallX(float sy) => d.pos.x + (d.pos.y - sy) * slant;
        float best = r.yMin;
        foreach (var s in surfaces)
        {
            if (s.y > d.pos.y || s.y < best) continue;
            float x = fallX(s.y);
            if (x >= s.xMin && x <= s.xMax) best = s.y;
        }
        d.stopY = best;
        d.splash = Random.value < splashChance;
        return d;
    }

    void Splash(Vector2 p)
    {
        int n = Random.Range(2, 5);
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Deg2Rad * (90f + Random.Range(-35f, 35f));
            float s = Random.Range(splashSpeed.x, splashSpeed.y);
            bits.Add(new Bit { pos = p, vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, life = Random.Range(0.12f, 0.2f) });
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Emit(vh, farDrops, far);
        Emit(vh, nearDrops, near);
        foreach (var b in bits)
        {
            var p = Snap(b.pos);
            Quad(vh, p, p + Vector2.right * width, p + new Vector2(width, width), p + Vector2.up * width, splashColour);
        }
    }

    void Emit(VertexHelper vh, List<Drop> drops, Layer l)
    {
        Vector2 dir = new Vector2(slant, -1f).normalized;
        foreach (var d in drops)
        {
            var head = Snap(d.pos);
            var tail = Snap(d.pos - dir * l.length);
            if (head.y < d.stopY) continue;
            Quad(vh, head, head + Vector2.right * width, tail + Vector2.right * width, tail, l.colour);
        }
    }

    static Vector2 Snap(Vector2 p) => new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));

    void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
    {
        int i = vh.currentVertCount;
        Color32 c32 = col * color;
        vh.AddVert(a, c32, Vector2.zero); vh.AddVert(b, c32, Vector2.zero);
        vh.AddVert(c, c32, Vector2.zero); vh.AddVert(d, c32, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
    }
}
