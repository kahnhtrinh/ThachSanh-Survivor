using UnityEngine;

// Giao diện sảnh chờ, đoạn chiếu vào trận, đoạn hạ boss, menu tạm dừng và hộp xác nhận rời trận.
public partial class SanChanGame
{
    int confirmQuit;      // 0 = không hỏi, 1 = về sảnh, 2 = chơi lại
    bool showHelp;

    // Đổi màn ở sảnh: vuốt trái/phải, bấm mũi tên hoặc phím ←/→.
    int prevStage, slideDir;
    float slideAt = -10;
    Vector2 swipeFrom;
    bool swiping;
    static readonly Color[] LobbySky = { new Color(.13f, .11f, .27f), new Color(.24f, .1f, .1f) };
    static readonly Color[] LobbyGlow = { new Color(.65f, .25f, 1f), new Color(1f, .55f, .2f) };

    void PickStage(int i)
    {
        i = Mathf.Clamp(i, 0, stages.Length - 1);
        if (i == stageIndex) return;
        slideDir = i > stageIndex ? 1 : -1;
        prevStage = stageIndex;
        stageIndex = i;
        slideAt = Time.unscaledTime;
        sfx.Play("throw", .5f);
    }

    // Mức chuyển màn: 0 = vừa đổi, 1 = đã trượt xong.
    float SlideK => EaseOut((Time.unscaledTime - slideAt) / .35f);

    // Ghi lại điểm chạm đầu, khi nhả tay thì xem đã vuốt ngang đủ xa chưa.
    void HandleSwipe()
    {
        var ev = Event.current;
        if (ev.type == EventType.MouseDown) { swipeFrom = ev.mousePosition; swiping = true; }
        else if (ev.type == EventType.MouseUp && swiping)
        {
            swiping = false;
            Vector2 d = ev.mousePosition - swipeFrom;
            if (Mathf.Abs(d.x) > 50 && Mathf.Abs(d.x) > Mathf.Abs(d.y) * 1.5f) PickStage(stageIndex + (d.x < 0 ? 1 : -1));
        }
        else if (ev.type == EventType.KeyDown)
        {
            if (ev.keyCode == KeyCode.LeftArrow || ev.keyCode == KeyCode.A) { PickStage(stageIndex - 1); ev.Use(); }
            if (ev.keyCode == KeyCode.RightArrow || ev.keyCode == KeyCode.D) { PickStage(stageIndex + 1); ev.Use(); }
        }
    }

    static float EaseOut(float k) => 1 - Mathf.Pow(1 - Mathf.Clamp01(k), 3);

    // Mức hiện ra của một thành phần sảnh, xuất hiện lần lượt theo delay.
    float Appear(float delay) => EaseOut((Time.unscaledTime - lobbyTime - delay) / .5f);

    bool IconButton(Rect r, Texture icon, string caption, Color accent, bool badge = false)
    {
        bool hot = Hover(r), down = Pressed(r);
        var b = down ? Grow(new Rect(r.x, r.y + 2, r.width, r.height), -3) : hot ? new Rect(r.x, r.y - 3, r.width, r.height) : r;
        Frame(b, down ? Color.Lerp(Lacquer, Color.black, .3f) : hot ? Color.Lerp(Lacquer, Red, .35f) : Lacquer, accent, 14, false, hot);
        if (badge) RedDot(new Vector2(b.xMax - 6, b.y + 6));
        Icon(new Rect(b.x + b.width / 2 - 16, b.y + 9, 32, 32), icon);
        Text(new Rect(b.x, b.yMax - 24, b.width, 18), caption, 11, Cream, TextAnchor.MiddleCenter, false);
        return Click(r);
    }

    void Chip(Rect r, Texture icon, string value, Color color)
    {
        Panel(r, new Color(.05f, .02f, .03f, .85f), r.height / 2);
        Panel(r, GoldDim, r.height / 2, 1.5f);
        Icon(new Rect(r.x + 8, r.y + (r.height - 18) / 2, 18, 18), icon);
        Text(new Rect(r.x + 30, r.y, r.width - 38, r.height), value, 14, color, TextAnchor.MiddleRight);
    }

