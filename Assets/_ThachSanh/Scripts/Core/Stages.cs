using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Các màn chơi. Thêm màn mới chỉ cần khai báo thêm một Stage trong SetupStages.
public partial class SanChanGame
{
    [Tooltip("Bật để chơi thử mọi màn mà không cần mở khoá")]
    public bool unlockAllStages;

    // Đồ tuỳ chỉnh: bạn tự chọn ảnh, số lượng, cỡ, có chặn đường không, có đặt quanh miệng vực không.
    [System.Serializable]
    public class CustomProp
    {
        [Tooltip("Ghi chú cho dễ nhớ, ví dụ: cửa hang nhỏ")] public string note;
        public Sprite sprite;
        [Range(0, 100)] public int count = 6;
        [Range(1, 3)] public int scale = 1;
        [Tooltip("Chặn đường người chơi và quái")] public bool blocks = true;
        [Tooltip("Độ lớn vùng chặn so với ảnh")] [Range(.2f, 1f)] public float blockSize = .7f;
        [Tooltip("Đặt quanh miệng vực thay vì rải ngẫu nhiên")] public bool nearPits;
        [Tooltip("Thứ tự vẽ: số lớn vẽ đè lên số nhỏ. Nhân vật là 5")] public int order = -14;
    }

    [Header("Đặt tay trong cảnh (tuỳ chọn)")]
    [Tooltip("Mỗi màn một GameObject gốc chứa đồ bạn tự đặt. Chỉ màn đang chơi được bật")]
    public GameObject[] stageRoots = new GameObject[2];

    // Ảnh map lấy từ bộ asset có sẵn. Phần tử 0 = Rừng Đa, 1 = Hang Đại Bàng. Để trống thì dùng nền vẽ bằng code.
    // Các ảnh nên import với Pixels Per Unit = 32, Filter Mode = Point.
    [System.Serializable]
    public class StageArt
    {
        [Tooltip("Ô nền lát kín (Mesh Type = Full Rect)")] public Sprite groundTile;
        [Tooltip("Mảng đất màu lớn rải trên nền")] public Sprite[] patches;
        [Tooltip("Hố sâu, vực: chặn đường đi")] public Sprite[] pits;
        [Tooltip("Ao nước: chặn đường đi, không có chông bên trong")] public Sprite[] ponds;
        [Tooltip("Chông đá mọc trong lòng hố")] public Sprite[] pitSpikes;
        [Tooltip("Tảng đá lớn: chặn đường đi")] public Sprite[] rocks;
        [Tooltip("Pha lê, mọc thành cụm")] public Sprite[] crystals;
        [Tooltip("Cỏ, sỏi, nấm nhỏ")] public Sprite[] smallProps;
        [Tooltip("Đồ bạn tự thêm: cửa hang, cột đá, xương thú...")] public CustomProp[] customProps;

        [Header("Giới hạn vùng chơi")]
        [Tooltip("Ảnh viền bao quanh vùng chơi (vien_hang). Để trống = map không giới hạn")]
        public Texture2D arenaBorder;
        [Tooltip("Kích thước vùng chơi bên trong viền (đơn vị thế giới)")]
        public Vector2 arenaSize = new Vector2(40, 40);
        [Tooltip("Độ dày viền trong ảnh, tính bằng pixel: trái, phải, trên, dưới")]
        public Vector4 borderPixels = new Vector4(48, 48, 116, 48);
        [Range(0, 80)] public int patchCount = 30;
        [Range(0, 30)] public int pitCount = 14;
        [Range(0, 120)] public int rockCount = 45;
        [Range(0, 60)] public int crystalClusters = 25;
        [Range(0, 600)] public int smallCount = 350;
    }

    [Header("Ảnh map (tuỳ chọn)")]
    public StageArt[] stageArt = new StageArt[2];

    class Stage
    {
        public string Name, Subtitle, BossName, BossShort, BossTitle, LockHint;
        public Color Ground, Scatter, Rock;
        public Sprite[] Art;          // 0 thường, 1 nhanh, 2 trâu, 3 boss, 4 yêu tướng
        public BossMove[] Moves;      // các chiêu boss được dùng
        public float HpScale = 1, PowerScale = 1, GoldScale = 1;
        public bool Swoop;            // quái nhanh lao bổ nhào theo nhịp
        public Color EliteTint = Color.white;
        public int Stars;
    }

