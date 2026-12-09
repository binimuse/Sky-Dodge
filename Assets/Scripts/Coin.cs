using UnityEngine;

/// <summary>A falling, spinning gold coin. Touch it to collect it.</summary>
public class Coin : MonoBehaviour
{
    public static readonly Color Gold = new Color(1f, 0.85f, 0.2f);
    const float Size = 0.5f;

    bool collected;
    float spinOffset;

    public static Coin Create(Sprite sprite, Vector2 position, Transform parent)
    {
        var go = new GameObject("Coin");
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(Size, Size, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; // the sprite already has the gold colours
        sr.sortingOrder = 0;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;

        var c = go.AddComponent<Coin>();
        c.spinOffset = Random.Range(0f, 10f);
        return c;
    }

    /// Draws a round gold coin (outer rim, inner face, shine) into a sprite. 1 world unit wide.
    public static Sprite MakeSprite(int size = 64)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        float r = size / 2f;
        Color rim = new Color(0.85f, 0.6f, 0.08f);
        Color face = Gold;
        Color shine = new Color(1f, 0.97f, 0.7f);

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x + 0.5f - r, dy = y + 0.5f - r;
            float d = Mathf.Sqrt(dx * dx + dy * dy);

            Color c = d < r * 0.78f ? face : rim;
            // inner ring line
            if (Mathf.Abs(d - r * 0.66f) < r * 0.05f) c = Color.Lerp(face, rim, 0.6f);
            // shine in the top-left
            float sd = Vector2.Distance(new Vector2(dx, dy), new Vector2(-r * 0.3f, r * 0.3f));
            if (sd < r * 0.22f) c = Color.Lerp(c, shine, 0.8f);

            c.a = Mathf.Clamp01(r - d); // smooth edge
            pixels[y * size + x] = c;
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    void Update()
    {
        var gm = GameManager.I;
        if (!gm.IsPlaying) return;

        // Magnet power-up: fly towards the player when close enough
        Vector3 toPlayer = gm.Player.transform.position - transform.position;
        if (gm.MagnetActive && toPlayer.magnitude < GameManager.MagnetRange)
            transform.position += toPlayer.normalized * 12f * Time.deltaTime;
        else
            transform.position += Vector3.down * gm.FallSpeed * 0.8f * Time.deltaTime;

        // Spin like a real coin by squashing it sideways
        float spin = Mathf.Abs(Mathf.Cos((Time.time + spinOffset) * 4f));
        transform.localScale = new Vector3(Size * Mathf.Max(0.15f, spin), Size, 1f);

        if (transform.position.y < -gm.HalfHeight - 1f)
            Destroy(gameObject);
    }

    public void Collect()
    {
        if (collected) return;
        collected = true;
        GameManager.I.OnCoinCollected(transform.position);
        Destroy(gameObject);
    }
}
