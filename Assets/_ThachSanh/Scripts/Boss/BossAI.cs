using System.Collections.Generic;
using UnityEngine;

// Boss: đuổi theo, báo trước rồi ra chiêu. Còn nửa máu thì nổi giận (nhanh và dữ hơn).
// Chằn Tinh: Lao tới, Phun độc, Mưa độc, Gọi rắn. Đại Bàng Tinh: Mưa lông vũ, Bổ nhào, Gió lốc, Gọi bầy chim.
public partial class SanChanGame
{
    enum BossState { Chase, Windup, Dashing, Recover, Airborne }
    enum BossMove { Dash, Spit, PoisonRain, Summon, Feathers, Dive, Tornado, SummonHawks }

    // Viên độc bay thẳng (chiêu phun quạt).
    class Hazard { public SpriteRenderer r; public Vector2 v; public float life, radius, damage; }

    // Cục độc bay vòng cung từ miệng boss, rơi xuống thành bãi độc. Bóng dưới đất lớn dần để báo trước.
    class Glob { public SpriteRenderer r, shadow; public Vector2 from, to; public float t, flight; }

    // Bãi độc: tồn tại vài giây, đứng trong đó bị rút máu từ từ và chạy chậm lại.
    class Pool { public SpriteRenderer body, rim; public Vector2 at; public float radius, life, total; }

    readonly List<Hazard> hazards = new List<Hazard>();
    readonly List<Glob> globs = new List<Glob>();
    readonly List<Pool> pools = new List<Pool>();
    readonly List<SpriteRenderer> chevrons = new List<SpriteRenderer>();

    // Gió lốc: đuổi chậm theo người chơi, chạm vào bị đẩy văng và mất máu.
    class Twister { public Vector2 at; public float life, seed; }
    readonly List<Twister> twisters = new List<Twister>();

    // Bổ nhào: boss bay lên, bóng dưới đất bám theo người chơi, khoá vị trí rồi đáp xuống.
    SpriteRenderer diveShadow, diveRing;
    float diveT, diveTotal;
    int pendingKind;
    readonly List<Vector2> pendingSnakes = new List<Vector2>();
    BossState bossState;
    BossMove bossMove, lastMove;
    float bossTimer, heroGuard;
    bool enraged, inPoison;
    Vector2 dashDir;
    Sprite chevronArt;

    static readonly Color Venom = new Color(.45f, 1f, .3f);

    void ResetBoss()
    {
        hazards.Clear(); globs.Clear(); pools.Clear(); chevrons.Clear(); pendingSnakes.Clear(); twisters.Clear();
        diveShadow = diveRing = null;
        bossState = BossState.Chase; bossTimer = 2.5f; heroGuard = 0;
        enraged = inPoison = false; lastMove = BossMove.Summon;
        if (chevronArt == null) chevronArt = MakeChevron();
    }