    // ================= SẢNH CHỜ =================
    void DrawLobby(float top, float h)
    {
        float t = Time.unscaledTime;
        // Vuốt chỉ có tác dụng khi không mở bảng hướng dẫn. Gọi trước các nút để luôn thấy điểm chạm đầu.
        bool modal = showHelp || lobbyPanel != Panel0.None;
        blockInput = modal; // bảng đang mở: nút phía sau không nhận bấm
        if (!modal) HandleSwipe();
        AutoOpenGift();
        float sk = SlideK;
        bool open = Unlocked(stageIndex);

        // Bầu trời đêm (đổi màu theo màn), sao, trăng, núi xa, sương trôi.
        Fill(new Rect(0, 0, 360, h), Color.Lerp(LobbySky[prevStage % LobbySky.Length], LobbySky[stageIndex % LobbySky.Length], sk), 0);
        for (int i = 0; i < 46; i++)
        {
            float x = (i * 137) % 360, y = (i * 89) % (h * .5f);
            Panel(new Rect(x, y, 2, 2), new Color(1, 1, 1, .25f + .5f * Mathf.Abs(Mathf.Sin(t * 1.3f + i))), 1);
        }
        var moon = new Rect(262, top + 70, 52, 52);
        Tinted(Grow(moon, 46), soft, new Color(1f, .9f, .6f, .3f));
        Panel(moon, new Color(1f, .95f, .78f), 26);
        Panel(new Rect(moon.x + 12, moon.y + 16, 9, 9), new Color(.85f, .8f, .65f), 5);
        Panel(new Rect(-90, h * .5f, 320, 320), new Color(.11f, .09f, .22f), 160);
        Panel(new Rect(160, h * .46f, 330, 330), new Color(.11f, .09f, .22f), 165);
        for (int i = 0; i < 3; i++)
        {
            float x = Mathf.Repeat(t * (6 + i * 3) + i * 140, 560) - 200;
            Tinted(new Rect(x, h * (.5f + i * .05f), 260, 60), soft, new Color(.6f, .6f, .9f, .12f));
        }

        // Thanh trên: kỷ lục và vàng.
        float a0 = Appear(0);
        Chip(new Rect(12, top + 10 - (1 - a0) * 50, 104, 30), icons[(int)Skill.Axe], PlayerPrefs.GetInt("best", 0).ToString(), Cream);
        Text(new Rect(12, top + 42 - (1 - a0) * 50, 104, 14), "kỷ lục hạ yêu", 9, new Color(1, 1, 1, .55f), TextAnchor.MiddleCenter, false);
        TickGold();
        var goldChip = new Rect(244, top + 10 - (1 - a0) * 50, 104, 30);
        float bump = Mathf.Max(0, 1 - (Time.unscaledTime - goldBumpAt) / .25f); // nảy lên khi đồng xu bay tới
        Chip(Grow(goldChip, bump * 3), coinIcon, Mathf.RoundToInt(shownGold).ToString(), Gold);
        goldTarget = goldChip.center;
        if (GearButton(new Rect(202, top + 10 - (1 - a0) * 50, 36, 30))) lobbyPanel = Panel0.Settings;

        // Nút quà mỗi ngày bên trái, nhún nhảy khi có quà chờ nhận.
        float ag = Appear(.5f);
        bool gift = Daily.LoginReady;
        var giftBtn = new Rect(8 - (1 - ag) * 80, top + 168 + (gift ? Mathf.Abs(Mathf.Sin(t * 4)) * -5 : 0), 52, 60);
        if (SideButton(giftBtn, chestArt.texture, "Quà ngày", gift)) lobbyPanel = Panel0.Gift;

        // Tên game: rơi xuống, tia sáng xoay phía sau.
        float a1 = Appear(.1f);
        float ty = top + 66 - (1 - a1) * 90;
        Spin(new Rect(30, ty - 110, 300, 300), rays, new Color(1f, .8f, .35f, .2f * a1), t * 8);
        Text(new Rect(0, ty + 10, 360, 54), "THẠCH SANH", 42, new Color(Gold.r, Gold.g, Gold.b, a1));
        var ribbon = new Rect(70, ty + 66, 220, 28);
        Fill(ribbon, new Color(Red.r, Red.g, Red.b, a1), 6);
        Panel(ribbon, new Color(Gold.r, Gold.g, Gold.b, a1), 6, 1.5f);
        Ornament(new Vector2(ribbon.x, ribbon.center.y), 12, new Color(Gold.r, Gold.g, Gold.b, a1));
        Ornament(new Vector2(ribbon.xMax, ribbon.center.y), 12, new Color(Gold.r, Gold.g, Gold.b, a1));
        Text(ribbon, "ĐÊM SĂN CHẰN", 15, new Color(Cream.r, Cream.g, Cream.b, a1));

        // Cảnh giữa: bóng boss của màn đang chọn lù lù phía sau, Thạch Sanh đứng trên mỏm đá cạnh lửa trại.
        // Khi đổi màn: boss cũ trượt ra, boss mới trượt vào theo hướng vuốt.
        float a2 = Appear(.25f);
        float cy = h * .5f;
        float bob0 = Mathf.Sin(t * 1.2f) * 5;
        if (sk < 1)
        {
            var old = new Rect(60 - slideDir * sk * 300, cy - 150 - bob0, 240, 240);
            Tinted(old, stages[prevStage].Art[3].texture, new Color(.32f, .2f, .45f, .85f * (1 - sk)));
        }
        var foe = new Rect(60 + slideDir * (1 - sk) * 300, cy - 150 - bob0, 240, 240);
        Color glow = LobbyGlow[stageIndex % LobbyGlow.Length];
        Tinted(Grow(foe, 30), soft, new Color(glow.r, glow.g, glow.b, (open ? .35f : .12f) * a2 * sk * (.8f + .2f * Mathf.Sin(t * 2))));
        Tinted(foe, S.Art[3].texture, open ? new Color(.32f, .2f, .45f, .85f * a2 * sk) : new Color(.05f, .04f, .07f, .9f * a2 * sk));
        if (!open)
        {
            // Màn chưa mở: bóng đen kịt, dấu hỏi lớn.
            Text(new Rect(foe.x, foe.y + 60, foe.width, 90), "?", 64, new Color(GoldDim.r, GoldDim.g, GoldDim.b, .6f * sk));
        }

        // Mũi tên hai bên (ẩn ở đầu/cuối danh sách).
        float arrowY = cy - 70;
        float nudge = Mathf.Sin(t * 4) * 3;
        if (stageIndex > 0 && ArrowButton(new Rect(8 - nudge, arrowY, 40, 56), "‹")) PickStage(stageIndex - 1);
        if (stageIndex < stages.Length - 1 && ArrowButton(new Rect(312 + nudge, arrowY, 40, 56), "›")) PickStage(stageIndex + 1);

        var rock = new Rect(90, cy + 62, 180, 34);
        Panel(new Rect(rock.x + 6, rock.y + 8, rock.width, rock.height), new Color(0, 0, 0, .4f), 17);
        Fill(rock, new Color(.22f, .2f, .26f, a2), 17);
        Tinted(new Rect(rock.x + 30, rock.y - 60, 120, 120), soft, new Color(1f, .6f, .25f, (.35f + .08f * Mathf.Sin(t * 9)) * a2));
        float bob = Mathf.Sin(t * 2.2f) * 3;
        Icon(new Rect(130, cy - 34 + bob + (1 - a2) * 40, 100, 100), heroSprite.texture);
        for (int i = 0; i < 12; i++)
        {
            float x = Mathf.Repeat(i * 53 + Mathf.Sin(t * .7f + i) * 30, 360);
            float y = cy - 40 + Mathf.Repeat(i * 41 - t * 14, h * .45f);
            Tinted(new Rect(x - 6, y - 6, 12, 12), soft, new Color(.8f, 1f, .4f, (.4f + .5f * Mathf.Sin(t * 3 + i)) * a2));
        }

        // Màn đang chọn (bấm để mở danh sách màn), chấm trang và nút vào trận.
        float a3 = Appear(.4f);
        float by = cy + 112 + (1 - a3) * 120;
        var stageChip = new Rect(40, by, 280, 30);
        Panel(stageChip, new Color(.05f, .02f, .03f, .8f), 15);
        Panel(stageChip, new Color(1, 1, 1, .2f), 15, 1);
        string chipText = $"Màn {stageIndex + 1}: {S.Name}" + (open ? $"  ·  {S.Subtitle}" : "  ·  Đang khoá");
        Text(new Rect(stageChip.x + slideDir * (1 - sk) * 60, stageChip.y, stageChip.width, stageChip.height), chipText, 12,
             new Color(Cream.r, Cream.g, Cream.b, sk), TextAnchor.MiddleCenter, false);
        if (Click(stageChip)) stageSelect = true;

        for (int i = 0; i < stages.Length; i++)
        {
            bool on = i == stageIndex;
            float w = on ? 18 : 7;
            float x0 = 180 - (stages.Length - 1) * 8 - 5.5f;
            var dot = new Rect(x0 + i * 16 - (on ? 5.5f : 0), by + 34, w, 6);
            Panel(dot, on ? Gold : new Color(1, 1, 1, .3f), 3.5f);
        }

        var play = new Rect(60, by + 48, 240, 62);
        if (open)
        {
            float pulse = 1 + Mathf.Sin(t * 3) * 2;
            Tinted(Grow(play, 14 + pulse), soft, new Color(1f, .55f, .2f, .35f));
            if (BigButton(play, "VÀO TRẬN")) StartStage(stageIndex);
        }
        else
        {
            // Chưa mở khoá: không cho vào trận, nói rõ cách mở.
            Panel(play, new Color(.06f, .03f, .04f, .92f), 14);
            Panel(play, GoldDim, 14, 1.5f);
            Text(new Rect(play.x, play.y + 8, play.width, 24), "ĐANG KHOÁ", 17, GoldDim);
            Text(new Rect(play.x, play.y + 33, play.width, 20), S.LockHint, 11, Cream, TextAnchor.MiddleCenter, false);
            if (Click(play)) sfx.Play("hurt", .4f);
        }
        Text(new Rect(0, play.yMax + 4, 360, 16), "‹  vuốt trái phải để đổi màn  ›", 9, new Color(1, 1, 1, .4f), TextAnchor.MiddleCenter, false);

        // Thanh điều hướng dưới.
        float a4 = Appear(.55f);
        float ny = h - 92 + (1 - a4) * 120;
        if (IconButton(new Rect(14, ny, 78, 74), perkIcons[0], "Lò Rèn", GoldDim, Meta.AnyAffordable)) shopOpen = true;
        if (IconButton(new Rect(100, ny, 78, 74), icons[(int)Skill.Bow], "Nhiệm vụ", GoldDim, Daily.AnyReady)) lobbyPanel = Panel0.Missions;
        if (IconButton(new Rect(186, ny, 78, 74), S.Art[3].texture, "Chọn màn", GoldDim)) stageSelect = true;
        if (IconButton(new Rect(272, ny, 78, 74), icons[(int)Skill.Zither], "Hướng dẫn", GoldDim)) showHelp = true;

        blockInput = false;
        if (showHelp) DrawHelp(h);
        else if (lobbyPanel == Panel0.Missions) DrawMissions(h);
        else if (lobbyPanel == Panel0.Gift) DrawGift(h);
        else if (lobbyPanel == Panel0.Settings) DrawSettings(h);
        DrawFlyingCoins();
    }

