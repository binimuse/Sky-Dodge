using UnityEngine;

/// <summary>The player block. Follows your finger (or mouse in the Editor) horizontally.</summary>
public class Player : MonoBehaviour
{
    const float FollowSpeed = 18f;
    const float TrailInterval = 0.03f;

    Vector2 startPos;
    SpriteRenderer sr;
    bool rainbow;
    float trailTimer;

    public Color CurrentColor => sr.color;

    /// Width of the block in world units (it can be shrunk with coins).
    public float BlockSize { get; private set; } = 0.9f;
    public float HalfSize => BlockSize / 2f;

    public void SetSize(float size)
    {
        BlockSize = size;
        transform.localScale = new Vector3(size, size, 1f); // the collider scales with it
    }

    public static Player Create(Sprite sprite, Vector2 position)
    {
        var go = new GameObject("Player");
        go.transform.position = position;
        go.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = new Color(0.3f, 0.9f, 1f);
        sr.sortingOrder = 1;

        // A kinematic Rigidbody2D is needed so trigger collisions get reported
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.85f, 0.85f); // slightly forgiving hitbox

        var p = go.AddComponent<Player>();
        p.sr = sr;
        p.startPos = position;
        return p;
    }

    public void ResetPosition() => transform.position = startPos;

    public void SetSkin(Color color, bool isRainbow)
    {
        rainbow = isRainbow;
        sr.color = color;
    }

    /// Hides the block (e.g. while the crash explosion plays) without turning off the script.
    public void SetVisible(bool visible)
    {
        sr.enabled = visible;
        if (bubble != null) bubble.enabled = visible && shieldOn;
    }

    // ---------------- Shield bubble ----------------

    SpriteRenderer bubble;
    bool shieldOn;

    public void SetShield(bool on, Sprite bubbleSprite)
    {
        shieldOn = on;
        if (bubble == null)
        {
            var go = new GameObject("ShieldBubble");
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * 1.8f; // relative to the block, so it shrinks with it
            bubble = go.AddComponent<SpriteRenderer>();
            bubble.sprite = bubbleSprite;
            bubble.color = new Color(PowerUp.ShieldColor.r, PowerUp.ShieldColor.g, PowerUp.ShieldColor.b, 0.75f);
            bubble.sortingOrder = 2;
        }
        bubble.enabled = on && sr.enabled;
    }

    void Update()
    {
        if (rainbow)
            sr.color = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.3f, 1f), 0.7f, 1f);

        if (bubble != null && bubble.enabled)
            bubble.transform.localScale = Vector3.one * (1.8f + Mathf.Sin(Time.time * 6f) * 0.08f);

        var gm = GameManager.I;
        if (!gm.IsPlaying) return;

        if (TryGetPointer(out Vector2 screenPos))
        {
            float targetX = Camera.main.ScreenToWorldPoint(screenPos).x;
            float limit = gm.HalfWidth - HalfSize;
            targetX = Mathf.Clamp(targetX, -limit, limit);

            Vector3 pos = transform.position;
            pos.x = Mathf.Lerp(pos.x, targetX, FollowSpeed * Time.deltaTime);
            transform.position = pos;
        }

        // Glowing trail: leave fading copies of the block behind
        trailTimer -= Time.deltaTime;
        if (trailTimer <= 0f)
        {
            trailTimer = TrailInterval;
            Color c = sr.color;
            c.a = 0.35f;
            Fx.Ghost(sr.sprite, transform.position, BlockSize * 0.78f, c, 0.25f);
        }
    }

    /// Works with both the new Input System and the old Input Manager.
    static bool TryGetPointer(out Vector2 pos)
    {
#if ENABLE_INPUT_SYSTEM
        var p = UnityEngine.InputSystem.Pointer.current;
        if (p != null && p.press.isPressed)
        {
            pos = p.position.ReadValue();
            return true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetMouseButton(0)) // touches also count as mouse on Android
        {
            pos = Input.mousePosition;
            return true;
        }
#endif
        pos = default;
        return false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var obstacle = other.GetComponent<Obstacle>();
        if (obstacle != null)
        {
            GameManager.I.OnPlayerHit(obstacle);
            return;
        }

        var coin = other.GetComponent<Coin>();
        if (coin != null) { coin.Collect(); return; }

        var powerUp = other.GetComponent<PowerUp>();
        if (powerUp != null) powerUp.Collect();
    }
}
