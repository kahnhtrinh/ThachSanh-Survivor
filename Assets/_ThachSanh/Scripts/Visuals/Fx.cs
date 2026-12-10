using System.Collections.Generic;
using UnityEngine;

// Hiệu ứng hạt dùng object pool: tái sử dụng SpriteRenderer thay vì tạo/xoá liên tục.
public class Fx : MonoBehaviour
{
    const int Max = 500;

    class Particle
    {
        public SpriteRenderer r; public Vector2 velocity, from, to; public Color color;
        public float life, total;
    }

    readonly List<Particle> active = new List<Particle>();
    readonly Stack<Particle> pool = new Stack<Particle>();
    public Sprite Dot, Soft, Ring, Square;

    void Awake()
    {
        Dot = Paint(d => Mathf.Clamp01((1 - d) * 12));
        Soft = Paint(d => Mathf.Pow(Mathf.Clamp01(1 - d), 2));
        Ring = Paint(d => Mathf.Clamp01(1 - Mathf.Abs(d - .85f) * 9));
        Square = Paint(d => 1);
    }

    // Vẽ sprite tròn 1x1 đơn vị, độ trong suốt theo khoảng cách tới tâm (0..1).
    static Sprite Paint(System.Func<float, float> alpha)
    {
        var t = new Texture2D(64, 64) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                t.SetPixel(x, y, new Color(1, 1, 1, alpha(Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f)));
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
    }

    public void Emit(Sprite sprite, Vector2 pos, Color color, float life, Vector2 from, Vector2 to,
                     Vector2 velocity = default, float angle = 0, int order = 6)
    {
        if (active.Count >= Max) return;
        Particle p;
        if (pool.Count > 0) p = pool.Pop();
        else
        {
            var go = new GameObject("Fx");
            go.transform.SetParent(transform);
            p = new Particle { r = go.AddComponent<SpriteRenderer>() };
        }
        p.r.gameObject.SetActive(true);
        p.r.sprite = sprite; p.r.color = color; p.r.sortingOrder = order;
        p.r.transform.position = pos;
        p.r.transform.rotation = Quaternion.Euler(0, 0, angle);
        p.r.transform.localScale = new Vector3(from.x, from.y, 1);
        p.velocity = velocity; p.from = from; p.to = to; p.color = color;
        p.life = p.total = life;
        active.Add(p);
    }

    public void Glow(Vector2 pos, Color c, float size, float life = .25f, int order = 1) =>
        Emit(Soft, pos, c, life, Vector2.one * size, Vector2.one * size * 1.3f, default, 0, order);

    public void Shockwave(Vector2 pos, Color c, float radius, float life = .3f) =>
        Emit(Ring, pos, c, life, Vector2.one * .2f, Vector2.one * radius * 2);

    // Tia lửa dài bắn toé ra.
    public void Sparks(Vector2 pos, Color c, int count, float speed = 9)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 v = Random.insideUnitCircle * speed;
            float angle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
            float s = Random.Range(.12f, .26f);
            Emit(Square, pos, c, Random.Range(.2f, .45f), new Vector2(s * 2.5f, s * .6f), new Vector2(.05f, .05f), v, angle);
        }
    }

    // Sét ngoằn ngoèo đánh từ trên xuống.
    // life: thời gian sét còn trên màn hình; scale: độ to (1 = bình thường).
    public void Lightning(Vector2 target, float life = .22f, float scale = 1)
    {
        Vector2 prev = target + new Vector2(Random.Range(-1f, 1f), 7 * scale);
        for (int i = 1; i <= 7; i++)
        {
            Vector2 next = target + new Vector2(i == 7 ? 0 : Random.Range(-.6f, .6f) * scale, (7 - i) * scale);
            Segment(prev, next, new Color(.45f, .7f, 1f, .6f), .35f * scale, life);
            Segment(prev, next, Color.white, .1f * scale, life);
            // Nhánh rẽ nhỏ.
            if (scale > 1 && i % 2 == 0)
                Segment(next, next + new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(-.3f, .6f)) * scale,
                        new Color(.6f, .85f, 1f, .7f), .06f * scale, life * .7f);
            prev = next;
        }
        Glow(target, new Color(.5f, .8f, 1f, .9f), 2.5f * scale, life * 1.6f, 6);
        Shockwave(target, new Color(.7f, .9f, 1f), 1.2f * scale, life * 1.4f);
        // Vết cháy xém trên đất, tan chậm.
        Emit(Soft, target, new Color(.15f, .3f, .6f, .5f), life * 4, Vector2.one * 1.4f * scale, Vector2.one * 1.8f * scale,
             default, 0, 0);
    }

    void Segment(Vector2 a, Vector2 b, Color c, float width, float life = .22f)
    {
        Vector2 d = b - a;
        var size = new Vector2(d.magnitude + width * .5f, width);
        Emit(Square, (a + b) * .5f, c, life, size, new Vector2(size.x, 0), default,
             Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 7);
    }

    public void Clear()
    {
        foreach (var p in active) { p.r.gameObject.SetActive(false); pool.Push(p); }
        active.Clear();
    }

    void Update()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var p = active[i];
            p.life -= Time.deltaTime;
            if (p.life <= 0)
            {
                p.r.gameObject.SetActive(false);
                pool.Push(p);
                active.RemoveAt(i);
                continue;
            }
            float k = 1 - p.life / p.total;
            Vector2 s = Vector2.Lerp(p.from, p.to, k);
            p.r.transform.localScale = new Vector3(s.x, s.y, 1);
            p.r.transform.position += (Vector3)(p.velocity * Time.deltaTime);
            p.velocity *= .92f;
            var c = p.color;
            c.a *= 1 - k * k;
            p.r.color = c;
        }
    }
}