    bool ArrowButton(Rect r, string s)
    {
        bool hot = Hover(r);
        if (Pressed(r)) r = Grow(r, -3);
        Panel(r, new Color(.05f, .02f, .03f, hot ? .85f : .6f), 12);
        Panel(r, hot ? Gold : GoldDim, 12, 1.5f);
        Text(r, s, 30, hot ? Gold : Cream);
        return Click(r);
    }

    void DrawHelp(float h)
    {
        Shade(h);
        var box = new Rect(24, h / 2 - 210, 312, 400);
        Frame(box, Lacquer, Gold, 16);
        Text(new Rect(box.x, box.y + 14, box.width, 34), "CÁCH CHƠI", 22, Gold);
        string[] lines =
        {
            "Kéo ngón tay để chạy. Rìu tự ném vào yêu gần nhất.",
            "Nhặt ngọc xanh để lên cấp, mỗi cấp chọn 1 phép.",
            "Hạ yêu tướng (màu cam) để lấy rương báu.",
            "Vũ khí cấp 5 + đúng phép phụ + rương = tiến hoá.",
            "LƯỚT: vọt đi, bất tử trong chớp mắt. Né đòn boss.",
            "SẤM: gọi sét đánh cả bầy quanh mình.",
            "Giữ nút chiêu để xem mô tả.",
            "Sống sót đến khi boss xuất hiện, rồi hạ nó!",
        };
        for (int i = 0; i < lines.Length; i++)
        {
            Ornament(new Vector2(box.x + 26, box.y + 74 + i * 36), 8, GoldDim);
            Text(new Rect(box.x + 40, box.y + 60 + i * 36, box.width - 56, 30), lines[i], 12, Cream, TextAnchor.MiddleLeft, false);
        }
        if (BigButton(new Rect(box.x + 66, box.yMax - 64, 180, 48), "ĐÃ HIỂU")) showHelp = false;
    }

