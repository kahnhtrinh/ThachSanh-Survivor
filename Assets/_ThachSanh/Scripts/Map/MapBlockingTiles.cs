using UnityEngine;
using UnityEngine.Tilemaps;

// Gắn vào một lớp Tilemap: mọi ô vẽ trên lớp này đều chặn đường người chơi và quái
// (trừ chỗ có cầu MapWalkway). Dùng cho lớp vực, vách đá, tảng đá lớn.
[RequireComponent(typeof(Tilemap))]
public class MapBlockingTiles : MonoBehaviour
{
    public Tilemap Map => GetComponent<Tilemap>();
}
