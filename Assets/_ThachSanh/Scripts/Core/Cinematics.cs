using UnityEngine;

// Các đoạn hoạt ảnh: vào trận (vòng tròn mở ra + tên màn) và hạ boss (quay chậm, nổ liên hoàn).
// Cùng với rời trận về sảnh.
public partial class SanChanGame
{
    const float StageIntroTime = 2.6f, BossDeathTime = 3.4f;
    float stageIntroT, bossDeathT, nextBoom, lobbyTime;
    Vector2 bossDeathPos;
    SpriteRenderer bossCorpse;
    bool finalBlast, swept;

    // ----- Vào trận -----
    void BeginStageIntro()
    {
        stageIntroT = StageIntroTime;
        sfx.Play("dash", .7f);
    }

    // Trả về true nếu đang chiếu đoạn vào trận (khi đó trận chưa chạy).
    bool StageIntroStep()
    {
        if (stageIntroT <= 0) return false;
        stageIntroT -= Time.unscaledDeltaTime;
        float k = 1 - Mathf.Clamp01(stageIntroT / StageIntroTime);
        // Camera bắt đầu sát nhân vật rồi kéo ra tầm chơi bình thường.
        float ease = 1 - Mathf.Pow(1 - Mathf.Clamp01((k - .15f) / .7f), 3);
        cam.orthographicSize = Mathf.Lerp(4.5f, 8f, ease);
        Vector2 me = hero.transform.position;
        cam.transform.position = new Vector3(me.x, me.y, -10);
        if (stageIntroT <= 0) { Banner("Sống sót và chờ " + S.BossName + "!"); sfx.Play("level", .6f); }
        return true;
    }

    // ----- Hạ boss -----
    void StartBossDeath(Unit boss, Vector2 at)
    {
        bossDeathT = BossDeathTime;
        bossDeathPos = at;
        nextBoom = 0;
        finalBlast = swept = false;
        // Giữ lại một "xác" boss để nhấp nháy và nổ tung.
        bossCorpse = Make("BossCorpse", boss.r.sprite, Color.white, at, boss.size, 6);
        bossCorpse.flipX = boss.r.flipX;
        // Mọi yêu quái còn lại chết theo (rơi ngọc, vàng như thường).
        foreach (var o in enemies) if (!o.boss) o.hp = 0;
        ClearBossAttacks();
        Time.timeScale = .3f;
        shake = .8f; flashScreen = .4f;
        sfx.Play("thunder", 1f);
    }

    void ClearBossAttacks()
    {
        foreach (var z in hazards) Destroy(z.r.gameObject);
        foreach (var g in globs) { Destroy(g.r.gameObject); Destroy(g.shadow.gameObject); }
        foreach (var p in pools) { Destroy(p.body.gameObject); Destroy(p.rim.gameObject); }
        foreach (var c in chevrons) Destroy(c.gameObject);
        if (diveShadow != null) Destroy(diveShadow.gameObject);
        if (diveRing != null) Destroy(diveRing.gameObject);
        hazards.Clear(); globs.Clear(); pools.Clear(); chevrons.Clear(); twisters.Clear();
        diveShadow = diveRing = null;
    }

    // Gửi số liệu một trận cho nhiệm vụ ngày.
    void RecordRun(bool bossKilled, int gold)
    {
        int evolved = 0;
        for (int i = 0; i < 11; i++) if (skills.Evolved((Skill)i)) evolved++;
        Daily.RecordRun(kills, time, gold, bossKilled, thunders, evolved, level);
    }

    // Trả về true nếu đang chiếu đoạn hạ boss.
    bool BossDeathStep()
    {
        if (bossDeathT <= 0) return false;
        float ud = Time.unscaledDeltaTime;
        bossDeathT -= ud;
        // Dọn xác các yêu quái chết theo boss (không làm được ngay lúc boss chết vì khi đó đang duyệt danh sách).
        if (!swept) { RemoveDead(); swept = true; }
        float k = 1 - Mathf.Clamp01(bossDeathT / BossDeathTime);

        // Camera lướt tới chỗ boss và áp sát.
        Vector3 target = new Vector3(bossDeathPos.x, bossDeathPos.y, -10);
        cam.transform.position = Vector3.Lerp(cam.transform.position, target, ud * 4) + (Vector3)(Random.insideUnitCircle * shake * .5f);
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, 5.5f, ud * 3);
        shake = Mathf.Max(0, shake - ud);