    // ================= VÀO TRẬN =================
    void DrawStageIntro(float h)
    {
        float k = 1 - Mathf.Clamp01(stageIntroT / StageIntroTime);
        var c = new Vector2(180, h / 2);

        // Vòng tròn mở rộng dần, phần ngoài vòng là màu đen.
        float r = EaseOut(k / .45f) * 900;
        if (r < 880)
        {
            var hole = new Rect(c.x - r, c.y - r, r * 2, r * 2);
            GUI.DrawTexture(hole, iris);
            var black = Color.black;
            Panel(new Rect(0, 0, 360, Mathf.Max(0, hole.y + 1)), black, 0);
            Panel(new Rect(0, hole.yMax - 1, 360, Mathf.Max(0, h - hole.yMax + 1)), black, 0);
            Panel(new Rect(0, hole.y, Mathf.Max(0, hole.x + 1), hole.height), black, 0);
            Panel(new Rect(hole.xMax - 1, hole.y, Mathf.Max(0, 360 - hole.xMax + 1), hole.height), black, 0);
        }

        // Băng rôn tên màn: lướt vào từ trái, dừng lại, lướt ra bên phải.
        float inK = EaseOut((k - .22f) / .18f), outK = Mathf.Pow(Mathf.Clamp01((k - .82f) / .18f), 2);
        if (k < .22f) return;
        float slide = (1 - inK) * -420 + outK * 420;
        var band = new Rect(-20 + slide, h * .3f, 400, 112);
        Fill(band, new Color(.35f, .08f, .1f, .92f), 0);
        Panel(new Rect(band.x, band.y - 4, band.width, 4), Gold, 0);
        Panel(new Rect(band.x, band.yMax, band.width, 4), Gold, 0);
        Text(new Rect(slide, band.y + 8, 360, 22), $"MÀN {stageIndex + 1}", 13, GoldDim);
        Text(new Rect(slide, band.y + 30, 360, 44), S.Name.ToUpper(), 26, Gold);
        Text(new Rect(slide, band.y + 76, 360, 24), S.Subtitle + " · Boss: " + S.BossName, 12, Cream, TextAnchor.MiddleCenter, false);
    }

