using System.Collections.Generic;
using UnityEngine;

// Các bảng bật lên ở sảnh: nhiệm vụ ngày, quà mỗi ngày, cài đặt.
// Cùng với: chấm đỏ báo có quà, nút nhỏ, công tắc, đồng xu bay vào ô vàng.
public partial class SanChanGame
{
    enum Panel0 { None, Missions, Gift, Settings }
    Panel0 lobbyPanel;
    static bool giftShownThisSession;

    // Lần đầu vào sảnh trong ngày mà còn quà thì tự mở bảng quà (sau khi sảnh hiện xong).
    void AutoOpenGift()
    {
        if (giftShownThisSession || !Daily.LoginReady || showHelp || lobbyPanel != Panel0.None) return;
        if (Time.unscaledTime - lobbyTime < 1f) return;
        giftShownThisSession = true;
        lobbyPanel = Panel0.Gift;
    }

    // ----- Thành phần nhỏ -----
    void RedDot(Vector2 at)
    {
        float p = 1 + .15f * Mathf.Sin(Time.unscaledTime * 6);
        var r = new Rect(at.x - 6 * p, at.y - 6 * p, 12 * p, 12 * p);
        Panel(Grow(r, 1.5f), Outline, 8);
        Panel(r, new Color(.95f, .2f, .2f), 6 * p);
    }

    bool SideButton(Rect r, Texture icon, string caption, bool badge)
    {
        bool down = Pressed(r);
        var b = down ? Grow(r, -3) : r;
        Panel(b, new Color(.05f, .02f, .03f, .8f), 12);
        Panel(b, GoldDim, 12, 1.5f);
        if (badge) Tinted(Grow(b, 8), soft, new Color(1f, .75f, .3f, .3f + .15f * Mathf.Sin(Time.unscaledTime * 5)));
        Icon(new Rect(b.x + 8, b.y + 5, b.width - 16, b.width - 16), icon);
        Text(new Rect(b.x - 6, b.yMax - 17, b.width + 12, 14), caption, 9, Cream, TextAnchor.MiddleCenter, false);
        if (badge) RedDot(new Vector2(b.xMax - 3, b.y + 3));
        return Click(r);
    }

    // Nút cài đặt: vẽ ba vạch ngang (không phụ thuộc font có biểu tượng bánh răng hay không).
    bool GearButton(Rect r)
    {
        bool down = Pressed(r);
        var b = down ? Grow(r, -2) : r;
        Panel(b, new Color(.05f, .02f, .03f, .85f), b.height / 2);
        Panel(b, GoldDim, b.height / 2, 1.5f);
        for (int i = 0; i < 3; i++) Panel(new Rect(b.center.x - 8, b.center.y - 7 + i * 6, 16, 2.5f), Cream, 1);
        return Click(r);
    }

    bool SmallButton(Rect r, string s, bool active)
    {
        bool down = active && Pressed(r);
        var b = down ? Grow(r, -2) : r;
        if (active) Tinted(Grow(b, 6), soft, new Color(1f, .7f, .25f, .25f + .15f * Mathf.Sin(Time.unscaledTime * 5)));
        Fill(b, active ? (down ? Color.Lerp(Red, Color.black, .25f) : Red) : new Color(.18f, .12f, .13f), 10);
        Panel(b, active ? Gold : new Color(1, 1, 1, .15f), 10, 1.5f);
        Text(b, s, 12, active ? Cream : new Color(1, 1, 1, .45f), TextAnchor.MiddleCenter, false);
        return active && Click(r);
    }

    // Công tắc bật/tắt kiểu điện thoại.
    bool Toggle(Rect row, string label, bool on)
    {
        Text(new Rect(row.x, row.y, row.width - 70, row.height), label, 14, Cream, TextAnchor.MiddleLeft, false);
        var pill = new Rect(row.xMax - 58, row.center.y - 14, 56, 28);
        Fill(pill, on ? new Color(.25f, .6f, .4f) : new Color(.2f, .15f, .16f), 14);
        Panel(pill, on ? Gold : GoldDim, 14, 1.5f);
        var knob = new Rect(on ? pill.xMax - 25 : pill.x + 3, pill.y + 3, 22, 22);
        Panel(knob, Cream, 11);
        Text(new Rect(on ? pill.x + 6 : pill.x + 26, pill.y, 26, 28), on ? "BẬT" : "TẮT", 8, Cream, TextAnchor.MiddleCenter, false);
        return Click(row) ? !on : on;
    }