        if (bossCorpse != null)
        {
            // Nhấp nháy đỏ trắng và rung, co lại dần.
            bossCorpse.color = Mathf.Sin(Time.unscaledTime * 40) > 0 ? new Color(1f, .35f, .35f) : Color.white;
            bossCorpse.transform.position = bossDeathPos + Random.insideUnitCircle * .12f;
            if (k < .62f && Time.unscaledTime >= nextBoom)
            {
                // Nổ liên hoàn quanh xác boss, nhịp nhanh dần.
                nextBoom = Time.unscaledTime + Mathf.Lerp(.22f, .07f, k / .62f);
                Vector2 at = bossDeathPos + Random.insideUnitCircle * 1.4f;
                fx.Shockwave(at, new Color(1f, .75f, .35f), Random.Range(.8f, 1.8f), .4f);
                fx.Sparks(at, new Color(1f, .6f, .3f), 6, 9);
                fx.Glow(at, new Color(1f, .8f, .4f, .8f), 2f, .3f, 7);
                shake = Mathf.Max(shake, .25f);
                sfx.Play("die", .5f);
            }
            if (k >= .62f && !finalBlast)
            {
                // Cú nổ cuối: chớp trắng, sét, xác boss biến mất.
                finalBlast = true;
                flashScreen = .8f; shake = 1f;
                for (int i = 0; i < 6; i++) fx.Lightning(bossDeathPos + Random.insideUnitCircle * 2.5f, .6f, 1.6f);
                fx.Shockwave(bossDeathPos, Color.white, 7, .7f);
                fx.Sparks(bossDeathPos, Gold, 40, 14);
                sfx.Play("thunder", 1f);
                Destroy(bossCorpse.gameObject);
                bossCorpse = null;
                Time.timeScale = .6f;
            }
        }

