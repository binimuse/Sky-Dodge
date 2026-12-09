using UnityEngine;

/// <summary>A falling block. Destroys itself when it leaves the screen.</summary>
public class Obstacle : MonoBehaviour
{
    const float NearMissDistance = 0.45f; // how close counts as a "close call"

    float rotateSpeed;
    float halfSize;
    bool passedPlayer;

    public static Obstacle Create(Sprite sprite, Vector2 position, float size, Color color, Transform parent)
    {
        var go = new GameObject("Obstacle");
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = new Vector3(size, size, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;

        var o = go.AddComponent<Obstacle>();
        o.rotateSpeed = Random.Range(-90f, 90f);
        o.halfSize = size / 2f;
        return o;
    }

    void Update()
    {
        var gm = GameManager.I;
        if (!gm.IsPlaying) return; // freeze while on game-over screen

        transform.position += Vector3.down * gm.FallSpeed * Time.deltaTime;
        transform.Rotate(0, 0, rotateSpeed * Time.deltaTime);

        // Near miss: the block just went past the player without touching
        if (!passedPlayer)
        {
            Vector3 p = gm.Player.transform.position;
            if (transform.position.y < p.y)
            {
                passedPlayer = true;
                float gap = Mathf.Abs(transform.position.x - p.x) - (halfSize + gm.Player.HalfSize);
                if (gap < NearMissDistance)
                    gm.OnNearMiss(transform.position);
            }
        }

        if (transform.position.y < -gm.HalfHeight - 2f)
            Destroy(gameObject);
    }
}