    // Khung bảng chung: nền tối phía sau, khung sơn mài, tiêu đề, nút X. Bấm ra ngoài bảng cũng đóng.
    Rect OpenPanel(float h, float height, string title)
    {
        Shade(h);
        var box = new Rect(20, Mathf.Max(20, h / 2 - height / 2), 320, height);
        Frame(box, Lacquer, Gold, 16);
        var head = new Rect(box.x + 50, box.y - 18, box.width - 100, 40);
        Fill(head, Red, 10);
        Panel(head, Gold, 10, 1.5f);
        Text(head, title, 16, Cream);
        return box;
    }

    bool ClosePanel(Rect box)
    {
        var x = new Rect(box.xMax - 40, box.y + 8, 32, 32);
        bool down = Pressed(x);
        Panel(down ? Grow(x, -2) : x, new Color(0, 0, 0, .4f), 16);
        Text(x, "×", 22, Cream);
        if (Click(x)) return true;
        // Chạm ra ngoài bảng (đặt và nhả đều ở ngoài) cũng đóng.
        var e = Event.current;
        if (e.type == EventType.MouseUp && pressing && !box.Contains(pressFrom) && !box.Contains(e.mousePosition)) { e.Use(); return true; }
        return false;
    }

    // ----- Nhiệm vụ ngày -----
    void DrawMissions(float h)
    {
        Daily.EnsureToday();
        var box = OpenPanel(h, 420, "NHIỆM VỤ HÔM NAY");
        var left = System.DateTime.Today.AddDays(1) - System.DateTime.Now;
        Text(new Rect(box.x, box.y + 30, box.width, 18), $"Làm mới sau {left.Hours} giờ {left.Minutes} phút", 10, GoldDim, TextAnchor.MiddleCenter, false);

        for (int i = 0; i < Daily.Count; i++)
        {
            var row = new Rect(box.x + 14, box.y + 56 + i * 84, box.width - 28, 74);
            bool done = Daily.Done(i), claimed = Daily.Claimed(i);
            Fill(row, new Color(0, 0, 0, claimed ? .15f : .3f), 12);
            Panel(row, done && !claimed ? Gold : new Color(1, 1, 1, .12f), 12, 1.5f);
            Text(new Rect(row.x + 12, row.y + 8, row.width - 110, 34), Daily.Text(i), 12, claimed ? new Color(1, 1, 1, .45f) : Cream, TextAnchor.MiddleLeft, false);
            var bar = new Rect(row.x + 12, row.y + 46, row.width - 120, 14);
            Gauge(bar, (float)Daily.Progress(i) / Daily.Need(i), done ? Jade : Gold);
            Text(bar, $"{Daily.Progress(i)} / {Daily.Need(i)}", 9, Cream);

            var btn = new Rect(row.xMax - 96, row.y + 18, 86, 38);
            if (claimed)
            {
                Text(btn, "ĐÃ NHẬN", 11, new Color(1, 1, 1, .4f), TextAnchor.MiddleCenter, false);
                continue;
            }
            Icon(new Rect(btn.x + 4, btn.y - 14, 14, 14), coinIcon);
            Text(new Rect(btn.x + 20, btn.y - 16, 60, 18), "+" + Daily.Reward(i), 11, Gold, TextAnchor.MiddleLeft, false);
            if (SmallButton(btn, done ? "NHẬN" : "Chưa xong", done))
            {
                int g = Daily.Claim(i);
                FlyCoins(btn.center, g);
            }
        }

        // Thưởng thêm khi xong cả 3.
        var bonus = new Rect(box.x + 14, box.y + 56 + Daily.Count * 84 + 4, box.width - 28, 64);
        bool ready = Daily.AllClaimed && !Daily.BonusClaimed;
        Fill(bonus, new Color(.35f, .1f, .1f, ready ? .9f : .4f), 12);
        Panel(bonus, ready ? Gold : GoldDim, 12, 1.5f);
        Icon(new Rect(bonus.x + 8, bonus.y + 8, 48, 48), chestArt.texture);
        Text(new Rect(bonus.x + 62, bonus.y + 8, 140, 22), "Rương hoàn thành", 13, Gold, TextAnchor.MiddleLeft, false);
        Text(new Rect(bonus.x + 62, bonus.y + 30, 140, 22), $"Xong cả 3: +{Daily.BonusGold} vàng", 10, Cream, TextAnchor.MiddleLeft, false);
        if (Daily.BonusClaimed) Text(new Rect(bonus.xMax - 96, bonus.y + 13, 86, 38), "ĐÃ NHẬN", 11, new Color(1, 1, 1, .4f), TextAnchor.MiddleCenter, false);
        else if (SmallButton(new Rect(bonus.xMax - 96, bonus.y + 13, 86, 38), ready ? "MỞ" : "Còn khoá", ready))
            FlyCoins(bonus.center, Daily.ClaimBonus());

        if (ClosePanel(box)) lobbyPanel = Panel0.None;
    }

