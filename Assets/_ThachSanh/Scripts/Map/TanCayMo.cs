using UnityEngine;

// Gắn vào nhóm cây. Tán cây được vẽ trên nhân vật, nên khi Thạch Sanh đi phía sau một cây,
// tán cây đó mờ dần để vẫn thấy nhân vật và quái bên dưới.
public class TanCayMo : MonoBehaviour
{
    // Mọi nhóm cây đang có trong cảnh, để game hỏi "chỗ này có bị tán cây che không".
    static readonly System.Collections.Generic.List<TanCayMo> all = new System.Collections.Generic.List<TanCayMo>();

    [Range(0, 1)] public float fadedAlpha = .45f;
    [Tooltip("Cộng thêm vào Order in Layer của mọi hình con lúc bắt đầu, để chúng vẽ đè lên nhân vật (dùng cho đá lớn)")]
    public int raiseOrder = 0;
    SpriteRenderer[] trees;
    float[] alpha;
    SanChanGame game;

    void Start()
    {
        trees = GetComponentsInChildren<SpriteRenderer>();
        // Giữ nguyên thứ tự đá chồng lên nhau như lúc vẽ map, chỉ đẩy cả nhóm lên trên nhân vật.
        foreach (var t in trees) t.sortingOrder += raiseOrder;
        alpha = new float[trees.Length];
        for (int i = 0; i < alpha.Length; i++) alpha[i] = 1;
        game = FindFirstObjectByType<SanChanGame>();
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    // Điểm p (bán kính pad) có nằm dưới tán cây nào đang bật không.
    public static bool Covers(Vector2 p, float pad)
    {
        foreach (var g in all)
        {
            if (g.trees == null || !g.isActiveAndEnabled) continue;
            foreach (var t in g.trees)
                if (t != null && Under(t.bounds, p, pad)) return true;
        }
        return false;
    }

    static bool Under(Bounds b, Vector2 p, float pad) =>
        p.x > b.min.x + .2f - pad && p.x < b.max.x - .2f + pad && p.y > b.min.y + .3f - pad && p.y < b.max.y + pad;

    void LateUpdate()
    {
        if (game == null || !game.HasHero) return;
        Vector2 hero = game.HeroPos;
        bool hasBoss = game.HasBoss;
        Vector2 boss = hasBoss ? game.BossPos : Vector2.zero;
        float bossPad = hasBoss ? game.BossRadius : 0;
        for (int i = 0; i < trees.Length; i++)
        {
            var b = trees[i].bounds;
            // Nhân vật (hoặc boss, vì boss to) nằm trong khung ảnh cây, phía trên gốc cây thì coi như bị tán che.
            bool behind = Under(b, hero, 0) || (hasBoss && Under(b, boss, bossPad));
            float target = behind ? fadedAlpha : 1;
            if (Mathf.Approximately(alpha[i], target)) continue;
            alpha[i] = Mathf.MoveTowards(alpha[i], target, Time.deltaTime * 4);
            var c = trees[i].color; c.a = alpha[i]; trees[i].color = c;
        }
    }
}