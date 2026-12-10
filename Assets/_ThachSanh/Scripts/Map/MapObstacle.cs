using UnityEngine;

// Gắn vào vật thể đặt tay trong cảnh để nó chặn đường người chơi và quái.
// Vùng chặn là hình elip, hiện màu đỏ trong cửa sổ Scene để dễ chỉnh.
public class MapObstacle : MonoBehaviour
{
    [Tooltip("Bán kính vùng chặn theo chiều ngang và dọc (đơn vị thế giới)")]
    public Vector2 radius = new Vector2(1, .6f);
    [Tooltip("Dời tâm vùng chặn, ví dụ xuống chân vật thể")]
    public Vector2 offset = new Vector2(0, -.3f);

    public Vector2 Center => (Vector2)transform.position + offset;

    // Tự khớp theo ảnh ngay khi thêm component; hoặc chuột phải tên component > "Khớp theo hình".
    void Reset() => FitToSprite();

    [ContextMenu("Khớp theo hình")]
    void FitToSprite()
    {
        var r = GetComponent<SpriteRenderer>();
        if (r == null) return;
        radius = (Vector2)r.bounds.extents * .8f;
        offset = r.bounds.center - transform.position;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1, .2f, .2f, .8f);
        Vector3 prev = Vector3.zero;
        for (int i = 0; i <= 32; i++)
        {
            float a = i * Mathf.PI * 2 / 32;
            Vector3 p = Center + new Vector2(Mathf.Cos(a) * radius.x, Mathf.Sin(a) * radius.y);
            if (i > 0) Gizmos.DrawLine(prev, p);
            prev = p;
        }
    }
}
