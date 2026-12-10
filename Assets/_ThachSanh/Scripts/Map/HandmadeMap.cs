using UnityEngine;

// Gắn vào vật gốc của một màn (phần tử trong Stage Roots) khi bạn tự vẽ map bằng Tilemap.
// Có component này thì game KHÔNG rải map tự động nữa, chỉ dùng map bạn vẽ.
// Khung vàng trong cửa sổ Scene là vùng người chơi được đi lại.
public class HandmadeMap : MonoBehaviour
{
    [Tooltip("Kích thước vùng chơi (đơn vị thế giới, 1 ô 32px = 1 đơn vị). Tâm là điểm xuất phát (0, 0)")]
    public Vector2 arenaSize = new Vector2(40, 40);
    [Tooltip("Màu nền phía ngoài map")]
    public Color outside = Color.black;

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, .85f, .2f, .9f);
        Gizmos.DrawWireCube(Vector3.zero, arenaSize);
        Gizmos.DrawWireSphere(Vector3.zero, .5f); // điểm xuất phát
    }
}
