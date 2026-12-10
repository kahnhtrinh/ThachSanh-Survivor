using UnityEngine;
using UnityEngine.InputSystem;

// Toàn bộ giao diện, phong cách sơn mài: nền đỏ thẫm, viền vàng, hoa văn hình thoi ở góc.
// Vẽ trên khung rộng 360 đơn vị rồi phóng theo màn hình.
public partial class SanChanGame
{
    static readonly Color Lacquer = new Color(.2f, .07f, .09f, .97f);
    static readonly Color Red = new Color(.72f, .16f, .14f);
    static readonly Color Gold = new Color(1f, .8f, .36f);
    static readonly Color GoldDim = new Color(.85f, .66f, .36f);
    static readonly Color Jade = new Color(.36f, .95f, .76f);
    static readonly Color Blood = new Color(.92f, .24f, .3f);
    static readonly Color Cream = new Color(1f, .95f, .86f);
    static readonly Color Outline = new Color(.08f, .02f, .03f);

    // Ảnh giao diện từ bộ có sẵn (kéo vào Inspector). Để trống thì dùng khung vẽ bằng code.
    [Header("Ảnh giao diện (tuỳ chọn)")]
    public Texture2D panelImage;    // khung bảng, thẻ
    public Texture2D buttonImage;   // nút bấm lớn
    public Texture2D barImage;      // khung thanh máu
    [Tooltip("Số pixel ở viền ảnh giữ nguyên khi kéo giãn (9-slice)")]
    public int imageBorder = 16;

    GUIStyle label, sliced;
    Texture2D[] icons;
    Texture2D gradient, diamond, soft, rays, sheen;
    float ghostHp = 100, shopFlash;
    int shopFlashRow = -1;
    bool shopOpen;
    Texture2D coinIcon, dashIcon, thunderIcon, iris;
    Texture2D[] clock;
    Texture2D[] perkIcons;
    int best = -1;
    float endTime;

    // ---------- Công cụ vẽ ----------

    void SetupUi()
    {
        // Style tự tạo, không lấy từ skin mặc định nên không có hiệu ứng hover ngoài ý muốn.
        label = new GUIStyle { fontStyle = FontStyle.Bold, wordWrap = true, richText = false };

        gradient = new Texture2D(1, 32) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 32; y++) gradient.SetPixel(0, y, Color.Lerp(new Color(.55f, .55f, .55f), Color.white, y / 31f));
        gradient.Apply();