    // Mũi tên hình chữ V, dùng để vẽ đường lao của boss.
    static Sprite MakeChevron()
    {
        var t = new Texture2D(32, 32) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Mathf.Abs(x - 10 - Mathf.Abs(y - 15.5f) * .9f);
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(5 - d)));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f), 32);
    }

    SpriteRenderer Tint(SpriteRenderer r, Color c) { r.color = c; return r; }

    void BossIntro(Vector2 at)
    {
        ResetBoss();
        BeginBossIntro(at);
    }

    // Đòn đánh trúng một lần: có 0,25 giây miễn thương để không bị trúng dồn.
    void HurtHero(float amount)
    {
        if (dashLeft > 0 || heroGuard > 0 || over) return;
        heroGuard = .25f;
        hp -= amount * (1 - .08f * Lv(Skill.Armor));
        sfx.Play("hurt");
        Haptic(35);
        shake = .3f; redFlash = .35f;
        if (hp <= 0) OnHeroDown();
    }

    // Gọi trong MoveEnemies thay cho việc đi thẳng tới người chơi.
    void BossThink(Unit e, Vector2 me, float dt)
    {
        Vector2 pos = e.r.transform.position;
        bossTimer -= dt;

        if (!enraged && e.hp < e.maxHp / 2)
        {
            enraged = true;
            e.color = e.tint = new Color(.9f, .2f, .35f);
            shake = .6f; flashScreen = .25f;
            fx.Shockwave(pos, Blood, 6, .5f);
            sfx.Play("thunder", 1f);
            Banner(S.BossShort + " NỔI GIẬN!");
        }
        float rage = enraged ? 1.5f : 1;

        switch (bossState)
        {
            case BossState.Chase:
                e.r.transform.position = Vector2.MoveTowards(pos, me, e.speed * rage * dt);
                if (bossTimer <= 0) StartMove(e, me);
                break;

            case BossState.Windup:
                e.r.transform.position = pos + Random.insideUnitCircle * .04f;
                if (bossMove == BossMove.Dash) ChargeUp(e, pos);
                if (bossTimer <= 0) ActMove(e, me);
                break;

            case BossState.Dashing:
                e.r.transform.position = pos + dashDir * 17 * dt;
                var size = (Vector2)e.r.transform.localScale;
                fx.Emit(e.r.sprite, pos, new Color(1f, .7f, .3f, .35f), .3f, size, size, Vector2.zero, 0, 3);
                fx.Emit(fx.Soft, pos - dashDir * e.size * .5f + Random.insideUnitCircle * .6f, new Color(.7f, .6f, .5f, .5f),
                        .5f, Vector2.one * .8f, Vector2.one * 1.8f, -dashDir * 2, 0, 1); // bụi tung
                if (bossTimer <= 0) Recover(e);
                break;

            case BossState.Airborne:
                Dive(e, me, dt);
                break;

            case BossState.Recover:
                if (bossTimer <= 0) { bossState = BossState.Chase; bossTimer = enraged ? 1.2f : 2.2f; }
                break;
        }
    }

    // Gồng trước khi lao: năng lượng hút vào người boss, mũi tên vàng chạy dọc đường lao.
    void ChargeUp(Unit e, Vector2 pos)
    {
        float k = 1 - Mathf.Clamp01(bossTimer / (enraged ? .6f : .9f));
        e.r.color = Color.Lerp(e.color, new Color(1f, .85f, .5f), .5f * k + .3f * Mathf.Sin(time * 30) * k);
        for (int n = 0; n < 2; n++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            fx.Emit(fx.Soft, pos + dir * 3.2f, new Color(1f, .75f, .35f, .9f), .3f,
                    Vector2.one * .45f, Vector2.one * .1f, -dir * 13, 0, 5);
        }
        fx.Glow(pos, new Color(1f, .7f, .3f, .25f + .35f * k), e.size * (1.2f + k), .05f, 3);

        for (int i = 0; i < chevrons.Count; i++)
        {
            float wave = Mathf.Max(0, Mathf.Sin(time * 14 - i * .8f));
            chevrons[i].color = new Color(1f, .8f, .35f, (.15f + .75f * wave) * Mathf.Min(1, k * 3));
            chevrons[i].transform.localScale = Vector3.one * (.9f + .25f * wave);
        }
    }

    void StartMove(Unit e, Vector2 me)
    {
        // Chọn ngẫu nhiên, không lặp lại chiêu vừa dùng.
        do bossMove = S.Moves[Random.Range(0, S.Moves.Length)]; while (bossMove == lastMove);
        lastMove = bossMove;
        bossState = BossState.Windup;
        Vector2 pos = e.r.transform.position;

        switch (bossMove)
        {
            case BossMove.Dash:
                bossTimer = enraged ? .6f : .9f;
                dashDir = (me - pos).normalized;
                float angle = Mathf.Atan2(dashDir.y, dashDir.x) * Mathf.Rad2Deg;
                for (int i = 0; i < 8; i++)
                {
                    var c = Tint(Make("Chevron", chevronArt, Color.white, pos + dashDir * (1.8f + i * 1.25f), .9f, 0),
                                 new Color(1f, .8f, .35f, 0));
                    c.transform.rotation = Quaternion.Euler(0, 0, angle);
                    chevrons.Add(c);
                }
                sfx.Play("dash", .4f);
                break;
            case BossMove.Spit:
                bossTimer = .6f;
                fx.Glow(pos, new Color(.4f, 1f, .3f, .6f), 3, .6f, 5);
                break;
            case BossMove.PoisonRain:
                bossTimer = .5f;
                fx.Glow(pos, new Color(.4f, 1f, .3f, .7f), 3.5f, .5f, 5);
                break;
            case BossMove.Summon:
            case BossMove.SummonHawks:
                bossTimer = .7f;
                fx.Shockwave(pos, bossMove == BossMove.Summon ? new Color(.4f, 1f, .4f) : new Color(1f, .8f, .5f), 3, .7f);
                break;
            case BossMove.Feathers:
                bossTimer = .6f;
                fx.Glow(pos, new Color(1f, .95f, .8f, .6f), 4, .6f, 5);
                break;
            case BossMove.Tornado:
                bossTimer = .7f;
                for (int i = 0; i < 12; i++)
                {
                    Vector2 d = Random.insideUnitCircle.normalized;
                    fx.Emit(fx.Ring, pos + d * 3, new Color(.85f, .9f, 1f, .6f), .6f, Vector2.one * .5f, Vector2.one * .2f, -d * 6, 0, 5);
                }
                break;
            case BossMove.Dive:
                // Không có thời gian gồng: cất cánh ngay, phần báo trước là cái bóng.
                bossState = BossState.Airborne;
                diveT = 0; diveTotal = enraged ? 1.6f : 2f;
                e.airborne = true;
                diveShadow = Tint(Make("DiveShadow", fx.Dot, Color.white, me, 3.6f, 0), new Color(0, 0, 0, 0));
                diveRing = Tint(Make("DiveRing", fx.Ring, Color.white, me, 4.6f, 0), new Color(1f, .5f, .3f, 0));
                fx.Shockwave(pos, new Color(1f, .9f, .7f), 3, .4f);
                sfx.Play("dash", .8f);
                Banner("Đại Bàng bay lên!");
                break;
        }
    }

    void Dive(Unit e, Vector2 me, float dt)
    {
        diveT += dt;
        float rise = Mathf.Clamp01(diveT / .45f);
        float lockAt = diveTotal - .45f;
        Vector2 shadow = diveShadow.transform.position;
        if (diveT < lockAt) shadow = Vector2.MoveTowards(shadow, me, (enraged ? 9 : 7) * dt);
        diveShadow.transform.position = shadow;
        diveRing.transform.position = shadow;

        // Boss to dần và mờ đi như bay vút lên cao.
        e.r.transform.localScale = Vector3.one * e.baseScale * (1 + rise * .8f);
        e.r.color = new Color(1, 1, 1, 1 - rise);
        e.r.transform.position = Vector2.MoveTowards(e.r.transform.position, shadow + Vector2.up * 6, 20 * dt);

        float k = Mathf.Clamp01(diveT / diveTotal);
        diveShadow.color = new Color(0, 0, 0, .15f + .45f * k);
        diveShadow.transform.localScale = Vector3.one * (1.5f + 2.1f * k);
        bool locked = diveT >= lockAt;
        diveRing.color = new Color(1f, .5f, .3f, locked ? .5f + .5f * Mathf.Sin(time * 40) : .35f);
        if (diveT < diveTotal) return;

        // Đáp xuống: rung mạnh, đá văng, ai đứng trong bóng bị trúng đòn nặng.
        e.airborne = false;
        e.r.transform.position = shadow;
        e.r.color = e.color;
        e.r.transform.localScale = Vector3.one * e.baseScale;
        fx.Shockwave(shadow, new Color(1f, .8f, .5f), 4, .45f);
        fx.Sparks(shadow, new Color(.75f, .65f, .55f), 24, 12);
        shake = .7f; freeze = .08f;
        sfx.Play("thunder", .7f);
        if (Vector2.Distance(shadow, me) < 2.2f) HurtHero(28);
        Destroy(diveShadow.gameObject); Destroy(diveRing.gameObject);
        diveShadow = diveRing = null;
        Recover(e);
    }

    void ActMove(Unit e, Vector2 me)
    {
        Vector2 pos = e.r.transform.position;
        switch (bossMove)
        {
            case BossMove.Dash:
                foreach (var c in chevrons) Destroy(c.gameObject);
                chevrons.Clear();
                fx.Shockwave(pos, new Color(1f, .8f, .4f), 2.5f, .25f);
                bossState = BossState.Dashing;
                bossTimer = 11 / 17f;
                shake = .3f;
                sfx.Play("dash", .9f);
                return;

            case BossMove.Spit:
                int count = enraged ? 15 : 9;
                float spread = enraged ? 110 : 70;
                Vector2 aim = (me - pos).normalized;
                for (int i = 0; i < count; i++)
                {
                    float angle = -spread / 2 + spread * i / (count - 1);
                    Vector2 dir = Quaternion.Euler(0, 0, angle) * aim;
                    hazards.Add(new Hazard
                    {
                        r = Tint(Make("Poison", fx.Dot, Color.white, pos + dir * 1.2f, .55f, 5), Venom),
                        v = dir * (enraged ? 6.5f : 5), life = 4, radius = .3f, damage = 10
                    });
                }
                sfx.Play("throw", .7f);
                break;

            case BossMove.PoisonRain:
                // Một cục nhắm thẳng người chơi, các cục còn lại rơi rải xung quanh.
                int drops = enraged ? 6 : 4;
                for (int i = 0; i < drops; i++)
                {
                    Vector2 to = i == 0 ? me : me + Random.insideUnitCircle * 4.5f;
                    globs.Add(new Glob
                    {
                        from = pos, to = to, flight = 1f + i * .12f,
                        r = Tint(Make("Glob", fx.Dot, Color.white, pos, .7f, 7), Venom),
                        shadow = Tint(Make("GlobShadow", fx.Dot, Color.white, to, .2f, 0), new Color(.1f, .3f, .05f, 0))
                    });
                }
                sfx.Play("throw", .8f);
                break;

            case BossMove.Summon:
            case BossMove.SummonHawks:
                bool hawks = bossMove == BossMove.SummonHawks;
                int count2 = enraged ? 9 : 6;
                pendingKind = hawks ? 1 : 0;
                for (int i = 0; i < count2; i++)
                {
                    float a = i * Mathf.PI * 2 / count2;
                    pendingSnakes.Add(me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (hawks ? 8 : 6));
                }
                Banner(hawks ? "Bầy diều hâu lao tới!" : "Rắn con kéo đến!");
                break;

            case BossMove.Feathers:
                // Hai vòng lông vũ lệch nhau, chừa khe để len qua.
                int ring = enraged ? 22 : 14;
                for (int wave = 0; wave < 2; wave++)
                    for (int i = 0; i < ring; i++)
                    {
                        float a = (i + wave * .5f) * 360f / ring;
                        Vector2 dir = Quaternion.Euler(0, 0, a) * Vector2.right;
                        var f = Make("FeatherShot", PixelArt.Feather, Color.white, pos + dir * (1.5f - wave * .8f), .7f, 5);
                        f.transform.rotation = Quaternion.Euler(0, 0, a - 90);
                        hazards.Add(new Hazard { r = f, v = dir * (5.5f - wave * 1.5f), life = 4, radius = .25f, damage = 9 });
                    }
                sfx.Play("throw", .8f);
                break;

            case BossMove.Tornado:
                int count3 = enraged ? 3 : 2;
                for (int i = 0; i < count3; i++)
                    twisters.Add(new Twister { at = pos + Random.insideUnitCircle * 2.5f, life = enraged ? 7 : 6, seed = i * 2.1f });
                Banner("Gió lốc nổi lên!");
                sfx.Play("dash", .9f);
                break;
        }
        Recover(e);
    }

    void Recover(Unit e)
    {
        bossState = BossState.Recover;
        bossTimer = enraged ? .4f : .8f;
        e.r.color = e.color;
    }

    // Thêm rắn con SAU khi duyệt xong danh sách quái (thêm trong lúc duyệt sẽ gây lỗi).
    void SpawnPendingSnakes(Vector2 me)
    {
        foreach (var at in pendingSnakes)
        {
            AddEnemy(me, pendingKind, at);
            var s = enemies[enemies.Count - 1];
            if (pendingKind == 1) { s.swoop = Random.Range(.2f, .8f); fx.Glow(at, new Color(1f, .8f, .5f, .7f), 1.5f, .4f, 5); continue; }
            s.r.sprite = bossSprite;
            float width = Mathf.Max(bossSprite.bounds.size.x, bossSprite.bounds.size.y);
            s.baseScale = s.size / width;
            s.tint = new Color(.35f, .85f, .4f);
            s.speed = 2.6f;
            fx.Glow(at, new Color(.4f, 1f, .4f, .7f), 1.5f, .4f, 5);
        }
        pendingSnakes.Clear();
    }

    void UpdateHazards(float dt, Vector2 me)
    {
        heroGuard -= dt;
        SpawnPendingSnakes(me);

        for (int i = hazards.Count - 1; i >= 0; i--)
        {
            var z = hazards[i];
            z.life -= dt;
            Vector2 at = (Vector2)z.r.transform.position + z.v * dt;
            z.r.transform.position = at;
            bool hit = Vector2.Distance(at, me) < z.radius + .35f;
            if (hit) HurtHero(z.damage);
            if (hit || z.life <= 0) { Destroy(z.r.gameObject); hazards.RemoveAt(i); }
        }

        for (int i = globs.Count - 1; i >= 0; i--)
        {
            var g = globs[i];
            g.t += dt;
            float k = Mathf.Clamp01(g.t / g.flight);
            // Bay vòng cung: cao nhất ở giữa đường, to dần khi lên cao.
            Vector2 at = Vector2.Lerp(g.from, g.to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 4;
            g.r.transform.position = at;
            g.r.transform.localScale = Vector3.one * (.6f + .5f * Mathf.Sin(k * Mathf.PI));
            fx.Emit(fx.Soft, at, new Color(.5f, 1f, .3f, .5f), .25f, Vector2.one * .5f, Vector2.one * .1f, Vector2.zero, 0, 6);
            g.shadow.transform.localScale = Vector3.one * (.4f + 2.4f * k);
            g.shadow.color = new Color(.1f, .3f, .05f, .5f * k);
            if (k < 1) continue;

            AddPool(g.to);
            Destroy(g.r.gameObject); Destroy(g.shadow.gameObject);
            globs.RemoveAt(i);
        }

        for (int i = twisters.Count - 1; i >= 0; i--)
        {
            var w = twisters[i];
            w.life -= dt;
            Vector2 chase = (me - w.at).normalized;
            Vector2 side = new Vector2(-chase.y, chase.x) * Mathf.Sin(time * 2 + w.seed);
            w.at += (chase * 2.3f + side * 1.5f) * dt;
            float fade = Mathf.Clamp01(w.life);
            // Phễu gió: các vòng chồng lên nhau, càng lên cao càng rộng và lắc.
            for (int k = 0; k < 6; k++)
            {
                Vector2 at = w.at + new Vector2(Mathf.Sin(time * 9 + k + w.seed) * .12f * k, k * .42f);
                fx.Emit(fx.Ring, at, new Color(.85f, .9f, 1f, .45f * fade), .09f,
                        new Vector2(.6f + k * .32f, .25f + k * .1f), new Vector2(.7f + k * .35f, .3f + k * .1f), Vector2.zero, 0, 6);
            }
            if (Random.Range(0f, 1f) < dt * 20)
                fx.Emit(fx.Soft, w.at + Random.insideUnitCircle * .6f, new Color(.7f, .65f, .55f, .5f * fade), .5f,
                        Vector2.one * .5f, Vector2.one * 1.2f, Random.insideUnitCircle * 2, 0, 1);

            if (Vector2.Distance(w.at, me) < 1.1f && dashLeft <= 0 && !over)
            {
                HurtHero(8);
                hero.transform.position = (Vector2)hero.transform.position + (me - w.at).normalized * 3 * dt; // bị cuốn văng
            }
            if (w.life <= 0) twisters.RemoveAt(i);
        }

        inPoison = false;
        for (int i = pools.Count - 1; i >= 0; i--)
        {
            var p = pools[i];
            p.life -= dt;
            float fade = Mathf.Min(1, (p.total - p.life) * 6) * Mathf.Clamp01(p.life * 2); // hiện nhanh, tan dần
            float wobble = 1 + .04f * Mathf.Sin(time * 5 + p.at.x);
            p.body.transform.localScale = new Vector3(p.radius * 2 * wobble, p.radius * 1.7f / wobble, 1);
            p.body.color = new Color(.25f, .75f, .15f, .5f * fade);
            p.rim.color = new Color(.6f, 1f, .4f, .55f * fade);
            if (Random.Range(0f, 1f) < dt * 12) // bong bóng sủi lên
                fx.Emit(fx.Ring, p.at + Random.insideUnitCircle * p.radius * .8f, new Color(.7f, 1f, .5f, .8f * fade),
                        .5f, Vector2.one * .15f, Vector2.one * .4f, Vector2.up * .6f, 0, 1);

            if (Vector2.Distance(p.at, me) < p.radius * .9f && dashLeft <= 0 && !over)
            {
                inPoison = true;
                hp -= 14 * dt * (1 - .08f * Lv(Skill.Armor));
                redFlash = Mathf.Max(redFlash, .12f);
                if (hp <= 0) OnHeroDown();
            }
            if (p.life > 0) continue;
            Destroy(p.body.gameObject); Destroy(p.rim.gameObject);
            pools.RemoveAt(i);
        }
    }

    void AddPool(Vector2 at)
    {
        float radius = enraged ? 1.8f : 1.5f, life = enraged ? 5 : 4;
        pools.Add(new Pool
        {
            at = at, radius = radius, life = life, total = life,
            body = Tint(Make("Pool", fx.Soft, Color.white, at, radius * 2, -1), new Color(0, 0, 0, 0)),
            rim = Tint(Make("PoolRim", fx.Ring, Color.white, at, radius * 2, -1), new Color(0, 0, 0, 0))
        });
        fx.Sparks(at, Venom, 12, 8);
        fx.Shockwave(at, Venom, radius, .3f);
        shake = Mathf.Max(shake, .15f);
        sfx.Play("die", .5f);
    }
}