        if (bossDeathT <= 0)
        {
            Time.timeScale = 1;
            EndRun(true);
        }
        return true;
    }

    // ----- Boss xuất hiện -----
    // Dòng thời gian (k từ 0 đến 1):
    //   0   - .22  cảnh báo đỏ, mặt đất chỗ boss sắp ra phát sáng
    //   .22 - .42  camera lướt tới chỗ boss, zoom vào
    //   .42        boss trồi lên (Chằn Tinh) hoặc bổ nhào xuống (Đại Bàng): sóng xung kích, rung, sét
    //   .5  - .84  băng tên boss
    //   .84 - 1    camera quay về nhân vật
    const float BossIntroTime = 4f;
    float bossIntroT, nextRumble;
    Vector2 bossIntroPos;
    bool bossLanded;

    // Chọn chỗ boss xuất hiện: cách nhân vật khoảng 6 ô, trong map, không rơi vào vực hay vách.
    Vector2 BossSpawnPoint(Vector2 me)
    {
        for (int i = 0; i < 16; i++)
        {
            float a = (90 + (i + 1) / 2 * 22.5f * (i % 2 == 0 ? 1 : -1)) * Mathf.Deg2Rad; // thử phía trên trước, rồi xoè dần sang hai bên
            Vector2 p = KeepInside(me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6, 2);
            if (!TileBlocks(p, 1.2f) && !Blocked(p) && !TanCayMo.Covers(p, 1.5f) && (p - me).magnitude > 3.5f) return p;
        }
        // Quanh nhân vật toàn cây: thử xa hơn một chút, chỉ cần không bị tán che và không vào vực.
        for (int i = 0; i < 24; i++)
        {
            Vector2 p = KeepInside(me + Random.insideUnitCircle.normalized * Random.Range(4f, 9f), 2);
            if (!TileBlocks(p, 1.2f) && !TanCayMo.Covers(p, 1f)) return p;
        }
        return KeepInside(me + Vector2.up * 6, 2);
    }

    void BeginBossIntro(Vector2 at)
    {
        bossIntroT = BossIntroTime;
        bossIntroPos = at;
        bossLanded = false;
        nextRumble = 0;
        if (boss != null)
        {
            boss.r.transform.localScale = Vector3.zero; // ẩn cho đến lúc xuất hiện
            boss.r.sortingOrder = 450;                  // trong đoạn chiếu, boss luôn vẽ trên cây và sương
        }
        sfx.Play("hurt", .8f);
    }

    bool BossIntroStep()
    {
        if (bossIntroT <= 0) return false;
        float ud = Time.unscaledDeltaTime;
        bossIntroT -= ud;
        float k = 1 - Mathf.Clamp01(bossIntroT / BossIntroTime);
        Vector2 me = hero.transform.position;
        Vector2 heroView = CameraTarget(me);
        bool flier = stageIndex == 1;

        // Camera: giữ ở nhân vật -> lướt tới boss -> giữ -> quay về.
        float go = EaseOut((k - .2f) / .2f), back = Mathf.SmoothStep(0, 1, (k - .84f) / .16f);
        Vector2 view = Vector2.Lerp(Vector2.Lerp(heroView, bossIntroPos, go), heroView, back);
        cam.orthographicSize = Mathf.Lerp(Mathf.Lerp(8, 5.2f, go), 8, back);
        shake = Mathf.Max(0, shake - ud);
        view += Random.insideUnitCircle * shake * .6f;
        cam.transform.position = new Vector3(view.x, view.y, -10);

        // Trước khi xuất hiện: đất rung, vòng sáng đỏ ở chỗ boss, bóng đen to dần.
        if (!bossLanded && Time.unscaledTime >= nextRumble)
        {
            nextRumble = Time.unscaledTime + .12f;
            float grow = Mathf.Clamp01(k / .42f);
            fx.Glow(bossIntroPos, new Color(.9f, .1f, .15f, .5f), 2 + grow * 4, .25f, 1);
            if (!flier) fx.Sparks(bossIntroPos + Random.insideUnitCircle * 1.5f, new Color(.45f, .35f, .3f), 2, 4);
            shake = Mathf.Max(shake, .08f + grow * .25f);
        }

        if (boss != null)
        {
            var tr = boss.r.transform;
            boss.r.flipX = me.x < bossIntroPos.x;
            if (!bossLanded && flier && k > .3f)
            {
                // Đại Bàng bổ nhào từ trên trời xuống.
                float f = Mathf.Clamp01((k - .3f) / .12f);
                tr.localScale = Vector3.one * boss.baseScale * Mathf.Lerp(1.8f, 1f, f);
                tr.position = bossIntroPos + Vector2.up * (1 - f * f) * 9;
                boss.r.color = new Color(1, 1, 1, f);
            }
            if (!bossLanded && k >= .42f)
            {
                bossLanded = true;
                tr.position = bossIntroPos;
                boss.r.color = boss.color;
                shake = 1.1f; flashScreen = .35f;
                fx.Shockwave(bossIntroPos, new Color(1f, .35f, .3f), 7, .6f);
                fx.Shockwave(bossIntroPos, Color.white, 4, .35f);
                fx.Sparks(bossIntroPos, flier ? new Color(1f, .85f, .5f) : new Color(.5f, .4f, .32f), 30, 12);
                for (int i = 0; i < 4; i++) fx.Lightning(bossIntroPos + Random.insideUnitCircle * 3, .45f, 1.3f);
                sfx.Play("thunder", 1f);
                // Quái thường quanh đó bị hất văng ra.
                foreach (var e in enemies)
                {
                    if (e.boss) continue;
                    Vector2 d = (Vector2)e.r.transform.position - bossIntroPos;
                    if (d.magnitude < 5) e.r.transform.position = KeepInside(bossIntroPos + d.normalized * 5.5f, .5f);
                }
            }
            if (bossLanded)
            {
                // Bật lên quá đà rồi về cỡ thật, sau đó "gầm" phập phồng.
                float t = (k - .42f) / .1f;
                float s = t < 1 ? (flier ? 1 + .25f * Mathf.Sin(t * Mathf.PI) : EaseOut(t) * 1.25f) : 1.25f - .25f * Mathf.Clamp01((k - .52f) / .06f);
                if (k > .58f && k < .84f) s = 1 + .06f * Mathf.Sin(Time.unscaledTime * 18) * (1 - (k - .58f) / .26f);
                if (k >= .84f) s = 1;
                tr.localScale = Vector3.one * boss.baseScale * Mathf.Max(.01f, s);
            }
        }

        if (bossIntroT <= 0)
        {
            if (boss != null)
            {
                boss.r.transform.localScale = Vector3.one * boss.baseScale;
                boss.r.color = boss.color;
                boss.r.sortingOrder = 4; // trả về lớp bình thường; cây che thì tán tự mờ
            }
            shake = 0;
            sfx.Play("level", .5f);
        }
        return true;
    }

    // ----- Về sảnh -----
    // Rời trận: vàng và phép đã nhặt trong trận này bị bỏ (chưa cộng vào kho). Nâng cấp Lò Rèn vẫn giữ.
    void ReturnToLobby()
    {
        // Bỏ trận giữa chừng: vàng mất, nhưng số quái đã hạ, thời gian sống... vẫn tính cho nhiệm vụ ngày.
        if (!banked && hero != null && time > 5) RecordRun(false, 0);
        userPaused = false;
        confirmQuit = 0;
        best = -1;
        Time.timeScale = 1;
        Restart();
        intro = true;
        lobbyTime = Time.unscaledTime;
    }
}