        diamond = new Texture2D(16, 16) { filterMode = FilterMode.Point };
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                diamond.SetPixel(x, y, new Color(1, 1, 1, Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f) <= 7.5f ? 1 : 0));
        diamond.Apply();

        sliced = new GUIStyle { border = new RectOffset(imageBorder, imageBorder, imageBorder, imageBorder) };

        soft = new Texture2D(64, 64) { wrapMode = TextureWrapMode.Clamp };
        rays = new Texture2D(128, 128) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float dx = x - 63.5f, dy = y - 63.5f, d = Mathf.Sqrt(dx * dx + dy * dy) / 63.5f;
                float beam = Mathf.Pow(Mathf.Abs(Mathf.Cos(Mathf.Atan2(dy, dx) * 6)), 6); // 12 tia
                rays.SetPixel(x, y, new Color(1, 1, 1, beam * Mathf.Clamp01(1 - d) * Mathf.Clamp01(d * 4)));
                if (x < 64 && y < 64)
                {
                    float e = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                    soft.SetPixel(x, y, new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - e), 2)));
                }
            }
        soft.Apply();
        rays.Apply();

        // Vệt sáng nghiêng nằm giữa ảnh, hai mép trong suốt.
        sheen = new Texture2D(256, 64) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 256; x++)
            {
                float off = (x - 128 + (y - 32) * .6f) / 9f;
                sheen.SetPixel(x, y, new Color(1, 1, 1, Mathf.Exp(-off * off)));
            }
        sheen.Apply();

        coinIcon = PixelArt.Coin.texture;

        // Mặt nạ đen có lỗ tròn ở giữa, dùng cho đoạn vào trận.
        iris = new Texture2D(128, 128) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f)) / 63.5f;
                iris.SetPixel(x, y, new Color(0, 0, 0, Mathf.Clamp01((d - .9f) * 12)));
            }
        iris.Apply();
        dashIcon = PixelArt.DashIcon.texture;
        thunderIcon = PixelArt.ThunderIcon.texture;

        // 48 khung "đồng hồ": phần tối hình quạt thu dần theo chiều kim đồng hồ.
        clock = new Texture2D[48];
        for (int f = 0; f < clock.Length; f++)
        {
            var t = new Texture2D(64, 64) { wrapMode = TextureWrapMode.Clamp };
            float left = 1 - (float)f / clock.Length; // phần còn phải chờ
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = x - 31.5f, dy = y - 31.5f;
                    float turn = Mathf.Repeat(Mathf.Atan2(dx, dy) / (Mathf.PI * 2), 1); // 0 ở 12 giờ, tăng theo chiều kim
                    bool inside = dx * dx + dy * dy <= 31.5f * 31.5f;
                    t.SetPixel(x, y, new Color(0, 0, 0, inside && turn >= 1 - left ? .72f : 0));
                }
            t.Apply();
            clock[f] = t;
        }
        perkIcons = new[] { PixelArt.Axe.texture, PixelArt.Icon(Skill.Vigor).texture, PixelArt.Icon(Skill.Boots).texture,
                            PixelArt.Icon(Skill.Magnet).texture, coinIcon, PixelArt.Cake.texture };
        icons = new Texture2D[11];
        for (int i = 0; i < icons.Length; i++) icons[i] = PixelArt.Icon((Skill)i).texture;
    }

    // Gán cùng một màu cho mọi trạng thái, để rê chuột không đổi màu chữ.
    void Ink(Color c)
    {
        label.normal.textColor = label.hover.textColor = label.active.textColor = label.focused.textColor = c;
        label.onNormal.textColor = label.onHover.textColor = label.onActive.textColor = label.onFocused.textColor = c;
    }

    // Chữ có viền tối bốn phía cho dễ đọc trên mọi nền.
    void Text(Rect r, string s, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool outline = true)
    {
        label.fontSize = size;
        label.alignment = anchor;
        label.wordWrap = size < 20;
        if (outline)
        {
            Ink(new Color(Outline.r, Outline.g, Outline.b, color.a));
            float o = size >= 20 ? 2 : 1;
            GUI.Label(new Rect(r.x - o, r.y, r.width, r.height), s, label);
            GUI.Label(new Rect(r.x + o, r.y, r.width, r.height), s, label);
            GUI.Label(new Rect(r.x, r.y - o, r.width, r.height), s, label);
            GUI.Label(new Rect(r.x, r.y + o + 1, r.width, r.height), s, label);
        }
        Ink(color);
        GUI.Label(r, s, label);
    }

    static Rect Grow(Rect r, float d) => new Rect(r.x - d, r.y - d, r.width + d * 2, r.height + d * 2);

    static void Panel(Rect r, Color c, float radius = 10, float border = 0) =>
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, border, radius);

    void Fill(Rect r, Color c, float radius) =>
        GUI.DrawTexture(r, gradient, ScaleMode.StretchToFill, true, 0, c, 0, radius);

    // Vẽ ảnh kiểu 9-slice: 4 góc giữ nguyên, cạnh và giữa kéo giãn, nên không bị méo.
    void Sliced(Rect r, Texture2D image, Color tint)
    {
        if (Event.current.type != EventType.Repaint) return;
        sliced.normal.background = image;
        GUI.color = tint;
        sliced.Draw(r, false, false, false, false);
        GUI.color = Color.white;
    }

    void Ornament(Vector2 at, float size, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(at.x - size / 2, at.y - size / 2, size, size), diamond);
        GUI.color = Color.white;
    }

    // Khung chính: bóng đổ, nền chuyển màu, viền vàng đôi, hoa văn góc.
    void Frame(Rect r, Color fill, Color edge, float radius = 12, bool ornaments = true, bool lit = false)
    {
        if (panelImage != null && r.width > 60 && r.height > 40)
        {
            Panel(new Rect(r.x + 1, r.y + 5, r.width, r.height), new Color(0, 0, 0, .5f), 10);
            Sliced(r, panelImage, lit ? Color.white : new Color(.86f, .86f, .86f));
            var inner = Grow(r, -7);
            Fill(inner, lit ? new Color(.22f, .1f, .1f, .96f) : new Color(.14f, .06f, .08f, .96f), 7);
            Panel(inner, new Color(0, 0, 0, .5f), 7, 1);
            return;
        }
        Panel(new Rect(r.x + 1, r.y + 5, r.width, r.height), new Color(0, 0, 0, .5f), radius);
        Fill(r, fill, radius);
        Panel(new Rect(r.x + radius * .6f, r.y + 3, r.width - radius * 1.2f, 2), new Color(1, 1, 1, .14f), 1);
        Panel(r, edge, radius, 2);
        if (r.height > 30) Panel(Grow(r, -4), new Color(edge.r, edge.g, edge.b, .35f), Mathf.Max(2, radius - 3), 1);
        if (!ornaments) return;
        Ornament(new Vector2(r.x + r.width / 2, r.y), 10, edge);
        Ornament(new Vector2(r.x + r.width / 2, r.yMax), 10, edge);
    }

    bool Hover(Rect r) => !Application.isMobilePlatform && r.Contains(Event.current.mousePosition);

    // Nút kích hoạt khi NHẢ tay (chuẩn trên điện thoại): ngón đặt xuống và nhấc lên đều phải nằm trong nút.
    // Lỡ chạm nhầm thì trượt ngón ra ngoài rồi nhả là huỷ; vuốt bắt đầu trên nút cũng không bấm nhầm.
    bool pressing, blockInput; // blockInput: đang mở bảng phía trên, các nút phía sau không nhận bấm
    Vector2 pressFrom;

    // Gọi đầu OnGUI (sau khi đặt GUI.matrix): ghi lại điểm đặt ngón.
    void TrackPress()
    {
        var e = Event.current;
        if (e.rawType == EventType.MouseDown) { pressing = true; pressFrom = e.mousePosition; }
    }

    // Gọi cuối OnGUI: nhả tay ở đâu cũng kết thúc lần nhấn.
    void EndPress()
    {
        if (Event.current.rawType == EventType.MouseUp) pressing = false;
    }

    // Nút đang bị giữ: vẽ lún xuống.
    bool Pressed(Rect r) => pressing && r.Contains(pressFrom) && r.Contains(Event.current.mousePosition);

    bool Click(Rect r)
    {
        var e = Event.current;
        if (blockInput || e.type != EventType.MouseUp || !pressing || !r.Contains(pressFrom) || !r.Contains(e.mousePosition)) return false;
        e.Use();
        pressing = false;
        sfx.Play("tap", .35f);
        Haptic(10);
        return true;
    }

    // Rung rất ngắn (mili giây). Unity chỉ có Handheld.Vibrate (rung dài ~0,4 giây) nên gọi thẳng Android.
    public static bool VibrateOn { get => PlayerPrefs.GetInt("set_vibe", 1) == 1; set => PlayerPrefs.SetInt("set_vibe", value ? 1 : 0); }
    static AndroidJavaObject vibrator;
    void Haptic(long ms)
    {
        if (!VibrateOn) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if (vibrator == null)
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            vibrator?.Call("vibrate", ms);
        }
        catch { VibrateOn = false; }