    Stage[] stages;
    int stageIndex;
    bool stageSelect;
    Stage S => stages[stageIndex];

    void SetupStages(Sprite imp)
    {
        stages = new[]
        {
            new Stage
            {
                Name = "Rừng Đa Cổ Thụ", Subtitle = "Đêm canh miếu", BossName = "Chằn Tinh", BossShort = "CHẰN TINH",
                BossTitle = "Yêu tinh gốc đa, mỗi năm đòi một mạng người",
                Ground = new Color(.07f, .13f, .12f), Scatter = new Color(.16f, .3f, .22f), Rock = new Color(.12f, .22f, .17f),
                Art = new[] { imp, PixelArt.Bat, PixelArt.Golem, bossSprite, PixelArt.Elite },
                Moves = new[] { BossMove.Dash, BossMove.Spit, BossMove.PoisonRain, BossMove.Summon },
                Stars = 1
            },
            new Stage
            {
                Name = "Hang Đại Bàng", Subtitle = "Cứu công chúa", BossName = "Đại Bàng Tinh", BossShort = "ĐẠI BÀNG",
                BossTitle = "Chúa tể trời cao, kẻ cắp công chúa",
                LockHint = "Hạ Chằn Tinh để mở khoá",
                Ground = new Color(.15f, .11f, .1f), Scatter = new Color(.3f, .24f, .2f), Rock = new Color(.24f, .2f, .19f),
                Art = new[] { PixelArt.Crow, PixelArt.Hawk, PixelArt.Golem, PixelArt.Eagle, PixelArt.Hawk },
                Moves = new[] { BossMove.Feathers, BossMove.Dive, BossMove.Tornado, BossMove.SummonHawks },
                HpScale = 1.7f, PowerScale = 1.3f, GoldScale = 1.6f, Swoop = true,
                EliteTint = new Color(1f, .78f, .35f), Stars = 3
            },
        };
    }

    bool Unlocked(int i) => i == 0 || unlockAllStages || PlayerPrefs.GetInt("cleared" + (i - 1), 0) == 1;

    void MarkCleared()
    {
        PlayerPrefs.SetInt("cleared" + stageIndex, 1);
        PlayerPrefs.Save();
    }

    void StartStage(int i)
    {
        stageIndex = i;
        stageSelect = false;
        intro = false;
        Restart();
        BeginStageIntro();
    }

    // Trang trí nền theo màn. Có ảnh map thì dùng ảnh, không thì vẽ bằng hình tròn.
    void BuildScenery()
    {
        bounded = false;
        arenaHalf = new Vector2(45, 45);
        // Map tự vẽ: không rải gì thêm, chỉ lấy giới hạn vùng chơi.
        if (handmade != null)
        {
            bounded = true;
            arenaHalf = handmade.arenaSize / 2;
            cam.backgroundColor = handmade.outside;
            return;
        }
        var art = stageArt != null && stageIndex < stageArt.Length ? stageArt[stageIndex] : null;
        if (art != null && art.groundTile != null)
        {
            cam.backgroundColor = Color.black;
            BuildFromArt(art);
            return;
        }
        cam.backgroundColor = S.Ground;
        for (int i = 0; i < 500; i++)
            Make("Scatter", circle, S.Scatter, new Vector2(Random.Range(-40f, 40f), Random.Range(-40f, 40f)), Random.Range(.1f, .35f), -10);
        int rocks = stageIndex == 0 ? 60 : 160;
        for (int i = 0; i < rocks; i++)
        {
            var at = new Vector2(Random.Range(-40f, 40f), Random.Range(-40f, 40f));
            float size = Random.Range(.6f, stageIndex == 0 ? 1.4f : 2.2f);
            Make("RockShadow", circle, new Color(0, 0, 0, .25f), at + new Vector2(.1f, -.15f), size, -9);
            Make("Rock", circle, S.Rock, at, size, -9);
        }
        if (stageIndex == 1)
            for (int i = 0; i < 80; i++) // lông vũ rơi rải rác
            {
                var f = Make("Feather", PixelArt.Feather, Color.white,
                             new Vector2(Random.Range(-40f, 40f), Random.Range(-40f, 40f)), .45f, -8);
                f.color = new Color(1, 1, 1, .35f);
                f.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            }
    }

    // Vật cản hình elip: người chơi và quái bị đẩy ra ngoài.
    struct Obstacle { public Vector2 c, r; }

