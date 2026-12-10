using UnityEngine;

// Cần điều khiển ảo hiện dưới ngón tay, và bản đồ nhỏ hình tròn ở góc trên bên trái.
public partial class SanChanGame
{
    // ================= CẦN ĐIỀU KHIỂN =================
    // ReadMove ghi lại điểm chạm đầu (joyFrom) và vị trí ngón tay hiện tại (joyTo), tính bằng pixel màn hình.
    bool joyOn;
    Vector2 joyFrom, joyTo;
    const float JoyRadius = 34; // đơn vị giao diện (màn rộng 360)

    void DrawJoystick()
    {
        if (!joyOn) return;
        float s = Screen.width / 360f;
        // Toạ độ Input System tính từ dưới lên, giao diện IMGUI tính từ trên xuống.
        Vector2 a = new Vector2(joyFrom.x / s, (Screen.height - joyFrom.y) / s);
        Vector2 b = new Vector2(joyTo.x / s, (Screen.height - joyTo.y) / s);
        Vector2 d = Vector2.ClampMagnitude(b - a, JoyRadius);
        float push = d.magnitude / JoyRadius;

        var ring = new Rect(a.x - JoyRadius, a.y - JoyRadius, JoyRadius * 2, JoyRadius * 2);
        Panel(ring, new Color(0, 0, 0, .25f), JoyRadius);
        Panel(ring, new Color(Gold.r, Gold.g, Gold.b, .35f + .3f * push), JoyRadius, 2);
        // Vạch chỉ hướng từ tâm tới núm.
        for (int i = 1; i <= 3; i++)
        {
            Vector2 c = a + d * i / 4f;
            Panel(new Rect(c.x - 2, c.y - 2, 4, 4), new Color(1, 1, 1, .25f * push), 2);
        }
        var knob = new Rect(a.x + d.x - 14, a.y + d.y - 14, 28, 28);
        Tinted(Grow(knob, 8), soft, new Color(1f, .75f, .35f, .3f * push));
        Panel(knob, new Color(Cream.r, Cream.g, Cream.b, .75f), 14);
        Panel(knob, Gold, 14, 2);
    }

    // ================= BẢN ĐỒ NHỎ =================
    // Vẽ sẵn hình nền của từng màn một lần (vách, vực, cầu, đá, cây), sau đó mỗi khung chỉ chấm vị trí.
    const int MiniPx = 96;          // độ phân giải ảnh nền
    const float MiniWorld = 44;     // ảnh nền phủ 44 x 44 đơn vị quanh tâm map
    Texture2D[] miniTex;

    Texture2D MinimapTexture()
    {
        if (miniTex == null || miniTex.Length != stages.Length) miniTex = new Texture2D[stages.Length];
        if (miniTex[stageIndex] != null) return miniTex[stageIndex];

        bool forest = stageIndex == 0;
        Color ground = forest ? new Color(.2f, .36f, .25f) : new Color(.45f, .36f, .3f);
        Color solid = forest ? new Color(.07f, .17f, .1f) : new Color(.27f, .22f, .21f);
        Color hole = new Color(.04f, .03f, .06f);
        Color wood = new Color(.62f, .43f, .22f);

        var tex = new Texture2D(MiniPx, MiniPx, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[MiniPx * MiniPx];
        float half = MiniPx / 2f;
        for (int y = 0; y < MiniPx; y++)
            for (int x = 0; x < MiniPx; x++)
            {
                // Ảnh tròn: điểm ngoài vòng thì trong suốt.
                float r = new Vector2(x + .5f - half, y + .5f - half).magnitude;
                if (r > half) { px[y * MiniPx + x] = Color.clear; continue; }
                Vector2 w = new Vector2((x + .5f) / MiniPx - .5f, (y + .5f) / MiniPx - .5f) * MiniWorld;
                Color c;
                if (bounded && (Mathf.Abs(w.x) > arenaHalf.x || Mathf.Abs(w.y) > arenaHalf.y)) c = hole;
                else if (OnWalkway(w)) c = wood;
                else if (TileBlocks(w, 0)) c = hole;
                else if (InsideObstacle(w, 0)) c = solid;
                else c = ground;
                c.a = .88f;
                px[y * MiniPx + x] = c;
            }
        tex.SetPixels(px);
        tex.Apply();
        return miniTex[stageIndex] = tex;
    }

    // Đổi toạ độ thế giới sang toạ độ trên bản đồ nhỏ (tâm center, bán kính radius).
    Vector2 MiniPoint(Vector2 world, Vector2 center, float radius)
    {
        Vector2 p = world / (MiniWorld / 2) * radius;
        if (p.magnitude > radius - 3) p = p.normalized * (radius - 3); // ra ngoài thì ghim ở mép
        return center + new Vector2(p.x, -p.y);
    }

    void Dot(Vector2 at, float size, Color c) => Panel(new Rect(at.x - size / 2, at.y - size / 2, size, size), c, size / 2);

    void DrawMinimap(Vector2 center, float radius)
    {
        float t = Time.unscaledTime;
        var box = new Rect(center.x - radius, center.y - radius, radius * 2, radius * 2);
        Panel(Grow(box, 3), new Color(.05f, .02f, .03f, .85f), radius + 3);
        GUI.DrawTexture(box, MinimapTexture());

        // Vùng camera đang thấy.
        float camH = cam.orthographicSize, camW = camH * cam.aspect;
        Vector2 cc = MiniPoint(cam.transform.position, center, radius);
        float k = radius / (MiniWorld / 2);
        Panel(new Rect(cc.x - camW * k, cc.y - camH * k, camW * 2 * k, camH * 2 * k), new Color(1, 1, 1, .25f), 3, 1);

        // Quái thường chấm đỏ nhỏ (giới hạn số chấm cho nhẹ máy), yêu tướng cam, rương vàng.
        int shown = 0;
        foreach (var e in enemies)
        {
            if (e.boss || e.hp <= 0) continue;
            if (e.elite) Dot(MiniPoint(e.r.transform.position, center, radius), 5, new Color(1f, .6f, .15f));
            else if (shown++ < 80) Dot(MiniPoint(e.r.transform.position, center, radius), 2.5f, new Color(1f, .3f, .3f, .7f));
        }
        foreach (var c in chests)
            if (c != null) Dot(MiniPoint(c.transform.position, center, radius), 5 + Mathf.Sin(t * 6), Gold);
        if (boss != null && boss.hp > 0)
        {
            Vector2 bp = MiniPoint(boss.r.transform.position, center, radius);
            Dot(bp, 10 + 2 * Mathf.Sin(t * 8), new Color(.9f, .2f, .3f, .5f));
            Dot(bp, 7, new Color(.75f, .3f, 1f));
        }
        Vector2 hp0 = MiniPoint(hero.transform.position, center, radius);
        Dot(hp0, 9, new Color(0, 0, 0, .6f));
        Dot(hp0, 6, Cream);

        Panel(Grow(box, 3), GoldDim, radius + 3, 2);
    }
}