#endif
        // Dòng dưới không bao giờ chạy, chỉ để Unity tự thêm quyền VIBRATE vào ứng dụng Android.
        if (ms < 0) Handheld.Vibrate();
    }

    bool BigButton(Rect r, string s, bool primary = true)
    {
        bool hot = Hover(r), down = Pressed(r);
        var b = down ? Grow(new Rect(r.x, r.y + 2, r.width, r.height), -3) : hot ? Grow(new Rect(r.x, r.y - 3, r.width, r.height), 2) : r;
        if (down) Panel(new Rect(r.x, r.y + 5, r.width, r.height), new Color(0, 0, 0, .35f), 14); // bóng nút áp sát xuống
        Color fill = primary ? Red : new Color(.3f, .2f, .22f);
        if (buttonImage != null)
        {
            Sliced(b, buttonImage, down ? new Color(.65f, .65f, .65f) : hot ? Color.white : new Color(.82f, .82f, .82f));
            Text(b, s, 18, Cream);
            return Click(r);
        }
        Frame(b, down ? Color.Lerp(fill, Color.black, .25f) : hot ? Color.Lerp(fill, Color.white, .12f) : fill, Gold, 14, false);
        Text(b, s, 18, Cream);
        return Click(r);
    }

    void Tinted(Rect r, Texture t, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, t);
        GUI.color = Color.white;
    }

    // Vẽ ảnh xoay quanh tâm khung.
    void Spin(Rect r, Texture t, Color c, float angle)
    {
        // Tự nhân ma trận: dời tâm về gốc, xoay, dời lại; giữ nguyên tỉ lệ phóng màn hình.
        var keep = GUI.matrix;
        Vector3 pivot = new Vector3(r.center.x, r.center.y, 0);
        GUI.matrix = keep * Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle))
                     * Matrix4x4.Translate(-pivot);
        Tinted(r, t, c);
        GUI.matrix = keep;
    }

    void Icon(Rect r, Texture t) => GUI.DrawTexture(r, t, ScaleMode.ScaleToFit);

    void Gauge(Rect r, float value, Color color, float ghost = -1)
    {
        float radius = r.height / 2;
        Panel(new Rect(r.x, r.y + 2, r.width, r.height), new Color(0, 0, 0, .45f), radius);
        Panel(r, new Color(.08f, .03f, .04f, .95f), radius);
        var inner = Grow(r, -2);
        if (ghost > value)
            Panel(new Rect(inner.x, inner.y, inner.width * Mathf.Clamp01(ghost), inner.height), new Color(1, 1, 1, .75f), radius - 2);
        float w = inner.width * Mathf.Clamp01(value);
        if (w > 2)
        {
            Fill(new Rect(inner.x, inner.y, w, inner.height), color, radius - 2);
            Panel(new Rect(inner.x + 2, inner.y + 1, Mathf.Max(0, w - 4), inner.height * .35f), new Color(1, 1, 1, .3f), 2);
        }
        if (barImage != null) Sliced(Grow(r, 3), barImage, Color.white);
        else Panel(r, GoldDim, radius, 1.5f);
    }

    // ---------- Các màn hình ----------

    void OnGUI()
    {
        if (label == null) SetupUi();
        float s = Screen.width / 360f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        float h = Screen.height / s;
        float top = (Screen.height - Screen.safeArea.yMax) / s + 4; // tránh tai thỏ
        TrackPress();
        DrawScreens(top, h);
        EndPress();
    }

    void DrawScreens(float top, float h)
    {
        float s = Screen.width / 360f;

        DrawOverlay(h);
        if (shopOpen) { DrawShop(top, h); return; }
        if (stageSelect) { DrawStages(top, h); return; }
        if (intro) { DrawLobby(top, h); return; }
        DrawPopups(s);
        if (bossDeathT > 0) { DrawBossDeath(h); return; }
        if (bossIntroT > 0) { DrawBossIntro(h); return; }
        DrawHud(top, h);
        if (stageIntroT > 0) { DrawStageIntro(h); return; }
        if (ultCut > 0) DrawUltCut(h);
        if (choices.Count > 0) DrawCards(h);
        else if (over) DrawEnd(h);
        else if (userPaused) DrawPauseMenu(h);
    }

    void DrawOverlay(float h)
    {
        float danger = hp < MaxHp * .3f ? .35f + .15f * Mathf.Sin(Time.unscaledTime * 6) : 0;
        float red = Mathf.Max(danger, redFlash * 2);
        GUI.color = new Color(0, 0, 0, .75f);
        GUI.DrawTexture(new Rect(0, 0, 360, h), vignette);
        if (red > 0)
        {
            GUI.color = new Color(1, .05f, .05f, Mathf.Clamp01(red));
            GUI.DrawTexture(new Rect(0, 0, 360, h), vignette);
        }
        GUI.color = Color.white;
        if (flashScreen > 0) Panel(new Rect(0, 0, 360, h), new Color(1, 1, 1, Mathf.Clamp01(flashScreen * 3)), 0);
    }

    void DrawPopups(float s)
    {
        foreach (var p in popups)
        {
            Vector3 at = cam.WorldToScreenPoint(p.pos);
            float fade = Mathf.Clamp01(p.life * 3);
            var c = p.big ? Gold : Cream;
            Text(new Rect(at.x / s - 30, (Screen.height - at.y) / s - 24, 60, 30), p.text,
                 p.big ? 20 : 13, new Color(c.r, c.g, c.b, fade), TextAnchor.MiddleCenter, p.big);
        }
    }

    void DrawHud(float top, float h)
    {
        // Thanh kinh nghiệm trên cùng.
        Gauge(new Rect(8, top, 344, 10), (float)xp / need, Jade);

        // Chân dung kèm huy hiệu cấp.
        var face = new Rect(10, top + 18, 52, 52);
        Frame(face, Lacquer, Gold, 10, false);
        Icon(Grow(face, -6), heroSprite.texture);
        var badge = new Rect(face.xMax - 18, face.yMax - 16, 24, 24);
        Panel(badge, Jade, 12);
        Panel(badge, Outline, 12, 2);
        Text(badge, level.ToString(), 11, Outline, TextAnchor.MiddleCenter, false);

        // Máu: phần trắng tụt chậm cho thấy vừa mất bao nhiêu.
        ghostHp = Mathf.MoveTowards(Mathf.Max(ghostHp, hp), hp, Time.unscaledDeltaTime * 30);
        var bar = new Rect(72, top + 22, 150, 18);
        Gauge(bar, hp / MaxHp, Blood, ghostHp / MaxHp);
        Text(bar, $"{Mathf.Max(0, Mathf.CeilToInt(hp))} / {(int)MaxHp}", 10, Cream);

        Icon(new Rect(72, top + 46, 18, 18), enemyArt[0].texture);
        Text(new Rect(94, top + 45, 50, 20), kills.ToString(), 13, Cream, TextAnchor.MiddleLeft);
        Icon(new Rect(146, top + 47, 14, 14), coinIcon);
        Text(new Rect(164, top + 45, 60, 20), runGold.ToString(), 13, Gold, TextAnchor.MiddleLeft);

        // Đồng hồ tới lúc boss xuất hiện.
        if (!bossSpawned)
        {
            int left = Mathf.CeilToInt(BossTime - time);
            var clock = new Rect(232, top + 20, 70, 38);
            Frame(clock, Lacquer, GoldDim, 10, false);
            Text(new Rect(clock.x, clock.y + 2, clock.width, 14), S.BossShort, 8, GoldDim);
            Text(new Rect(clock.x, clock.y + 14, clock.width, 22), $"{left / 60}:{left % 60:00}", 16,
                 left <= 15 && Mathf.Sin(Time.time * 8) > 0 ? Blood : Cream);
        }

        // Nút tạm dừng: vẽ hai vạch thay vì dùng ký tự.
        var pause = new Rect(310, top + 20, 40, 40);
        bool hot = Hover(pause);
        Frame(pause, hot ? Red : Lacquer, GoldDim, 20, false);
        Panel(new Rect(pause.x + 13, pause.y + 12, 5, 16), Cream, 2);
        Panel(new Rect(pause.x + 22, pause.y + 12, 5, 16), Cream, 2);
        if (!over && choices.Count == 0 && !Paused2 && Click(pause)) { userPaused = !userPaused; confirmQuit = 0; }

        // Bản đồ nhỏ góc trái, nhường chỗ cho thanh máu boss khi boss đã ra.
        DrawMinimap(new Vector2(48, (boss != null && boss.hp > 0 ? top + 164 : top + 118)), 38);

        if (boss != null && boss.hp > 0)
        {
            var name = new Rect(90, top + 78, 180, 22);
            Frame(name, Lacquer, new Color(.8f, .5f, 1f), 8, false);
            Text(name, S.BossName.ToUpper(), 13, new Color(.9f, .7f, 1f));
            Gauge(new Rect(24, top + 104, 312, 14), boss.hp / boss.maxHp, new Color(.65f, .25f, .85f));
        }

        // Kỹ năng đang có.
        int n = 0;
        float scale = Screen.width / 360f;
        Rect tipRect = default;
        tipSlot = -1;
        if (Pointer.current == null || !Pointer.current.press.isPressed) slotPressStart = -1;
        for (int i = 0; i < 11; i++)
        {
            var k = (Skill)i;
            if (Lv(k) == 0) continue;
            var slot = new Rect(10 + (n % 6) * 38, h - 48 - (n / 6) * 40, 34, 34);
            bool star = skills.Evolved(k);
            Frame(slot, Lacquer, star ? Gold : new Color(GoldDim.r, GoldDim.g, GoldDim.b, .5f), 8, false);
            Icon(Grow(slot, -6), icons[i]);
            var tag = new Rect(slot.xMax - 14, slot.yMax - 12, 16, 14);
            Panel(tag, star ? Gold : Outline, 5);
            Text(tag, star ? "★" : Lv(k).ToString(), 9, star ? Outline : Gold, TextAnchor.MiddleCenter, false);
            if (choices.Count == 0 && SlotTipWanted(slot, scale)) { tipSlot = i; tipRect = slot; }
            n++;
        }
        if (tipSlot >= 0)
        {
            var k = (Skill)tipSlot;
            bool star = skills.Evolved(k);
            float th = TipHeight(skills.Describe(k));
            var box = new Rect(Mathf.Clamp(tipRect.x - 10, 8, 352 - TipWidth), tipRect.y - th - 8, TipWidth, th);
            string footer = star ? "Đã tiến hoá ★"
                : skills.IsWeapon(k) ? $"Cấp {Lv(k)}/{Skills.MaxLevel} · cần {skills.Name(Skills.Partner(k))}"
                : $"Cấp {Lv(k)}/{Skills.MaxLevel}";
            Tooltip(box, icons[tipSlot], skills.Name(k), skills.Describe(k), footer, star ? Gold : Jade);
        }

        if (!Paused) DrawJoystick();
        if (!Paused)
        {
            RoundButton(0, new Vector2(312, h - 108), dashIcon, dashReady, 4, Jade);
            RoundButton(1, new Vector2(312, h - 40), thunderIcon, ultReady, 30, new Color(.5f, .78f, 1f));
            if (ShowingTip)
            {
                bool dash = heldButton == 0;
                string body = dash ? "Vọt nhanh theo hướng đang chạy. Bất tử trong chớp mắt, xuyên qua cả đòn boss."
                                   : "Gọi sét đánh mọi yêu quái quanh mình, sát thương cực lớn và làm choáng.";
                float th = TipHeight(body);
                float y = Mathf.Min(h - (dash ? 108 : 40) - th / 2, h - th - 8);
                Tooltip(new Rect(312 - 38 - TipWidth, y, TipWidth, th), dash ? dashIcon : thunderIcon,
                        dash ? "Lướt" : "Sấm Trời", body, dash ? "Hồi chiêu: 4 giây" : "Hồi chiêu: 30 giây",
                        dash ? Jade : new Color(.5f, .78f, 1f));
            }
        }

        if (combo >= 10 && !Paused)
        {
            float pop = Mathf.Max(0, comboLeft - 1.3f) * 4; // nảy lên mỗi lần hạ
            int size = (int)(22 + pop * 10);
            Text(new Rect(40, top + 128, 280, 40), $"x{combo}", size, combo >= 50 ? Blood : Gold);
            Text(new Rect(40, top + 160, 280, 20), "LIÊN TRẢM", 11, Cream);
        }

        if (bannerLeft > 0)
        {
            float slide = Mathf.Pow(Mathf.Clamp01((2.5f - bannerLeft) / .2f), .5f);
            var r = new Rect(20, top + 190 - (1 - slide) * 20, 320, 44);
            Frame(r, Red, Gold, 10);
            Text(Grow(r, -8), banner, 13, Cream);
        }

        if (chests.Count > 0 && choices.Count == 0)
        {
            Vector2 d = (Vector2)chests[0].transform.position - (Vector2)hero.transform.position;
            if (d.magnitude > 5)
            {
                float bob = Mathf.Sin(Time.time * 6) * 3;
                var r = new Rect(180 + d.normalized.x * 135 - 20, h / 2 - d.normalized.y * 180 - 20 + bob, 40, 40);
                Frame(r, Lacquer, Gold, 20, false);
                Icon(Grow(r, -8), chestArt.texture);
            }
        }
    }

    // Nút kỹ năng tròn: biểu tượng ở giữa, hồi chiêu hiện như kim đồng hồ quét.
    // Việc bấm được xử lý trong ReadMove (nhấn nhanh = dùng chiêu, giữ = xem mô tả).
    void RoundButton(int id, Vector2 c, Texture2D icon, float wait, float total, Color color)
    {
        var r = new Rect(c.x - 30, c.y - 30, 60, 60);
        if (heldButton == id) r = Grow(r, -3); // lún xuống khi đang nhấn
        bool ready = wait <= 0;
        float t = Time.unscaledTime;
        if (ready)
        {
            float pulse = 3 + Mathf.Sin(t * 4) * 2;
            Tinted(Grow(r, 14 + pulse), soft, new Color(color.r, color.g, color.b, .45f));
        }
        Panel(new Rect(r.x, r.y + 4, r.width, r.height), new Color(0, 0, 0, .5f), 30);
        Fill(r, ready ? Color.Lerp(Lacquer, color, .35f) : Lacquer, 30);

        var face = Grow(r, -12);
        if (ready && Hover(r)) face = Grow(face, 3);
        Tinted(face, icon, ready ? Color.white : new Color(.55f, .55f, .6f));

        if (!ready)
        {
            float done = 1 - Mathf.Clamp01(wait / total);
            GUI.DrawTexture(Grow(r, -3), clock[Mathf.Min(clock.Length - 1, (int)(done * clock.Length))]);
            // Kim đồng hồ.
            float angle = done * 360 - 90;
            var keep = GUI.matrix;
            var pivot = new Vector3(r.center.x, r.center.y, 0);
            GUI.matrix = keep * Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle)) * Matrix4x4.Translate(-pivot);
            Panel(new Rect(r.center.x, r.center.y - 1, 26, 2), new Color(color.r, color.g, color.b, .9f), 1);
            GUI.matrix = keep;
            var badge = new Rect(r.center.x - 11, r.yMax - 14, 22, 16);
            Panel(badge, new Color(0, 0, 0, .75f), 8);
            Text(badge, Mathf.CeilToInt(wait).ToString(), 10, Cream, TextAnchor.MiddleCenter, false);
        }
        Panel(r, ready ? color : new Color(.45f, .4f, .4f), 30, 2.5f);
        if (ready) Panel(Grow(r, -4), new Color(1, 1, 1, .25f), 26, 1);
    }

    const float TipWidth = 240;

    // Chiều cao khung mô tả, đo theo số dòng thật của đoạn chữ.
    float TipHeight(string body)
    {
        label.fontSize = 11;
        label.wordWrap = true;
        float bodyH = label.CalcHeight(new GUIContent(body), TipWidth - 70);
        return Mathf.Max(64, 34 + bodyH + 28);
    }

    // Khung mô tả chiêu. Chiều cao lấy từ TipHeight nên chữ không bao giờ đè nhau.
    void Tooltip(Rect box, Texture icon, string title, string body, string footer, Color accent)
    {
        Panel(new Rect(box.x + 1, box.y + 5, box.width, box.height), new Color(0, 0, 0, .55f), 12);
        Fill(box, new Color(.12f, .05f, .07f, .97f), 12);
        Panel(box, accent, 12, 2);
        var medal = new Rect(box.x + 10, box.y + 12, 40, 40);
        Panel(medal, new Color(0, 0, 0, .5f), 20);
        Panel(medal, accent, 20, 1.5f);
        Icon(Grow(medal, -8), icon);
        float w = box.width - 70;
        Text(new Rect(box.x + 60, box.y + 8, w, 24), title, 14, Gold, TextAnchor.MiddleLeft);
        Text(new Rect(box.x + 60, box.y + 34, w, box.height - 62), body, 11, Cream, TextAnchor.UpperLeft, false);
        Text(new Rect(box.x + 60, box.yMax - 24, w, 18), footer, 10, accent, TextAnchor.MiddleLeft, false);
    }

    // Ô kỹ năng ở góc trái: rê chuột (máy tính) hoặc giữ ngón tay (điện thoại) để xem mô tả.
    float slotPressStart = -1;
    int tipSlot = -1;

    bool SlotTipWanted(Rect slot, float s)
    {
        if (Hover(slot)) return true;
        var p = Pointer.current;
        if (p == null || !p.press.isPressed) return false;
        Vector2 at = p.position.ReadValue();
        var gui = new Vector2(at.x / s, (Screen.height - at.y) / s);
        if (!slot.Contains(gui)) return false;
        if (slotPressStart < 0) slotPressStart = Time.unscaledTime;
        return Time.unscaledTime - slotPressStart >= HoldTime;
    }

    // Đoạn chiếu chân dung khi tung Sấm: dải băng chéo lướt vào, Thạch Sanh hiện lên, rồi sấm giáng.
    void DrawUltCut(float h)
    {
        float k = 1 - ultCut / UltCutTime, t = Time.unscaledTime;
        float inT = Mathf.Clamp01(k / .16f), outT = Mathf.Clamp01((k - .8f) / .2f);
        float easeIn = 1 - Mathf.Pow(1 - inT, 3), easeOut = outT * outT;
        float slide = (1 - easeIn) * -460 + easeOut * 460;

        Panel(new Rect(0, 0, 360, h), new Color(.02f, .02f, .08f, .7f * (1 - outT)), 0);

        var keep = GUI.matrix;
        var pivot = new Vector3(180, h * .42f, 0);
        GUI.matrix = keep * Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, -10)) * Matrix4x4.Translate(-pivot);

        float cy = h * .42f;
        var band = new Rect(-80 + slide, cy - 80, 520, 160);
        Fill(band, new Color(.35f, .08f, .1f), 0);
        Fill(new Rect(band.x, band.y, band.width, 60), new Color(.6f, .15f, .12f, .6f), 0);
        Panel(new Rect(band.x, band.y - 5, band.width, 5), Gold, 0);
        Panel(new Rect(band.x, band.yMax, band.width, 5), Gold, 0);

        for (int i = 0; i < 16; i++) // vệt tốc độ
        {
            float x = Mathf.Repeat(i * 67 + t * 1100, 600) - 120 + slide;
            float y = band.y + 8 + (i * 37) % 144;
            Panel(new Rect(x, y, 50 + (i * 13) % 70, 2), new Color(1, 1, 1, .25f), 1);
        }

        var heroRect = new Rect(-16 + slide * 1.25f, cy - 100, 190, 190); // chừa chỗ cho chữ bên phải
        Spin(Grow(heroRect, 30), rays, new Color(1f, .85f, .4f, .45f), t * 90);
        Tinted(new Rect(heroRect.x - 16, heroRect.y, heroRect.width, heroRect.height), heroSprite.texture,
               new Color(.5f, .8f, 1f, .45f)); // bóng xanh lệch tạo cảm giác lao tới
        Icon(heroRect, heroSprite.texture);

        float tx = 172 + slide * .8f;
        Text(new Rect(tx + 4, cy - 62, 200, 20), "THẠCH SANH", 13, Cream, TextAnchor.MiddleLeft);
        Text(new Rect(tx, cy - 34, 240, 52), "SẤM TRỜI!", 28, Gold, TextAnchor.MiddleLeft);
        GUI.matrix = keep;

        if (k > .88f) Panel(new Rect(0, 0, 360, h), new Color(.85f, .92f, 1f, (k - .88f) * 7), 0);
    }

    void Shade(float h) => Panel(new Rect(0, 0, 360, h), new Color(.03f, 0, .02f, .86f), 0);

    // Thẻ nâng cấp: tia sáng sau tiêu đề, khung gỗ lòng tối, huy chương phát sáng, vệt sáng lướt qua.
    void DrawCards(float h)
    {
        Shade(h);
        float age = Time.unscaledTime - choiceTime, t = Time.unscaledTime;
        float pop = 1 + .35f * Mathf.Pow(1 - Mathf.Clamp01(age / .3f), 2);

        var center = new Vector2(180, h / 2 - 182);
        Spin(new Rect(center.x - 150, center.y - 150, 300, 300), rays, new Color(1f, .8f, .35f, .35f), t * 20);
        Tinted(new Rect(center.x - 110, center.y - 70, 220, 140), soft, new Color(1f, .6f, .2f, .35f));
        int size = (int)(34 * pop);
        Text(new Rect(0, center.y - 26, 360, 50), "LÊN CẤP!", size, Gold);
        Ornament(new Vector2(92, center.y + 32), 8, GoldDim);
        Panel(new Rect(100, center.y + 31, 160, 2), new Color(GoldDim.r, GoldDim.g, GoldDim.b, .6f), 1);
        Ornament(new Vector2(268, center.y + 32), 8, GoldDim);
        Text(new Rect(0, center.y + 38, 360, 20), $"Cấp {level} · Chọn một phép", 12, Cream);

        for (int i = 0; i < choices.Count; i++)
        {
            var k = choices[i];
            float slide = Mathf.Pow(1 - Mathf.Clamp01((age - i * .08f) / .28f), 3) * 380;
            var r = new Rect(16 + slide, h / 2 - 116 + i * 106, 328, 96);
            bool hot = Hover(r);
            if (hot) r.y -= 3;
            bool fresh = Lv(k) == 0, weapon = skills.IsWeapon(k);
            Color accent = weapon ? new Color(1f, .55f, .35f) : Jade;
            Frame(r, hot ? Color.Lerp(Lacquer, Red, .35f) : Lacquer, Gold, 12, false, hot);

            // Vạch màu bên trái: cam = vũ khí, ngọc = phụ trợ.
            Panel(new Rect(r.x + 9, r.y + 14, 4, r.height - 28), accent, 2);

            // Vệt sáng lướt qua thẻ: dịch toạ độ ảnh bên trong khung, không bao giờ tràn ra ngoài.
            var inner = Grow(r, -7);
            float sweep = Mathf.Repeat(t * .6f + i * .25f, 2.2f);
            if (sweep < 1)
            {
                GUI.color = new Color(1, 1, 1, .1f);
                GUI.DrawTextureWithTexCoords(inner, sheen, new Rect(.5f - (sweep * 1.3f - .15f), 0, 1, 1));
                GUI.color = Color.white;
            }

            // Huy chương phát sáng.
            var medal = new Rect(r.x + 20, r.y + 16, 64, 64);
            float glow = .35f + .15f * Mathf.Sin(t * 3 + i);
            Tinted(Grow(medal, 14), soft, new Color(accent.r, accent.g, accent.b, glow));
            Panel(medal, new Color(.05f, .02f, .03f, .9f), 32);
            Panel(medal, Gold, 32, 2);
            Panel(Grow(medal, -5), new Color(Gold.r, Gold.g, Gold.b, .3f), 27, 1);
            Icon(Grow(medal, -9), icons[(int)k]);

            // Tách chuỗi "Tên - nhãn\nmô tả (gợi ý)".
            string[] lines = skills.Card(k).Split('\n');
            int dash = lines[0].LastIndexOf(" - ");
            string name = dash > 0 ? lines[0].Substring(0, dash) : lines[0];
            string tag = dash > 0 ? lines[0].Substring(dash + 3) : "";
            string desc = lines.Length > 1 ? lines[1] : "";
            string hint = "";
            int paren = desc.IndexOf(" (");
            if (paren > 0) { hint = desc.Substring(paren + 2).TrimEnd(')'); desc = desc.Substring(0, paren); }

            float x = r.x + 96;
            Text(new Rect(x, r.y + 9, 150, 14), weapon ? "VŨ KHÍ" : "PHỤ TRỢ", 9, accent, TextAnchor.MiddleLeft, false);
            Text(new Rect(x, r.y + 21, 160, 24), name, 16, Gold, TextAnchor.MiddleLeft);
            var pill = new Rect(r.xMax - 82, r.y + 12, 68, 20);
            Panel(pill, fresh ? Gold : Jade, 10);
            Text(pill, fresh ? "MỚI" : tag, 10, Outline, TextAnchor.MiddleCenter, false);
            Text(new Rect(x, r.y + 45, 220, 18), desc, 11, Cream, TextAnchor.MiddleLeft, false);
            if (hint != "") Text(new Rect(x, r.y + 61, 220, 16), "★ " + hint, 10, GoldDim, TextAnchor.MiddleLeft, false);

            for (int dot = 0; dot < Skills.MaxLevel; dot++)
            {
                var pip = new Rect(x + dot * 18, r.y + 80, 14, 6);
                Color pc = dot < Lv(k) ? Gold : dot == Lv(k) ? Jade : new Color(1, 1, 1, .12f);
                if (dot == Lv(k)) pc.a = .5f + .5f * Mathf.Sin(t * 6);
                Panel(pip, pc, 3);
            }

            if (age > .4f && Click(r)) { Choose(k); break; }
        }
    }

    // Màn mở đầu: trời đêm, trăng, sao, đồi, đom đóm; Thạch Sanh đối mặt Chằn Tinh.
    void DrawEnd(float h)
    {
        if (best < 0)
        {
            best = Mathf.Max(PlayerPrefs.GetInt("best", 0), kills);
            PlayerPrefs.SetInt("best", best);
        }
        Shade(h);
        Color accent = won ? Gold : Blood;
        var box = new Rect(30, h / 2 - 190, 300, 300);
        Frame(box, Lacquer, accent, 16);
        var head = new Rect(box.x + 40, box.y - 22, box.width - 80, 46);
        Frame(head, won ? Red : new Color(.3f, .08f, .1f), accent, 12, false);
        Text(head, won ? "CHIẾN THẮNG!" : "BẠN ĐÃ GỤC", 20, Cream);

        string[] names = { "Yêu đã hạ", "Cấp đạt được", "Thời gian", "Kỷ lục" };
        string[] values = { kills.ToString(), level.ToString(), $"{(int)time / 60}:{(int)time % 60:00}", best.ToString() };
        for (int i = 0; i < 4; i++)
        {
            float y = box.y + 44 + i * 42;
            if (i > 0) Panel(new Rect(box.x + 30, y - 3, box.width - 60, 1), new Color(GoldDim.r, GoldDim.g, GoldDim.b, .35f), 0);
            Text(new Rect(box.x + 34, y, 150, 34), names[i], 14, Cream, TextAnchor.MiddleLeft, false);
            bool record = i == 3 && kills >= best && kills > 0;
            Text(new Rect(box.x + 150, y, 116, 34), values[i], 18, record ? Gold : Jade, TextAnchor.MiddleRight);
        }

        // Vàng nhận được, đếm tăng dần cho "đã mắt".
        var reward = new Rect(box.x + 24, box.y + 220, box.width - 48, 50);
        Panel(reward, new Color(1f, .8f, .3f, .12f), 10);
        Panel(reward, GoldDim, 10, 1);
        float shown = Mathf.Min(earned, earned * Mathf.Clamp01((Time.unscaledTime - endTime) / 1.2f));
        Icon(new Rect(reward.x + 14, reward.y + 13, 24, 24), coinIcon);
        Text(new Rect(reward.x + 46, reward.y, 150, 50), "Vàng nhận", 14, Cream, TextAnchor.MiddleLeft, false);
        Text(new Rect(reward.x, reward.y, reward.width - 14, 50), "+" + Mathf.RoundToInt(shown), 22, Gold, TextAnchor.MiddleRight);

        if (won && stageIndex + 1 < stages.Length)
        {
            var note = new Rect(box.x + 20, box.yMax - 26, box.width - 40, 20);
            Text(note, "Đã mở khoá: " + stages[stageIndex + 1].Name, 12, Jade);
        }
        if (BigButton(new Rect(20, box.yMax + 26, 150, 54), "CHƠI LẠI")) { best = -1; Restart(); BeginStageIntro(); }
        if (BigButton(new Rect(180, box.yMax + 26, 76, 54), "RÈN", false)) shopOpen = true;
        if (BigButton(new Rect(264, box.yMax + 26, 76, 54), "SẢNH", false)) ReturnToLobby();
    }

    void GoldChip(Rect r)
    {
        Panel(r, new Color(.05f, .02f, .03f, .85f), r.height / 2);
        Panel(r, GoldDim, r.height / 2, 1.5f);
        Icon(new Rect(r.x + 8, r.y + (r.height - 18) / 2, 18, 18), coinIcon);
        Text(new Rect(r.x + 30, r.y, r.width - 38, r.height), Meta.Gold.ToString(), 14, Gold, TextAnchor.MiddleRight);
    }

    // Lò Rèn: mua nâng cấp vĩnh viễn bằng vàng.
    void DrawShop(float top, float h)
    {
        Fill(new Rect(0, 0, 360, h), new Color(.14f, .06f, .07f), 0);
        float t = Time.unscaledTime;
        Tinted(new Rect(30, top - 40, 300, 200), soft, new Color(1f, .45f, .15f, .25f + .05f * Mathf.Sin(t * 3)));
        Text(new Rect(0, top + 10, 360, 44), "LÒ RÈN", 32, Gold);
        Text(new Rect(0, top + 50, 360, 18), "Nâng cấp vĩnh viễn cho mọi trận", 11, Cream, TextAnchor.MiddleCenter, false);
        GoldChip(new Rect(124, top + 74, 112, 32));

        shopFlash -= Time.unscaledDeltaTime;
        for (int i = 0; i < 6; i++)
        {
            var p = (Perk)i;
            var r = new Rect(14, top + 118 + i * 70, 332, 62);
            bool maxed = Meta.Maxed(p), afford = !maxed && Meta.Gold >= Meta.Cost(p);
            Frame(r, Lacquer, Gold, 10, false, shopFlash > 0 && shopFlashRow == i);

            var medal = new Rect(r.x + 12, r.y + 9, 44, 44);
            Panel(medal, new Color(.05f, .02f, .03f, .9f), 22);
            Panel(medal, maxed ? Gold : GoldDim, 22, 2);
            Icon(Grow(medal, -9), perkIcons[i]);

            Text(new Rect(r.x + 66, r.y + 6, 160, 22), Meta.Names[i], 14, Gold, TextAnchor.MiddleLeft);
            Text(new Rect(r.x + 66, r.y + 26, 170, 16), Meta.Descriptions[i], 10, Cream, TextAnchor.MiddleLeft, false);
            int max = Meta.MaxLevels[i];
            float pipW = Mathf.Min(14, 150f / max - 3);
            for (int k = 0; k < max; k++)
                Panel(new Rect(r.x + 66 + k * (pipW + 3), r.y + 46, pipW, 6), k < Meta.Level(p) ? Gold : new Color(1, 1, 1, .12f), 3);

            var buy = new Rect(r.xMax - 92, r.y + 13, 80, 36);
            if (maxed)
            {
                Panel(buy, new Color(1, 1, 1, .06f), 10);
                Text(buy, "TỐI ĐA", 12, GoldDim, TextAnchor.MiddleCenter, false);
                continue;
            }
            bool hot = afford && Hover(buy);
            Panel(new Rect(buy.x, buy.y + 3, buy.width, buy.height), new Color(0, 0, 0, .45f), 10);
            Fill(hot ? new Rect(buy.x, buy.y - 2, buy.width, buy.height) : buy,
                 afford ? (hot ? new Color(.95f, .35f, .2f) : Red) : new Color(.25f, .2f, .2f), 10);
            Panel(buy, afford ? Gold : new Color(1, 1, 1, .15f), 10, 1.5f);
            Icon(new Rect(buy.x + 8, buy.y + 10, 16, 16), coinIcon);
            Text(new Rect(buy.x + 26, buy.y, buy.width - 32, buy.height), Meta.Cost(p).ToString(), 13,
                 afford ? Cream : new Color(1, 1, 1, .4f), TextAnchor.MiddleRight);
            if (Click(buy))
            {
                if (Meta.Buy(p))
                {
                    shopFlash = .25f; shopFlashRow = i;
                    sfx.Play("level", .6f);
                }
                else sfx.Play("hurt", .3f);
            }
        }

        if (BigButton(new Rect(90, top + 118 + 6 * 70 + 10, 180, 50), "QUAY LẠI", false))
        {
            shopOpen = false;
            if (over) ReturnToLobby();
        }
    }


    // Chọn màn: mỗi màn là một tấm thẻ có cảnh xem trước, boss, độ khó.
    void DrawStages(float top, float h)
    {
        Fill(new Rect(0, 0, 360, h), new Color(.1f, .06f, .1f), 0);
        float t = Time.unscaledTime;
        Text(new Rect(0, top + 12, 360, 40), "CHỌN MÀN", 28, Gold);
        GoldChip(new Rect(250, top + 16, 96, 30));

        for (int i = 0; i < stages.Length; i++)
        {
            var st = stages[i];
            bool open = Unlocked(i);
            var card = new Rect(16, top + 66 + i * 226, 328, 212);
            bool hot = open && Hover(card);
            if (hot) card.y -= 3;
            Frame(card, Lacquer, open ? Gold : new Color(.5f, .45f, .45f), 14, false, hot);

            // Cảnh xem trước: nền, đá, boss với quầng sáng, Thạch Sanh nhỏ.
            var view = new Rect(card.x + 12, card.y + 12, card.width - 24, 116);
            Fill(view, Color.Lerp(st.Ground, Color.white, .08f), 10);
            for (int k = 0; k < 14; k++)
            {
                float x = view.x + 10 + (k * 71) % (view.width - 30), y = view.y + 14 + (k * 43) % (view.height - 30);
                float r = 6 + (k * 7) % 12;
                Panel(new Rect(x, y, r * 1.6f, r), st.Rock, r / 2);
            }
            var foe = new Rect(view.xMax - 130, view.y + 4, 112, 112);
            Tinted(Grow(foe, 10), soft, i == 0 ? new Color(.7f, .3f, 1f, .5f) : new Color(1f, .7f, .3f, .5f));
            Icon(new Rect(foe.x, foe.y + Mathf.Sin(t * 2 + i) * 3, foe.width, foe.height), st.Art[3].texture);
            Icon(new Rect(view.x + 26, view.y + 52, 56, 56), heroSprite.texture);
            Panel(view, new Color(0, 0, 0, .4f), 10, 1.5f);

            Text(new Rect(card.x + 16, card.y + 134, 220, 26), st.Name, 17, Gold, TextAnchor.MiddleLeft);
            Text(new Rect(card.x + 16, card.y + 160, 220, 18), st.Subtitle + " · Boss: " + st.BossName, 11, Cream,
                 TextAnchor.MiddleLeft, false);
            Text(new Rect(card.x + 16, card.y + 182, 80, 18), "Độ khó", 10, GoldDim, TextAnchor.MiddleLeft, false);
            for (int k = 0; k < 3; k++)
                Ornament(new Vector2(card.x + 66 + k * 14, card.y + 191), 10, k < st.Stars ? Blood : new Color(1, 1, 1, .15f));
            if (st.GoldScale > 1)
                Text(new Rect(card.xMax - 136, card.y + 182, 120, 18), $"Vàng x{st.GoldScale:0.0}", 11, Gold, TextAnchor.MiddleRight, false);

            if (!open)
            {
                Panel(card, new Color(0, 0, 0, .62f), 14);
                var lockBox = new Rect(card.x + 44, card.y + 78, card.width - 88, 52);
                Panel(lockBox, new Color(.08f, .03f, .05f, .95f), 12);
                Panel(lockBox, GoldDim, 12, 1.5f);
                Text(new Rect(lockBox.x, lockBox.y + 4, lockBox.width, 24), "ĐANG KHOÁ", 15, GoldDim);
                Text(new Rect(lockBox.x, lockBox.y + 26, lockBox.width, 20), st.LockHint, 11, Cream, TextAnchor.MiddleCenter, false);
            }
            else
            {
                // Đang chọn: viền sáng + nhãn. Bấm thẻ chỉ chọn màn rồi quay về sảnh, người chơi tự bấm VÀO TRẬN.
                if (i == stageIndex)
                {
                    Panel(Grow(card, 3), Gold, 16, 2);
                    var tag = new Rect(card.xMax - 104, card.y + 18, 88, 22);
                    Fill(tag, Red, 11);
                    Text(tag, "ĐANG CHỌN", 10, Cream, TextAnchor.MiddleCenter, false);
                }
                if (Click(card)) { PickStage(i); stageSelect = false; }
            }
        }

        if (BigButton(new Rect(90, top + 66 + stages.Length * 226 + 4, 180, 50), "QUAY LẠI", false)) stageSelect = false;
    }
}