    // ================= BOSS XUẤT HIỆN =================
    void DrawBossIntro(float h)
    {
        float k = 1 - Mathf.Clamp01(bossIntroT / BossIntroTime);
        float t = Time.unscaledTime;

        // Viền đỏ nhấp nháy quanh màn hình khi cảnh báo.
        float warn = k < .38f ? 1 : 1 - Mathf.Clamp01((k - .38f) / .08f);
        if (warn > 0)
        {
            float blink = .5f + .5f * Mathf.Sin(t * 14);
            GUI.color = new Color(1, .05f, .05f, (.35f + .35f * blink) * warn);
            GUI.DrawTexture(new Rect(0, 0, 360, h), vignette);
            GUI.color = Color.white;

            // Hai dải băng "CẢNH BÁO" chạy ngược chiều nhau.
            float bandIn = EaseOut(k / .08f);
            for (int b = 0; b < 2; b++)
            {
                float y = b == 0 ? h * .24f : h * .7f;
                var band = new Rect(0, y, 360, 30 * bandIn);
                Fill(band, new Color(.75f, .08f, .08f, .9f * warn), 0);
                Panel(new Rect(0, y - 3, 360, 3), new Color(0, 0, 0, warn), 0);
                Panel(new Rect(0, band.yMax, 360, 3), new Color(0, 0, 0, warn), 0);
                GUI.BeginGroup(band);
                float scroll = Mathf.Repeat(t * 90 * (b == 0 ? 1 : -1), 180);
                for (int i = -2; i < 3; i++)
                    Text(new Rect(i * 180 + scroll, 0, 180, 30), "!  CẢNH BÁO  !", 13, new Color(1, .95f, .8f, warn * (.6f + .4f * blink)));
                GUI.EndGroup();
            }
            Text(new Rect(0, h * .45f, 360, 30), "YÊU VƯƠNG ĐANG TỚI", 18, new Color(Blood.r, Blood.g, Blood.b, warn * EaseOut(k / .12f)));
        }

        // Khung phim: hai dải đen trượt vào khi camera tới chỗ boss, rút ra khi quay về.
        float bar = EaseOut((k - .2f) / .15f) * (1 - Mathf.Clamp01((k - .86f) / .1f)) * 64;
        Panel(new Rect(0, 0, 360, bar), Color.black, 0);
        Panel(new Rect(0, h - bar, 360, bar), Color.black, 0);

        // Băng tên boss: lướt vào từ phải, chữ phóng to giật, lướt ra trái.
        if (k < .5f || k > .9f) return;
        float inK = EaseOut((k - .5f) / .08f), outK = Mathf.Pow(Mathf.Clamp01((k - .8f) / .1f), 2);
        float slide = (1 - inK) * 420 - outK * 420;
        float cy = h - 64 - 120;
        Spin(new Rect(30 + slide, cy - 110, 300, 300), rays, new Color(1f, .3f, .25f, .25f * inK * (1 - outK)), t * 25);
        var card = new Rect(-20 + slide, cy, 400, 104);
        Fill(card, new Color(.12f, .03f, .05f, .94f), 0);
        Panel(new Rect(card.x, card.y - 4, card.width, 4), Blood, 0);
        Panel(new Rect(card.x, card.yMax, card.width, 4), Blood, 0);

        var tag = new Rect(130 + slide, cy - 14, 100, 24);
        Fill(tag, Blood, 12);
        Text(tag, "BOSS", 12, Cream);
        float punch = 1 + .35f * Mathf.Max(0, 1 - (k - .5f) / .06f);
        Text(new Rect(slide, cy + 14, 360, 50), S.BossName.ToUpper(), (int)(30 * punch), Gold);
        Text(new Rect(slide, cy + 64, 360, 22), S.BossTitle, 11, Cream, TextAnchor.MiddleCenter, false);
    }

