using UnityEngine;

/// <summary>
/// A falling power-up pickup. Three kinds:
///   Shield - survive one hit
///   Slow   - blocks fall at half speed for a few seconds
///   Magnet - pulls nearby coins towards you
/// </summary>
public class PowerUp : MonoBehaviour
{
    public enum Kind { Shield, Slow, Magnet }

    public static readonly Color ShieldColor = new Color(0.35f, 0.7f, 1f);
    public static readonly Color SlowColor = new Color(0.75f, 0.5f, 1f);
    public static readonly Color MagnetColor = new Color(1f, 0.4f, 0.4f);

    const float Size = 0.7f;

    public Kind kind;
    bool collected;

    public static Color ColorOf(Kind k) => k == Kind.Shield ? ShieldColor : k == Kind.Slow ? SlowColor : MagnetColor;

    public static PowerUp Create(Sprite sprite, Kind kind, Vector2 position, Transform parent)
    {
        var go = new GameObject("PowerUp_" + kind);
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(Size, Size, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 0;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;

        var p = go.AddComponent<PowerUp>();
        p.kind = kind;
        return p;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (!gm.IsPlaying) return;

        transform.position += Vector3.down * gm.FallSpeed * 0.75f * Time.deltaTime;

        // Gentle pulse + wobble so it stands out from coins and blocks
        float s = Size * (1f + Mathf.Sin(Time.time * 6f) * 0.08f);
        transform.localScale = new Vector3(s, s, 1f);
        transform.rotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 3f) * 12f);

        if (transform.position.y < -gm.HalfHeight - 1f)
            Destroy(gameObject);
    }

    public void Collect()
    {
        if (collected) return;
        collected = true;
        GameManager.I.OnPowerUpCollected(kind, transform.position);
        Destroy(gameObject);
    }

    // ---------------- Sprites drawn in code ----------------

    /// Round badge: white rim, coloured face, white symbol in the middle.
    public static Sprite MakeSprite(Kind kind, int size = 96)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        float r = size / 2f;
        Color face = ColorOf(kind);

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            // position relative to the centre, -1..1
            float nx = (x + 0.5f - r) / r, ny = (y + 0.5f - r) / r;
            float d = Mathf.Sqrt(nx * nx + ny * ny);

            Color c = d > 0.86f ? Color.white : face;
            if (d <= 0.86f && InSymbol(kind, nx, ny)) c = Color.white;

            c.a = Mathf.Clamp01((1f - d) * r); // smooth outer edge
            pixels[y * size + x] = c;
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    static bool InSymbol(Kind kind, float x, float y)
    {
        switch (kind)
        {
            case Kind.Shield:
            {
                // shield shape: flat top, pointed bottom, with a hollow middle
                bool outer = y < 0.45f && y > -0.5f && Mathf.Abs(x) < 0.4f * Mathf.Clamp01((y + 0.5f) / 0.45f + 0.15f);
                bool inner = y < 0.32f && y > -0.32f && Mathf.Abs(x) < 0.25f * Mathf.Clamp01((y + 0.32f) / 0.35f + 0.1f);
                return outer && !inner;
            }
            case Kind.Slow:
            {
                // hourglass: two triangles touching in the middle, plus top/bottom bars
                bool bars = Mathf.Abs(Mathf.Abs(y) - 0.48f) < 0.06f && Mathf.Abs(x) < 0.38f;
                bool glass = Mathf.Abs(y) < 0.44f && Mathf.Abs(x) < Mathf.Abs(y) * 0.8f + 0.03f;
                return bars || glass;
            }
            default:
            {
                // magnet: a "U" made of a half ring and two legs
                float cy = -0.05f;
                float dist = Mathf.Sqrt(x * x + (y - cy) * (y - cy));
                bool arc = y <= cy && dist > 0.2f && dist < 0.45f;
                bool legs = y > cy && y < 0.48f && Mathf.Abs(x) > 0.2f && Mathf.Abs(x) < 0.45f;
                return arc || legs;
            }
        }
    }

    /// Soft ring used for the shield bubble around the player.
    public static Sprite MakeBubbleSprite(int size = 96)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x + 0.5f - r) / r, ny = (y + 0.5f - r) / r;
            float d = Mathf.Sqrt(nx * nx + ny * ny);
            float edge = Mathf.Clamp01((1f - d) * r);              // outer edge
            float glow = Mathf.Lerp(0.15f, 0.9f, Mathf.Pow(Mathf.Clamp01(d), 4f)); // brighter rim
            pixels[y * size + x] = new Color(1f, 1f, 1f, glow * edge);
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