    // ----- Quà 7 ngày -----
    void DrawGift(float h)
    {
        var box = OpenPanel(h, 380, "QUÀ MỖI NGÀY");
        Text(new Rect(box.x, box.y + 30, box.width, 18), "Mỗi ngày mở game nhận 1 phần. Lỡ ngày không mất chuỗi!", 10, GoldDim, TextAnchor.MiddleCenter, false);
        bool ready = Daily.LoginReady;
        int step = Daily.LoginStep;
        int got = ready ? step : (step == 0 ? 7 : step); // số ô đã nhận trong vòng 7 ngày hiện tại
        float t = Time.unscaledTime;
        Rect todayCell = default;

        for (int i = 0; i < 7; i++)
        {
            // 6 ô nhỏ 3 cột x 2 hàng, ô ngày 7 to nằm dưới cùng.
            Rect cell = i < 6 ? new Rect(box.x + 18 + (i % 3) * 98, box.y + 58 + (i / 3) * 96, 88, 86)
                              : new Rect(box.x + 18, box.y + 250, 284, 64);
            bool past = i < got, today = ready && i == step;
            if (today) { todayCell = cell; Tinted(Grow(cell, 10), soft, new Color(1f, .75f, .3f, .4f + .2f * Mathf.Sin(t * 5))); }
            Fill(cell, today ? new Color(.5f, .15f, .12f) : new Color(0, 0, 0, past ? .2f : .35f), 12);
            Panel(cell, today ? Gold : i == 6 ? GoldDim : new Color(1, 1, 1, .15f), 12, today ? 2 : 1.5f);
            Text(new Rect(cell.x, cell.y + 4, cell.width, 16), "Ngày " + (i + 1), 10, today ? Gold : GoldDim, TextAnchor.MiddleCenter, false);
            float iconSize = i == 6 ? 34 : 28;
            var ic = i == 6 ? new Rect(cell.x + 90, cell.y + 20, iconSize, iconSize) : new Rect(cell.center.x - iconSize / 2, cell.y + 24, iconSize, iconSize);
            Icon(ic, i == 6 ? chestArt.texture : coinIcon);
            var amount = i == 6 ? new Rect(ic.xMax + 8, cell.y + 22, 100, 30) : new Rect(cell.x, cell.y + 56, cell.width, 22);
            Text(amount, Daily.LoginGold[i].ToString(), i == 6 ? 18 : 14, Gold, i == 6 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            if (past)
            {
                Panel(cell, new Color(0, 0, 0, .5f), 12);
                Text(new Rect(cell.x, cell.y + 30, cell.width, 24), "ĐÃ NHẬN", 11, Jade);
            }
        }

        var btn = new Rect(box.x + 70, box.yMax - 56, 180, 44);
        if (ready)
        {
            if (BigButton(btn, "NHẬN QUÀ"))
                FlyCoins(todayCell.center, Daily.ClaimLogin());
        }
        else Text(btn, "Quay lại vào ngày mai nhé!", 12, Cream, TextAnchor.MiddleCenter, false);

        if (ClosePanel(box)) lobbyPanel = Panel0.None;
    }

    // ----- Cài đặt -----
    void DrawSettings(float h)
    {
        var box = OpenPanel(h, 300, "CÀI ĐẶT");
        float y = box.y + 44;
        var rows = new[] { new Rect(box.x + 26, y, box.width - 52, 44), new Rect(box.x + 26, y + 54, box.width - 52, 44), new Rect(box.x + 26, y + 108, box.width - 52, 44) };
        bool sound = Toggle(rows[0], "Âm thanh", Sfx.SoundOn);
        if (sound != Sfx.SoundOn) Sfx.SoundOn = sound;
        bool music = Toggle(rows[1], "Nhạc nền", Sfx.MusicOn);
        if (music != Sfx.MusicOn) { Sfx.MusicOn = music; sfx.ApplySettings(); }
        bool vibe = Toggle(rows[2], "Rung", VibrateOn);
        if (vibe != VibrateOn) { VibrateOn = vibe; Haptic(30); }
        for (int i = 0; i < 2; i++) Panel(new Rect(rows[i].x, rows[i].yMax + 5, rows[i].width, 1), new Color(1, 1, 1, .08f), 0);
        Text(new Rect(box.x, box.yMax - 40, box.width, 18), "Thạch Sanh: Đêm Săn Chằn · bản 1.0", 10, GoldDim, TextAnchor.MiddleCenter, false);
        if (ClosePanel(box)) { lobbyPanel = Panel0.None; PlayerPrefs.Save(); }
    }

    // ----- Đồng xu bay vào ô vàng -----
    // Số vàng hiển thị chạy dần lên khi từng đồng xu bay tới, thay vì nhảy ngay.
    class FlyCoin { public Vector2 from; public float start; public int value; }
    readonly List<FlyCoin> flyCoins = new List<FlyCoin>();
    float shownGold = -1, goldBumpAt = -10;
    Vector2 goldTarget = new Vector2(296, 30);

    void FlyCoins(Vector2 from, int gold)
    {
        if (gold <= 0) return;
        sfx.Play("coin", .6f);
        Haptic(20);
        int n = Mathf.Clamp(gold / 20, 6, 14);
        for (int i = 0; i < n; i++)
            flyCoins.Add(new FlyCoin { from = from + Random.insideUnitCircle * 26, start = Time.unscaledTime + i * .04f, value = gold / n + (i < gold % n ? 1 : 0) });
        shownGold -= gold; // lùi lại, các đồng xu bay tới sẽ cộng dần
    }

    void TickGold()
    {
        if (shownGold < 0 && flyCoins.Count == 0) shownGold = Meta.Gold;
        // Vàng thay đổi ở nơi khác (Lò Rèn, kết thúc trận): khớp lại ngay khi không có xu đang bay.
        if (flyCoins.Count == 0) shownGold = Meta.Gold;
    }

    void DrawFlyingCoins()
    {
        float now = Time.unscaledTime;
        for (int i = flyCoins.Count - 1; i >= 0; i--)
        {
            var c = flyCoins[i];
            float k = (now - c.start) / .6f;
            if (k < 0) { Icon(new Rect(c.from.x - 8, c.from.y - 8, 16, 16), coinIcon); continue; }
            if (k >= 1)
            {
                shownGold += c.value;
                goldBumpAt = now;
                flyCoins.RemoveAt(i);
                if (i % 3 == 0) sfx.Play("gem", .3f);
                continue;
            }
            // Bay theo đường cong: vọt lên rồi lao vào ô vàng.
            float e = k * k;
            Vector2 mid = new Vector2((c.from.x + goldTarget.x) / 2, Mathf.Min(c.from.y, goldTarget.y) - 60);
            Vector2 p = Vector2.Lerp(Vector2.Lerp(c.from, mid, e), Vector2.Lerp(mid, goldTarget, e), e);
            float size = Mathf.Lerp(18, 12, k);
            Icon(new Rect(p.x - size / 2, p.y - size / 2, size, size), coinIcon);
        }
        if (flyCoins.Count == 0 && shownGold != Meta.Gold) shownGold = Meta.Gold;
    }
}