    // ================= HẠ BOSS =================
    void DrawBossDeath(float h)
    {
        float k = 1 - Mathf.Clamp01(bossDeathT / BossDeathTime);
        // Khung phim: hai dải đen trượt vào từ trên và dưới.
        float bar = EaseOut(k / .2f) * 70;
        Panel(new Rect(0, 0, 360, bar), Color.black, 0);
        Panel(new Rect(0, h - bar, 360, bar), Color.black, 0);
        if (k < .62f) return;

        float pop = EaseOut((k - .62f) / .12f);
        float t = Time.unscaledTime;
        Spin(new Rect(30, h * .38f - 150, 300, 300), rays, new Color(1f, .8f, .35f, .35f * pop), t * 30);
        int size = (int)(18 + 12 * pop);
        Text(new Rect(0, h * .38f - 40, 360, 40), S.BossShort, size, new Color(Blood.r, Blood.g, Blood.b, pop));
        Text(new Rect(0, h * .38f, 360, 40), "ĐÃ BỊ TIÊU DIỆT!", size, new Color(Gold.r, Gold.g, Gold.b, pop));
    }

    // ================= TẠM DỪNG + XÁC NHẬN =================
    void DrawPauseMenu(float h)
    {
        Shade(h);
        var box = new Rect(50, h / 2 - 160, 260, 300);
        Frame(box, Lacquer, Gold, 16);
        Text(new Rect(box.x, box.y + 18, box.width, 40), "TẠM DỪNG", 24, Gold);
        Text(new Rect(box.x, box.y + 54, box.width, 20), $"Màn {stageIndex + 1} · {(int)time / 60}:{(int)time % 60:00} · {runGold} vàng",
             11, Cream, TextAnchor.MiddleCenter, false);
        if (confirmQuit == 0)
        {
            if (BigButton(new Rect(90, box.y + 88, 180, 50), "CHƠI TIẾP")) userPaused = false;
            if (BigButton(new Rect(90, box.y + 150, 180, 50), "CHƠI LẠI", false)) confirmQuit = 2;
            if (BigButton(new Rect(90, box.y + 212, 180, 50), "VỀ SẢNH", false)) confirmQuit = 1;
        }
        else DrawConfirm(h);
    }

