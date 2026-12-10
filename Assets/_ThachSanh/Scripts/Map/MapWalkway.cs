using UnityEngine;

// Gắn vào cầu (hoặc lối đi) đặt tay trong cảnh. Đứng trong vùng này thì đi xuyên qua vực, ao được.
// Vùng hiện màu xanh lá trong cửa sổ Scene.
public class MapWalkway : MonoBehaviour
{
    [Tooltip("Kích thước lối đi (đơn vị thế giới)")]
    public Vector2 size = new Vector2(5, 1);
    [Tooltip("Dời tâm lối đi so với vật")]
    public Vector2 offset;

    public Rect Area => new Rect((Vector2)transform.position + offset - size / 2, size);

    // Tự khớp theo ảnh ngay khi thêm component; hoặc chuột phải tên component > "Khớp theo hình".
    void Reset() => FitToSprite();

    [ContextMenu("Khớp theo hình")]
    void FitToSprite()
    {
        var r = GetComponent<SpriteRenderer>();
        if (r == null) return;
        size = r.bounds.size;
        offset = r.bounds.center - transform.position;
        // Cầu ngang: chỉ mặt ván đi được, bỏ phần chân cột phía dưới.
        if (size.x > size.y) { offset.y += size.y * .3f; size.y *= .45f; }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(.2f, 1f, .4f, .9f);
        var a = Area;
        Gizmos.DrawWireCube(a.center, a.size);
    }
}