    // Vùng chơi: bounded = có viền bao quanh, arenaHalf = nửa kích thước bên trong.
    bool bounded;
    Vector2 arenaHalf = new Vector2(45, 45);

    // Giữ một điểm (bán kính radius) nằm trong vùng chơi.
    Vector2 KeepInside(Vector2 p, float radius)
    {
        if (!bounded) return p;
        return new Vector2(Mathf.Clamp(p.x, -arenaHalf.x + radius, arenaHalf.x - radius),
                           Mathf.Clamp(p.y, -arenaHalf.y + radius, arenaHalf.y - radius));
    }

    // Camera đi theo người chơi nhưng không lùi quá xa ra ngoài viền.
    Vector2 CameraTarget(Vector2 me)
    {
        if (!bounded) return me;
        float h = cam.orthographicSize, w = h * cam.aspect;
        float mx = Mathf.Max(0, arenaHalf.x + 1.5f - w), my = Mathf.Max(0, arenaHalf.y + 1.5f - h);
        return new Vector2(Mathf.Clamp(me.x, -mx, mx), Mathf.Clamp(me.y, -my, my));
    }

    // Dựng viền 9 mảnh: các cạnh được lát lặp lại, góc giữ nguyên. Bên ngoài phủ tối.
    void BuildArena(StageArt art)
    {
        bounded = true;
        arenaHalf = art.arenaSize / 2;
        const float ppu = 32;
        var px = art.borderPixels; // trái, phải, trên, dưới
        var tex = art.arenaBorder;
        tex.filterMode = FilterMode.Point;
        var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), ppu, 0,
                                   SpriteMeshType.FullRect, new Vector4(px.x, px.w, px.y, px.z)); // Unity: trái, dưới, phải, trên
        var border = new GameObject("ArenaBorder").AddComponent<SpriteRenderer>();
        border.transform.SetParent(world);
        border.sprite = sprite;
        border.drawMode = SpriteDrawMode.Tiled;
        border.size = art.arenaSize + new Vector2(px.x + px.y, px.z + px.w) / ppu;
        border.transform.position = new Vector2(px.y - px.x, px.z - px.w) / ppu / 2;
        border.sortingOrder = 2;

        // Bốn tấm đen lớn che phần bên ngoài viền.
        float far = 60;
        Dark(new Vector2(0, arenaHalf.y + px.z / ppu + far / 2 - .05f), new Vector2(300, far));
        Dark(new Vector2(0, -arenaHalf.y - px.w / ppu - far / 2 + .05f), new Vector2(300, far));
        Dark(new Vector2(arenaHalf.x + px.y / ppu + far / 2 - .05f, 0), new Vector2(far, 300));
        Dark(new Vector2(-arenaHalf.x - px.x / ppu - far / 2 + .05f, 0), new Vector2(far, 300));
    }

    void Dark(Vector2 at, Vector2 size)
    {
        var r = Make("Darkness", fx.Square, Color.white, at, 1, 2);
        r.color = new Color(.035f, .035f, .04f);
        r.transform.localScale = new Vector3(size.x, size.y, 1);
    }
    readonly List<Obstacle> obstacles = new List<Obstacle>();
    readonly List<Vector2> pitCenters = new List<Vector2>(), pitSizes = new List<Vector2>();

    Vector2 PitRadius(Vector2 center)
    {
        int i = pitCenters.IndexOf(center);
        return i >= 0 ? pitSizes[i] : Vector2.one * 3;
    }

    // Bật đồ đặt tay của màn đang chơi và lấy các vật cản trong đó.
    readonly List<Rect> walkways = new List<Rect>();

    HandmadeMap handmade;
    readonly List<Tilemap> blockingTiles = new List<Tilemap>();

    void ActivateHandPlaced()
    {
        walkways.Clear();
        blockingTiles.Clear();
        handmade = null;
        // Tắt mọi map tự dựng không thuộc màn đang chơi, kể cả map chưa gắn vào Stage Roots.
        GameObject current = stageRoots != null && stageIndex < stageRoots.Length ? stageRoots[stageIndex] : null;
        foreach (var map in Object.FindObjectsByType<HandmadeMap>(FindObjectsSortMode.None))
            if (map.gameObject != current) map.gameObject.SetActive(false);
        if (stageRoots == null) return;
        for (int i = 0; i < stageRoots.Length; i++)
        {
            if (stageRoots[i] == null) continue;
            bool on = i == stageIndex;
            stageRoots[i].SetActive(on);
            if (!on) continue;
            foreach (var o in stageRoots[i].GetComponentsInChildren<MapObstacle>())
                obstacles.Add(new Obstacle { c = o.Center, r = o.radius });
            foreach (var w in stageRoots[i].GetComponentsInChildren<MapWalkway>())
                walkways.Add(w.Area);
            foreach (var t in stageRoots[i].GetComponentsInChildren<MapBlockingTiles>())
                blockingTiles.Add(t.Map);
            handmade = stageRoots[i].GetComponent<HandmadeMap>();
            // Đá lớn trong hang: vẽ đè lên nhân vật và mờ đi khi đi ra sau, giống tán cây ở rừng.
            var rocks = stageRoots[i].transform.Find("DaLon");
            if (rocks != null && rocks.GetComponent<TanCayMo>() == null)
                rocks.gameObject.AddComponent<TanCayMo>().raiseOrder = 330;
            FixEdgeFog(stageRoots[i].transform);
        }
    }

    // Sương tối ở mép map hang cũ chỉ dài 10 đơn vị và có gốc ở giữa dải, nên phủ tới khoảng 21 là hết.
    // Camera nhìn được tới 21,5 (khi boss xuất hiện còn xa hơn), lộ ra một vệt nền sáng ở viền.
    // Sửa lúc chạy: giữ nguyên chỗ sương bắt đầu, đổi sang dải có gốc ở mép trong và kéo dài 40 đơn vị ra ngoài.
    static Sprite edgeFog;
    const float EdgeFogLength = 40, EdgeFogRamp = 5; // dài 40, mờ dần trong 5 đơn vị đầu rồi tối hẳn

    static Sprite EdgeFogSprite()
    {
        if (edgeFog != null) return edgeFog;
        var tex = new Texture2D(4, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[4 * 64];
        for (int y = 0; y < 64; y++)
        {
            float d = y / 63f * EdgeFogLength;                       // khoảng cách từ mép trong
            float a = Mathf.SmoothStep(0, .95f, d / EdgeFogRamp);    // trong suốt -> gần đen
            for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color(8 / 255f, 7 / 255f, 10 / 255f, a);
        }
        tex.SetPixels(px);
        tex.Apply();
        // Gốc ở đáy dải (0.5, 0); 64 điểm ảnh = 1 đơn vị nên dài thật = localScale.y.
        return edgeFog = Sprite.Create(tex, new Rect(0, 0, 4, 64), new Vector2(.5f, 0), 64);
    }

    void FixEdgeFog(Transform root)
    {
        foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r.name != "Suong" || r.sprite == null || r.sprite.pivot.y < 1) continue; // map rừng đã đúng, bỏ qua
            var t = r.transform;
            float length = r.sprite.bounds.size.y * t.localScale.y;
            t.position -= t.up * (length / 2); // dời gốc về mép trong cũ của dải sương
            r.sprite = EdgeFogSprite();
            t.localScale = new Vector3(t.localScale.x, EdgeFogLength, 1);
        }
    }

    void BuildFromArt(StageArt art)
    {
        if (art.arenaBorder != null) BuildArena(art);
        // Số lượng trong Inspector tính cho map vô tận 90x90; vùng nhỏ hơn thì giảm theo diện tích.
        float density = bounded ? Mathf.Clamp(art.arenaSize.x * art.arenaSize.y / 8100f * 1.6f, .2f, 1f) : 1;
        int patchCount = Mathf.RoundToInt(art.patchCount * density), pitCount = Mathf.Max(1, Mathf.RoundToInt(art.pitCount * density));
        int rockCount = Mathf.RoundToInt(art.rockCount * density), clusterCount = Mathf.RoundToInt(art.crystalClusters * density);
        int smallCount = Mathf.RoundToInt(art.smallCount * density);
        var ground = new GameObject("Ground").AddComponent<SpriteRenderer>();
        ground.transform.SetParent(world);
        ground.sprite = art.groundTile;
        ground.drawMode = SpriteDrawMode.Tiled;
        ground.size = new Vector2(200, 200);
        ground.sortingOrder = -20;

        // 1. Mảng đất màu, phóng to 2 lần cho thành vùng rộng.
        for (int i = 0; i < patchCount && Has(art.patches); i++)
            Place(Pick(art.patches), RandomSpot(0), -19, 2);

        // 2. Hố sâu và ao, cách xa nhau và xa chỗ xuất phát. Quanh miệng hố có đá và pha lê.
        var taken = pitCenters;
        pitCenters.Clear(); pitSizes.Clear();
        for (int i = 0; i < pitCount; i++)
        {
            bool pond = Has(art.ponds) && (!Has(art.pits) || Random.Range(0f, 1f) < .25f);
            var sprite = pond ? Pick(art.ponds) : Has(art.pits) ? Pick(art.pits) : null;
            if (sprite == null) break;
            Vector2 at = Vector2.zero;
            for (int tries = 0; tries < 30; tries++)
            {
                at = RandomSpot(9);
                if (taken.TrueForAll(p => Vector2.Distance(p, at) > 13)) break;
            }
            taken.Add(at);
            int scale = sprite.bounds.size.x <= 6.5f ? 2 : 1;
            Vector2 size = (Vector2)sprite.bounds.size * scale;
            pitSizes.Add(size * .4f);
            Place(sprite, at, -18, scale);
            obstacles.Add(new Obstacle { c = at, r = size * .4f });

            if (!pond && Has(art.pitSpikes))
                for (int k = 0; k < Random.Range(2, 5); k++)
                    Place(Pick(art.pitSpikes), at + Vector2.Scale(Random.insideUnitCircle, size * .25f), -17, 1);

            // Viền miệng hố.
            for (int k = 0; k < Random.Range(3, 7) && Has(art.rocks); k++)
            {
                float a = Random.Range(0f, Mathf.PI * 2);
                AddRock(Pick(art.rocks), at + new Vector2(Mathf.Cos(a) * size.x * .5f, Mathf.Sin(a) * size.y * .5f));
            }
            if (Has(art.crystals)) CrystalCluster(art.crystals, at + new Vector2(size.x * .45f, -size.y * .4f));
        }

        // 3. Đồ tuỳ chỉnh.
        if (art.customProps != null)
            foreach (var cp in art.customProps)
            {
                if (cp == null || cp.sprite == null) continue;
                for (int k = 0; k < cp.count; k++)
                {
                    Vector2 at;
                    if (cp.nearPits && taken.Count > 0)
                    {
                        float a = Random.Range(0f, Mathf.PI * 2);
                        Vector2 rim = taken[Random.Range(0, taken.Count)];
                        Vector2 rr = PitRadius(rim) * 1.25f;
                        at = rim + new Vector2(Mathf.Cos(a) * rr.x, Mathf.Sin(a) * rr.y);
                    }
                    else at = RandomSpot(5);
                    if (Blocked(at)) continue;
                    Vector2 size = (Vector2)cp.sprite.bounds.size * cp.scale;
                    Place(cp.sprite, at, cp.order, cp.scale);
                    if (cp.blocks)
                        obstacles.Add(new Obstacle { c = at - new Vector2(0, size.y * .15f), r = size * cp.blockSize * .5f });
                }
            }

        // 4. Đá rải rác, cụm pha lê, cỏ sỏi.
        for (int i = 0; i < rockCount && Has(art.rocks); i++) AddRock(Pick(art.rocks), RandomSpot(4));
        for (int i = 0; i < clusterCount && Has(art.crystals); i++) CrystalCluster(art.crystals, RandomSpot(3));
        for (int i = 0; i < smallCount && Has(art.smallProps); i++)
        {
            var at = RandomSpot(0);
            if (!Blocked(at)) Place(Pick(art.smallProps), at, -15, 1);
        }
    }

    static bool Has(Sprite[] list) => list != null && list.Length > 0 && list[0] != null;
    static Sprite Pick(Sprite[] list) => list[Random.Range(0, list.Length)];

    Vector2 RandomSpot(float clear)
    {
        Vector2 half = arenaHalf - Vector2.one * 1.5f;
        Vector2 at;
        do at = new Vector2(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y)); while (at.magnitude < clear);
        return at;
    }

    SpriteRenderer Place(Sprite sprite, Vector2 at, int order, int scale)
    {
        var r = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(world);
        r.transform.position = at;
        r.transform.localScale = new Vector3(scale, scale, 1); // phóng số nguyên để điểm ảnh không bị méo
        r.sprite = sprite;
        r.sortingOrder = order;
        r.flipX = Random.Range(0, 2) == 0;
        return r;
    }

    // Đá lớn: phần chân đá là vật cản.
    void AddRock(Sprite sprite, Vector2 at)
    {
        if (at.magnitude < 3.5f || Blocked(at)) return;
        Vector2 size = sprite.bounds.size;
        Place(sprite, at, -14, 1);
        if (size.x > 1.2f)
            obstacles.Add(new Obstacle { c = at - new Vector2(0, size.y * .25f), r = new Vector2(size.x * .38f, size.y * .2f) });
    }

    void CrystalCluster(Sprite[] crystals, Vector2 center)
    {
        for (int k = 0; k < Random.Range(3, 6); k++)
        {
            var at = center + Random.insideUnitCircle * 1.1f;
            if (!Blocked(at)) Place(Pick(crystals), at, -13, 1);
        }
    }

    // Điểm này có nằm trong vật cản nào không (dùng khi rải đồ trang trí).
    bool Blocked(Vector2 p)
    {
        if (OnWalkway(p)) return true; // không mọc cỏ đá trên cầu
        foreach (var o in obstacles)
        {
            Vector2 d = new Vector2((p.x - o.c.x) / o.r.x, (p.y - o.c.y) / o.r.y);
            if (d.magnitude < 1.05f) return true;
        }
        return false;
    }

    // Đẩy một điểm (bán kính radius) ra khỏi mọi vật cản.
    bool OnWalkway(Vector2 p)
    {
        foreach (var w in walkways) if (w.Contains(p)) return true;
        return false;
    }

    bool InsideObstacle(Vector2 p, float radius)
    {
        foreach (var o in obstacles)
        {
            Vector2 r = o.r + Vector2.one * radius;
            if (new Vector2((p.x - o.c.x) / r.x, (p.y - o.c.y) / r.y).magnitude < 1) return true;
        }
        return false;
    }

    // Di chuyển có cầu: đang ở trên cầu mà bước lệch xuống vực thì đứng lại (trượt theo trục còn đi được).
    Vector2 MoveWithBridges(Vector2 from, Vector2 to, float radius)
    {
        if (walkways.Count == 0 || !OnWalkway(from)) return PushOut(to, radius);
        if (OnWalkway(to) || !InsideObstacle(to, radius)) return OnWalkway(to) ? to : PushOut(to, radius);
        var slideX = new Vector2(to.x, from.y);
        if (OnWalkway(slideX)) return slideX;
        var slideY = new Vector2(from.x, to.y);
        if (OnWalkway(slideY)) return slideY;
        return from;
    }

    Vector2 PushOut(Vector2 p, float radius)
    {
        if (OnWalkway(p)) return p; // đang đứng trên cầu: đi qua vực được
        foreach (var o in obstacles)
        {
            Vector2 r = o.r + Vector2.one * radius;
            Vector2 d = new Vector2((p.x - o.c.x) / r.x, (p.y - o.c.y) / r.y);
            float len = d.magnitude;
            if (len >= 1) continue;
            d = len < .001f ? Vector2.up : d / len;
            p = o.c + Vector2.Scale(d, r);
        }
        return p;
    }

    // ----- Va chạm với lớp Tilemap chặn đường -----

    // Có ô chặn nào dưới vòng tròn (tâm p, bán kính r) không. Đứng trên cầu thì không tính.
    bool TileBlocks(Vector2 p, float r)
    {
        if (blockingTiles.Count == 0 || OnWalkway(p)) return false;
        foreach (var map in blockingTiles)
        {
            if (map.HasTile(map.WorldToCell(p + new Vector2(r, 0))) || map.HasTile(map.WorldToCell(p - new Vector2(r, 0))) ||
                map.HasTile(map.WorldToCell(p + new Vector2(0, r))) || map.HasTile(map.WorldToCell(p - new Vector2(0, r))))
                return true;
        }
        return false;
    }

    // Đi từ from tới to; vướng ô chặn thì trượt dọc theo (thử riêng trục X, rồi trục Y), không được thì đứng yên.
    Vector2 SlideTiles(Vector2 from, Vector2 to, float r)
    {
        if (!TileBlocks(to, r)) return to;
        var onlyX = new Vector2(to.x, from.y);
        if (!TileBlocks(onlyX, r)) return onlyX;
        var onlyY = new Vector2(from.x, to.y);
        if (!TileBlocks(onlyY, r)) return onlyY;
        return from;
    }
}