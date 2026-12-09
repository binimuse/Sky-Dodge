using UnityEngine;

/// <summary>
/// Tiny particle effects made from sprites: explosions, sparkles and the player's trail.
/// Each particle moves, shrinks, fades out and then destroys itself.
/// </summary>
public class Fx : MonoBehaviour
{
    static Transform root;
    static Transform Root => root != null ? root : (root = new GameObject("Fx").transform);

    Vector2 velocity;
    float gravity, spin, life, age;
    Vector3 startScale;
    Color startColor;
    SpriteRenderer sr;

    /// A burst of little squares flying out in all directions (explosions, coin sparkles).
    public static void Burst(Sprite sprite, Vector2 pos, Color color, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(0.3f, 1f) * speed;
            Spawn(sprite, pos, dir, Random.Range(0.1f, 0.3f), color, Random.Range(0.4f, 0.8f),
                  gravity: 6f, spin: Random.Range(-360f, 360f), sortingOrder: 2);
        }
    }

    /// A faded copy that stays in place and disappears (used for the player's trail).
    public static void Ghost(Sprite sprite, Vector2 pos, float size, Color color, float life)
    {
        Spawn(sprite, pos, Vector2.zero, size, color, life, gravity: 0f, spin: 0f, sortingOrder: 0);
    }

    static void Spawn(Sprite sprite, Vector2 pos, Vector2 velocity, float size, Color color, float life,
                      float gravity, float spin, int sortingOrder)
    {
        var go = new GameObject("Particle");
        go.transform.SetParent(Root, false);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size, size, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        var fx = go.AddComponent<Fx>();
        fx.sr = sr;
        fx.velocity = velocity;
        fx.gravity = gravity;
        fx.spin = spin;
        fx.life = life;
        fx.startScale = go.transform.localScale;
        fx.startColor = color;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { Destroy(gameObject); return; }

        float t = age / life; // 0 -> 1 over the particle's life
        velocity.y -= gravity * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0, 0, spin * Time.deltaTime);
        transform.localScale = startScale * (1f - t);

        Color c = startColor;
        c.a = startColor.a * (1f - t);
        sr.color = c;
    }
}