    void DrawConfirm(float h)
    {
        Shade(h);
        var box = new Rect(30, h / 2 - 130, 300, 250);
        Frame(box, Lacquer, Blood, 16);
        var head = new Rect(box.x + 50, box.y - 20, box.width - 100, 42);
        Frame(head, new Color(.45f, .08f, .1f), Blood, 12, false);
        Text(head, confirmQuit == 1 ? "RỜI TRẬN?" : "CHƠI LẠI?", 18, Cream);

        Icon(new Rect(box.x + box.width / 2 - 18, box.y + 34, 36, 36), coinIcon);
        Text(new Rect(box.x + 24, box.y + 74, box.width - 48, 64),
             $"Bạn sẽ mất {runGold} vàng và mọi phép đã nhặt trong trận này.",
             14, Cream, TextAnchor.MiddleCenter, false);
        Text(new Rect(box.x + 24, box.y + 134, box.width - 48, 22), "Nâng cấp ở Lò Rèn vẫn được giữ.", 11, Jade,
             TextAnchor.MiddleCenter, false);

        if (BigButton(new Rect(box.x + 18, box.yMax - 72, 124, 50), "Ở LẠI", false)) confirmQuit = 0;
        if (BigButton(new Rect(box.xMax - 142, box.yMax - 72, 124, 50), confirmQuit == 1 ? "RỜI TRẬN" : "CHƠI LẠI"))
        {
            if (confirmQuit == 1) ReturnToLobby();
            else { confirmQuit = 0; userPaused = false; best = -1; Restart(); BeginStageIntro(); }
        }
    }
}
