using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Thạch Sanh: Đêm Săn Chằn. Gắn vào một GameObject rỗng rồi bấm Play.
public partial class SanChanGame : MonoBehaviour
{
    // Để trống thì game dùng hình tròn màu. Kéo ảnh (Sprite) vào để thay.
    public Sprite heroSprite, enemySprite, bossSprite, axeSprite;

    const float BossTime = 150;

    class Unit
    {
        public SpriteRenderer r; public float hp, maxHp, speed, size, flash, stun, orbitTimer, power;
        public bool boss, elite, airborne; public Color color, tint; public float baseScale, seed, swoop;
        public int kind;
    }
    class Shot
    {
        public SpriteRenderer r; public Vector2 dir; public float life = 1.2f, damage, speed, radius, spin;
        public int pierce; public readonly HashSet<Unit> hit = new HashSet<Unit>();
    }
    class Popup { public Vector2 pos; public string text; public float life = .6f; public bool big; }

    readonly List<Unit> enemies = new List<Unit>();
    readonly List<Shot> shots = new List<Shot>();
    readonly List<SpriteRenderer> chests = new List<SpriteRenderer>();
    readonly List<Popup> popups = new List<Popup>();
    readonly List<SpriteRenderer> bamboo = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> gems = new List<SpriteRenderer>();
    List<Skill> choices = new List<Skill>();
    readonly System.Random random = new System.Random();

    Sprite circle, gemArt, chestArt, arrowArt, bambooArt;
    Sprite[] enemyArt;
    Sfx sfx;
    Fx fx;
    Texture2D vignette;
    float redFlash, comboLeft, trailTimer, fireflyTimer, zoom;
    int combo;
    bool intro = true;
    const float UltCutTime = 1.1f;
    float ultCut;
    float freeze, flashScreen;
    Transform world;
    SpriteRenderer hero;
    Camera cam;
    float hp, time, axeTimer, bowTimer, zitherTimer, spawnTimer, hurtTimer, shake, waveLife, waveRadius, choiceTime;
    int level, xp, need, kills, nextElite, thunders;
    float dashReady, dashLeft, ultReady, bannerLeft;
    string banner = "";
    bool over, won, bossSpawned, userPaused;
    Skills skills;
    Unit boss;
    SpriteRenderer wave;
    Vector2 facing = new Vector2(1, 0);

    // Chỉ số tính từ cấp kỹ năng.
    int Lv(Skill k) => skills.Level(k);
    float Damage => 10 * (1 + .15f * Lv(Skill.Power)) * Meta.DamageBonus;
    float Cooldown => 1 - .08f * Lv(Skill.Haste);
    float Speed => (4.2f + .4f * Lv(Skill.Boots)) * Meta.SpeedBonus;
    float MaxHp => 100 + 20 * Lv(Skill.Vigor) + Meta.HealthBonus;
    float MagnetRange => 1.8f + Lv(Skill.Magnet) + Meta.ReachBonus;
    Vector2 dragStart;

    void Start()
    {
        Application.targetFrameRate = 60;
        circle = MakeCircle();
        SetupLoot();
        // Ô nào trống trong Inspector thì dùng hình pixel tự vẽ.
        if (heroSprite == null) heroSprite = PixelArt.Hero;
        if (axeSprite == null) axeSprite = PixelArt.Axe;
        if (bossSprite == null) bossSprite = PixelArt.Boss;
        Sprite imp = enemySprite != null ? enemySprite : PixelArt.Imp;
        SetupStages(imp);
        gemArt = PixelArt.Gem; chestArt = PixelArt.Chest; arrowArt = PixelArt.Arrow; bambooArt = PixelArt.Bamboo;
        sfx = gameObject.AddComponent<Sfx>();
        fx = new GameObject("Effects").AddComponent<Fx>();
        vignette = Vignette();
        cam = Camera.main;
        cam.orthographic = true;
        cam.orthographicSize = 8;
        cam.clearFlags = CameraClearFlags.SolidColor;
        Restart();
        lobbyTime = Time.unscaledTime; // cho sảnh chờ chạy hoạt ảnh xuất hiện
    }

    void Restart()
    {
        if (world != null) Destroy(world.gameObject);
        world = new GameObject("World").transform;
        enemies.Clear(); shots.Clear(); gems.Clear(); choices.Clear(); popups.Clear(); bamboo.Clear(); chests.Clear();
        nextElite = 0; dashReady = dashLeft = bannerLeft = 0; ultReady = 15;
        skills = new Skills();
        boss = null;
        ResetLoot();
        ResetBoss();
        strikes.Clear();
        slowMo = 0;
        Time.timeScale = 1;
        heldButton = -1;
        stageIntroT = bossDeathT = bossIntroT = 0;
        bossCorpse = null;
        confirmQuit = 0;
        pulledGems.Clear();
        hp = MaxHp; level = 1; xp = 0; need = 5; kills = 0; time = 0; thunders = 0;
        axeTimer = bowTimer = zitherTimer = spawnTimer = hurtTimer = shake = waveLife = 0;
        over = won = bossSpawned = userPaused = false;
        freeze = flashScreen = redFlash = comboLeft = zoom = 0;
        combo = 0;
        fx.Clear();

        enemyArt = S.Art;
        obstacles.Clear();
        ActivateHandPlaced(); // đồ đặt tay trước, để đồ rải tự động tránh chúng ra
        BuildScenery();
        hero = Make("Hero", heroSprite, new Color(1f, .75f, .3f), Vector2.zero, 1f, 5);
        wave = Make("Wave", null, new Color(1f, .9f, .5f, 0), Vector2.zero, 1f, 0);
    }

    // Viền tối quanh màn hình.
    static Texture2D Vignette()
    {
        var t = new Texture2D(64, 64) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 45f;
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((d - .45f) * 1.8f)));
            }
        t.Apply();
        return t;
    }

    // Đom đóm, vệt đạn, bóng mờ khi lướt, hào quang quanh nhân vật.
    void Ambient(float dt, Vector2 me)
    {
        comboLeft -= dt; redFlash -= dt;
        if (comboLeft <= 0) combo = 0;

        zoom = Mathf.Max(0, zoom - dt * 2);
        cam.orthographicSize = 8 - zoom;

        fireflyTimer -= dt;
        if (fireflyTimer <= 0)
        {
            fireflyTimer = .12f;
            fx.Emit(fx.Soft, me + Random.insideUnitCircle * 9, new Color(.8f, 1f, .4f, .8f), 1.6f,
                    Vector2.one * .35f, Vector2.one * .1f, Random.insideUnitCircle, 0, 1);
        }

        trailTimer -= dt;
        if (trailTimer > 0) return;
        trailTimer = .03f;
        foreach (var a in shots)
        {
            Vector2 at = a.r.transform.position;
            Color c = a.spin == 0 ? new Color(1f, .8f, .2f, .7f) : new Color(.6f, .85f, 1f, .5f);
            fx.Emit(fx.Soft, at, c, .18f, Vector2.one * a.radius * 2.4f, Vector2.one * .1f, default, 0, 2);
        }
        foreach (var b in bamboo)
            fx.Glow(b.transform.position, new Color(.4f, 1f, .3f, .45f), .8f, .16f, 2);
        foreach (var g in chests)
            fx.Glow(g.transform.position, new Color(1f, .85f, .2f, .35f), 2.4f, .1f);
        if (dashLeft > 0)
        {
            var size = (Vector2)hero.transform.localScale;
            fx.Emit(hero.sprite, me, new Color(1f, .85f, .4f, .6f), .25f, size, size, default, 0, 4);
        }
        fx.Glow(me, new Color(1f, .75f, .35f, .12f), 3f, .08f);
    }

    void Burst(Vector2 at, Color color, int count) => fx.Sparks(at, color, count);

    static Sprite MakeCircle()
    {
        var t = new Texture2D(64, 64);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31 - d)));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64);
    }

    // Có ảnh thì dùng ảnh, không thì dùng hình tròn tô màu. size tính theo đơn vị thế giới.
    SpriteRenderer Make(string name, Sprite art, Color color, Vector2 pos, float size, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(world);
        go.transform.position = pos;
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = art != null ? art : circle;
        r.color = art != null && art != circle ? Color.white : color;
        r.sortingOrder = order;
        float width = Mathf.Max(r.sprite.bounds.size.x, r.sprite.bounds.size.y);
        go.transform.localScale = Vector3.one * (size / width);
        return r;
    }

    // Cho các thành phần khác (ví dụ tán cây mờ) biết vị trí nhân vật.
    public bool HasHero => hero != null;
    public Vector2 HeroPos => hero.transform.position;
    // Tán cây cũng mờ đi khi boss đứng sau, kể cả lúc boss vừa xuất hiện.
    public bool HasBoss => boss != null && boss.hp > 0 && boss.r != null;
    public Vector2 BossPos => boss.r.transform.position;
    public float BossRadius => boss.size * .4f;

    // Đang chiếu đoạn vào trận hoặc hạ boss: không cho bấm nút tạm dừng.
    bool Paused2 => stageIntroT > 0 || bossDeathT > 0 || bossIntroT > 0;

    bool Paused => stageIntroT > 0 || bossDeathT > 0 || bossIntroT > 0 || intro || shopOpen || stageSelect || ultCut > 0 || over || userPaused || choices.Count > 0;

    void Update()
    {
        flashScreen -= Time.unscaledDeltaTime;
        if (ultCut > 0)
        {
            ultCut -= Time.unscaledDeltaTime;
            if (ultCut <= 0) ThunderStrike();
            return;
        }
        if (StageIntroStep() || BossIntroStep() || BossDeathStep()) return;
        if (Paused) return;
        // Khựng hình rất ngắn khi hạ yêu lớn cho đòn đánh "nặng" hơn.
        if (freeze > 0) { freeze -= Time.unscaledDeltaTime; return; }
        float dt = Time.deltaTime;
        time += dt;
        Vector2 me = hero.transform.position;

        Vector2 move = ReadMove();
        if (move.magnitude > .1f) facing = move.normalized;
        dashReady -= dt; dashLeft -= dt; ultReady -= dt; bannerLeft -= dt;
        var keys = Keyboard.current;
        if (keys != null && keys.spaceKey.wasPressedThisFrame) Dash();
        if (keys != null && keys.qKey.wasPressedThisFrame) Ultimate();
        Vector2 from = me;
        me += (dashLeft > 0 ? facing * 18 : move * Speed * (inPoison ? .65f : 1)) * dt;
        me = KeepInside(SlideTiles(from, MoveWithBridges(from, me, .35f), .35f), .4f);
        hero.transform.position = me;
        hero.flipX = facing.x < 0;
        hero.transform.rotation = Quaternion.Euler(0, 0, move.magnitude > .1f ? Mathf.Sin(time * 18) * 7 : 0);
        hero.color = dashLeft > 0 ? new Color(1, 1, 1, .4f) : Color.white;
        hp = Mathf.Min(MaxHp, hp + Lv(Skill.RicePot) * dt);

        Spawn(dt, me);
        Attack(dt, me);
        MoveShots(dt);
        SpinBamboo(dt, me);
        MoveEnemies(dt, me);
        UpdateHazards(dt, me);
        UpdateStrikes(dt);
        RemoveDead();
        CollectLoot(dt, me);
        CollectGems(dt, me);
        CollectChests(me);
        Ambient(dt, me);

        for (int i = popups.Count - 1; i >= 0; i--)
        {
            popups[i].life -= dt;
            popups[i].pos.y += dt;
            if (popups[i].life <= 0) popups.RemoveAt(i);
        }

        shake = Mathf.Max(0, shake - dt);
        Vector2 offset = Random.insideUnitCircle * shake;
        Vector2 view = CameraTarget(me);
        cam.transform.position = new Vector3(view.x + offset.x, view.y + offset.y, -10);
    }

    // Kéo ngón tay/chuột để di chuyển, hoặc dùng WASD.
    Vector2 ReadMove()
    {
        var move = Vector2.zero;
        float unit = Screen.width / 360f;
        bool touching = false;
        joyOn = false;

        // Điện thoại: một ngón kéo để chạy, ngón khác bấm nút cùng lúc.
        var screen = Touchscreen.current;
        if (screen != null)
            foreach (var touch in screen.touches)
            {
                Vector2 start = touch.startPosition.ReadValue();
                int button = ButtonAt(start, unit);
                if (button >= 0)
                {
                    PressButton(button, touch.press.wasPressedThisFrame, touch.press.wasReleasedThisFrame);
                    touching |= touch.press.isPressed;
                    continue;
                }
                if (!touch.press.isPressed) continue;
                touching = true;
                move = (touch.position.ReadValue() - start) / (Screen.width * .12f);
                joyOn = true; joyFrom = start; joyTo = touch.position.ReadValue();
            }

        // Máy tính: kéo chuột.
        var p = Pointer.current;
        if (!touching && p != null)
        {
            Vector2 now = p.position.ReadValue();
            if (p.press.wasPressedThisFrame) dragStart = now;
            int button = ButtonAt(dragStart, unit);
            if (button >= 0) PressButton(button, p.press.wasPressedThisFrame, p.press.wasReleasedThisFrame);
            else if (p.press.isPressed)
            {
                move = (now - dragStart) / (Screen.width * .12f);
                joyOn = true; joyFrom = dragStart; joyTo = now;
            }
        }
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.isPressed) move.y += 1;
            if (k.sKey.isPressed) move.y -= 1;
            if (k.aKey.isPressed) move.x -= 1;
            if (k.dKey.isPressed) move.x += 1;
        }
        return Vector2.ClampMagnitude(move, 1);
    }

    // Nút nào nằm dưới điểm chạm (toạ độ màn hình, gốc dưới trái). 0 = Lướt, 1 = Sấm, -1 = không có.
    static int ButtonAt(Vector2 at, float unit)
    {
        var dash = new Vector2(312, 108) * unit;
        var ult = new Vector2(312, 40) * unit;
        if (Vector2.Distance(at, dash) < 36 * unit) return 0;
        if (Vector2.Distance(at, ult) < 36 * unit) return 1;
        return -1;
    }

    // Nhấn nhanh thì dùng chiêu. Giữ quá HoldTime thì chỉ hiện mô tả, thả ra không dùng chiêu.
    const float HoldTime = .35f;
    int heldButton = -1;
    float heldSince;

    bool ShowingTip => heldButton >= 0 && Time.unscaledTime - heldSince >= HoldTime;

    void PressButton(int button, bool pressed, bool released)
    {
        if (pressed) { heldButton = button; heldSince = Time.unscaledTime; }
        if (!released || heldButton != button) return;
        if (!ShowingTip) { if (button == 0) Dash(); else Ultimate(); }
        heldButton = -1;
    }

    void Spawn(float dt, Vector2 me)
    {
        spawnTimer -= dt;
        if (spawnTimer <= 0)
        {
            spawnTimer = Mathf.Lerp(.9f, .45f, time / BossTime);
            int pack = 2 + (int)(time / 25); // càng lâu bầy càng đông
            for (int n = 0; n < pack && enemies.Count < 160; n++)
            {
                // 0 = thường, 1 = dơi nhanh (sau 30s), 2 = đá chậm trâu (sau 70s)
                int kind = 0;
                float roll = Random.Range(0f, 1f);
                if (time > 70 && roll < .08f) kind = 2;
                else if (time > 30 && roll < .35f) kind = 1;
                AddEnemy(me, kind);
            }
        }
        // 3 yêu tướng, hạ được thì rơi rương.
        if (nextElite < 3 && time >= 40 + nextElite * 35)
        {
            nextElite++;
            AddEnemy(me, 4);
            Banner("Yêu tướng xuất hiện!");
        }
        if (!bossSpawned && time >= BossTime) { bossSpawned = true; Vector2 at = BossSpawnPoint(me); AddEnemy(me, 3, at); BossIntro(at); }
    }

    void AddEnemy(Vector2 me, int kind, Vector2? at = null)
    {
        float[] sizes = { .8f, .55f, 1.3f, 3f, 1.8f };
        float[] speeds = { 1.8f, 3.2f, 1.1f, 1.6f, 1.7f };
        float[] healths = { 14 + time * .2f, 8 + time * .1f, 70 + time * .6f, 4000, 200 + time * 4 };
        float[] powers = { 6, 4, 12, 25, 15 };
        Color[] colors = { new Color(.85f, .3f, .3f), new Color(1f, .5f, .8f), new Color(.55f, .55f, .65f), new Color(.65f, .25f, .85f), new Color(1f, .55f, .1f) };

        Vector2 pos = at ?? me + Random.insideUnitCircle.normalized * 10;
        // Map có viền: thử hướng khác cho quái xuất hiện bên trong, cùng lắm thì kẹp vào trong.
        for (int tries = 0; bounded && at == null && tries < 8 && KeepInside(pos, 1) != pos; tries++)
            pos = me + Random.insideUnitCircle.normalized * 10;
        pos = KeepInside(pos, 1);
        // Không cho quái xuất hiện trong vực hay vách của map tự vẽ.
        for (int tries = 0; at == null && tries < 12 && TileBlocks(pos, .5f); tries++)
            pos = KeepInside(me + Random.insideUnitCircle.normalized * Random.Range(8f, 12f), 1);
        var e = new Unit
        {
            r = Make("Enemy", enemyArt[kind], colors[kind], pos, sizes[kind], kind == 3 ? 4 : 2),
            hp = healths[kind] * S.HpScale, maxHp = healths[kind] * S.HpScale, speed = speeds[kind], size = sizes[kind],
            power = powers[kind] * S.PowerScale, boss = kind == 3, elite = kind == 4, kind = kind,
            swoop = Random.Range(1f, 2.5f)
        };
        if (kind == 3 && stageIndex == 1) { e.size = 3.4f; e.r.transform.localScale *= 3.4f / 3f; }
        if (kind == 4) e.r.color = S.EliteTint;
        if (kind == 1 && S.Swoop) e.speed = 2.2f;
        e.color = e.r.color;
        e.tint = colors[kind];
        e.baseScale = e.r.transform.localScale.x;
        e.seed = Random.Range(0f, 6f);
        enemies.Add(e);
        if (e.boss) boss = e;
    }

    Unit Nearest(Vector2 me, float range)
    {
        Unit near = null;
        foreach (var e in enemies)
        {
            if (e.airborne) continue;
            float d = Vector2.Distance(me, e.r.transform.position);
            if (d < range) { range = d; near = e; }
        }
        return near;
    }

    void Attack(float dt, Vector2 me)
    {
        axeTimer -= dt; bowTimer -= dt; zitherTimer -= dt;

        // Rìu thần: ném vào yêu gần nhất.
        var near = Nearest(me, 9);
        int axe = Lv(Skill.Axe);
        if (axeTimer <= 0 && near != null)
        {
            axeTimer = .6f * Cooldown;
            sfx.Play("throw", .25f);
            bool big = skills.Evolved(Skill.Axe);
            Vector2 aim = ((Vector2)near.r.transform.position - me).normalized;
            Fan(me, aim, 1 + (axe - 1) / 2, 16, axeSprite, new Color(.85f, .95f, 1f), big ? 1.7f : .55f + .06f * axe,
                Damage * (1.5f + .35f * axe) * (big ? 2 : 1), 13, big ? 999 : axe / 2, 900);
        }

        // Cung vàng: bắn xuyên theo hướng đang chạy.
        int bow = Lv(Skill.Bow);
        if (bow > 0 && bowTimer <= 0)
        {
            bowTimer = 1.4f * Cooldown;
            Fan(me, facing, skills.Evolved(Skill.Bow) ? 5 : 1, 12, arrowArt, new Color(1f, .85f, .2f), .8f,
                Damage * (1 + .25f * bow), 15, 1 + bow, 0);
        }

        // Đàn thần: sóng âm quanh người.
        int zither = Lv(Skill.Zither);
        if (zither > 0 && zitherTimer <= 0)
        {
            zitherTimer = 3.5f * Cooldown;
            sfx.Play("level", .2f);
            bool great = skills.Evolved(Skill.Zither);
            waveRadius = (2f + .3f * zither) * (great ? 1.8f : 1);
            waveLife = .3f;
            fx.Shockwave(me, new Color(1f, .9f, .5f), waveRadius, .35f);
            fx.Shockwave(me, new Color(1f, .6f, .3f), waveRadius * .65f, .45f);
            foreach (var e in enemies)
            {
                Vector2 away = (Vector2)e.r.transform.position - me;
                if (e.airborne || away.magnitude > waveRadius) continue;
                Hurt(e, Damage * (.6f + .25f * zither));
                if (!e.boss) e.r.transform.position += (Vector3)(away.normalized * 1.2f);
                if (great && !e.boss) e.stun = 1;
            }
        }

        waveLife -= dt;
        float t = Mathf.Clamp01(1 - waveLife / .3f);
        wave.transform.position = me;
        wave.transform.localScale = Vector3.one * (waveRadius * 2 * t);
        wave.color = new Color(1f, .9f, .5f, waveLife > 0 ? .35f * (1 - t) : 0);
    }

    void Fan(Vector2 from, Vector2 aim, int count, float step, Sprite art, Color color, float size,
             float damage, float speed, int pierce, float spin)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (i - (count - 1) / 2f) * step;
            Vector2 dir = Quaternion.Euler(0, 0, angle) * aim;
            int before = shots.Count;
            shots.Add(new Shot
            {
                r = Make("Shot", art, color, from, size, 3), dir = dir,
                damage = damage, speed = speed, pierce = pierce, radius = size * .5f, spin = spin
            });
            if (spin == 0) shots[before].r.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }
    }

    void MoveShots(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var a = shots[i];
            a.life -= dt;
            a.r.transform.position += (Vector3)(a.dir * a.speed * dt);
            a.r.transform.Rotate(0, 0, -a.spin * dt);

            foreach (var e in enemies)
            {
                if (a.pierce < 0) break;
                if (e.hp <= 0 || e.airborne || a.hit.Contains(e)) continue;
                if (Vector2.Distance(a.r.transform.position, e.r.transform.position) > e.size * .5f + a.radius) continue;
                a.hit.Add(e);
                a.pierce--;
                Hurt(e, a.damage);
                if (!e.boss) e.r.transform.position += (Vector3)(a.dir * .3f);
            }
            if (a.pierce < 0 || a.life <= 0) { Destroy(a.r.gameObject); shots.RemoveAt(i); }
        }
    }

    void SpinBamboo(float dt, Vector2 me)
    {
        int lv = Lv(Skill.Bamboo);
        if (lv == 0) return;
        bool great = skills.Evolved(Skill.Bamboo);
        int count = great ? 10 : 2 + lv / 2;
        while (bamboo.Count < count)
            bamboo.Add(Make("Bamboo", bambooArt, new Color(.5f, .9f, .35f), me, .7f, 3));

        for (int i = 0; i < bamboo.Count; i++)
        {
            float a = time * (great ? 6f : 4f) + i * Mathf.PI * 2 / bamboo.Count;
            Vector2 pos = me + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (great ? 3f : 1.9f + .1f * lv);
            bamboo[i].transform.position = pos;
            foreach (var e in enemies)
            {
                if (e.orbitTimer > 0 || e.airborne || Vector2.Distance(pos, e.r.transform.position) > e.size * .5f + .4f) continue;
                e.orbitTimer = .25f;
                Hurt(e, Damage * (1.2f + .4f * lv));
                if (!e.boss && !e.elite) e.r.transform.position += (Vector3)(((Vector2)e.r.transform.position - me).normalized * .6f);
            }
        }
    }

    void Hurt(Unit e, float amount)
    {
        e.hp -= amount;
        e.flash = .08f;
        sfx.Play("hit", .2f);
        if (popups.Count < 40)
            popups.Add(new Popup
            {
                pos = (Vector2)e.r.transform.position + Random.insideUnitCircle * .4f,
                text = Mathf.CeilToInt(amount).ToString(), big = amount >= 40
            });
        fx.Sparks(e.r.transform.position, new Color(1f, .95f, .7f), 2, 6);
    }

    // Xoá yêu đã hết máu ở một chỗ duy nhất, tránh sửa danh sách khi đang duyệt.
    void RemoveDead()
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            var e = enemies[i];
            if (e.hp > 0) continue;
            kills++;
            combo++; comboLeft = 1.5f;
            Vector2 at = e.r.transform.position;
            fx.Glow(at, new Color(e.tint.r, e.tint.g, e.tint.b, .8f), e.size * 2.2f, .2f, 5);
            fx.Shockwave(at, e.tint, e.size * (e.elite || e.boss ? 3 : 1.1f));
            if (e.boss)
                for (int n = 0; n < 12; n++) fx.Lightning(at + Random.insideUnitCircle * 4);
            shake = Mathf.Max(shake, e.elite ? .4f : .08f);
            Burst(e.r.transform.position, e.tint, e.elite ? 24 : 5);
            sfx.Play("die", .35f);
            if (e.elite) { freeze = .12f; flashScreen = .15f; }
            RollLoot(e, at);
            if (e.boss) StartBossDeath(e, at);
            else if (e.elite) chests.Add(Make("Chest", chestArt, Color.yellow, e.r.transform.position, 1.1f, 3));
            else gems.Add(Make("Gem", gemArt, new Color(.3f, 1f, .8f), e.r.transform.position, .28f, 1));
            Destroy(e.r.gameObject);
            enemies.RemoveAt(i);
        }
    }

    void MoveEnemies(float dt, Vector2 me)
    {
        hurtTimer -= dt;
        // Dùng chỉ số thay vì foreach: an toàn nếu danh sách thay đổi trong vòng lặp.
        for (int n = 0; n < enemies.Count; n++)
        {
            var e = enemies[n];
            Vector2 pos = e.r.transform.position;
            e.flash -= dt; e.stun -= dt; e.orbitTimer -= dt;

            float speed = e.speed;
            Color color = e.color;
            if (e.boss) { if (e.stun <= 0) BossThink(e, me, dt); if (!e.airborne) e.r.transform.position = KeepInside(e.r.transform.position, e.size * .4f); }
            else if (e.stun <= 0)
            {
                // Diều hâu: bay lượn chậm rồi bất ngờ bổ nhào thật nhanh.
                if (S.Swoop && e.kind == 1)
                {
                    e.swoop -= dt;
                    if (e.swoop < -.35f) e.swoop = Random.Range(1.6f, 2.6f);
                    if (e.swoop < 0)
                    {
                        speed *= 3.5f;
                        fx.Emit(e.r.sprite, pos, new Color(1f, .8f, .5f, .3f), .15f,
                                (Vector2)e.r.transform.localScale, (Vector2)e.r.transform.localScale, Vector2.zero, 0, 1);
                    }
                }
                e.r.transform.position = KeepInside(SlideTiles(pos, PushOut(Vector2.MoveTowards(pos, me, speed * dt), e.size * .4f), e.size * .3f), e.size * .4f);
            }
            if (e.airborne) continue; // boss đang bay: tự lo hình dạng, không va chạm
            if (!(e.boss && bossState == BossState.Windup))
                e.r.color = e.flash > 0 ? new Color(1f, .4f, .4f, .8f) : color;
            // Nhún nhảy và quay mặt về phía người chơi.
            float bounce = Mathf.Sin(time * 10 + e.seed) * .08f;
            e.r.transform.localScale = new Vector3(e.baseScale * (1 - bounce), e.baseScale * (1 + bounce), 1);
            e.r.flipX = me.x < pos.x;

            if (hurtTimer <= 0 && Vector2.Distance(pos, me) < e.size * .5f + .35f)
            {
                if (dashLeft > 0) continue; // đang lướt thì bất tử
                hp -= e.power * (1 - .08f * Lv(Skill.Armor));
                hurtTimer = .5f;
                sfx.Play("hurt");
                Haptic(25);
                shake = .25f;
                redFlash = .3f;
                if (hp <= 0) { OnHeroDown(); if (over) break; }
            }
        }
    }

    void CollectGems(float dt, Vector2 me)
    {
        for (int i = gems.Count - 1; i >= 0; i--)
        {
            var g = gems[i];
            float d = Vector2.Distance(g.transform.position, me);
            if (d < MagnetRange) g.transform.position = Vector2.MoveTowards(g.transform.position, me, 12 * dt);
            if (d > .5f) continue;
            Destroy(g.gameObject);
            gems.RemoveAt(i);
            xp++;
            sfx.Play("gem", .25f);
        }
        if (xp >= need && !over) LevelUp();
    }

    void LevelUp()
    {
        xp -= need; level++; need += 4;
        choices = skills.Offer(random);
        if (choices.Count == 0) hp = MaxHp;
        choiceTime = Time.unscaledTime;
        Vector2 me = hero.transform.position;
        fx.Shockwave(me, new Color(.4f, 1f, .85f), 4, .5f);
        fx.Emit(fx.Soft, me + Vector2.up * 2, new Color(1f, .95f, .6f, .8f), .6f, new Vector2(1.6f, 6), new Vector2(.2f, 8));
        sfx.Play("level");
    }

    void Banner(string text) { banner = text; bannerLeft = 2.5f; }

    void Dash()
    {
        if (Paused || dashReady > 0) return;
        dashReady = 4; dashLeft = .18f;
        sfx.Play("dash");
        Burst(hero.transform.position, new Color(1f, .9f, .6f), 10);
    }

    // Tuyệt chiêu: sét trời giáng xuống mọi yêu quanh mình.
    void Ultimate()
    {
        if (Paused || ultReady > 0) return;
        ultReady = 30;
        ultCut = UltCutTime; // chiếu chân dung Thạch Sanh trước, sấm giáng sau
        sfx.Play("dash", .9f);
    }

    // Sét được xếp lịch: đánh lan từ gần ra xa thay vì cùng lúc, kèm quay chậm cho dễ thấy.
    class Strike { public float delay; public Unit target; }
    readonly List<Strike> strikes = new List<Strike>();
    float slowMo;

    void ThunderStrike()
    {
        thunders++;
        Haptic(40);
        shake = .8f; flashScreen = .5f; freeze = .1f; zoom = 1f;
        slowMo = .9f;
        Time.timeScale = .4f;
        sfx.Play("thunder", 1f);
        Vector2 me = hero.transform.position;

        // Ba tia sét lớn ngay quanh Thạch Sanh.
        for (int i = 0; i < 3; i++) fx.Lightning(me + Random.insideUnitCircle * 2.5f, .7f, 1.8f);
        fx.Shockwave(me, Color.white, 11, .8f);
        fx.Shockwave(me, new Color(.5f, .8f, 1f), 7, 1f);

        var targets = enemies.FindAll(e => !e.airborne && Vector2.Distance(me, e.r.transform.position) <= 11);
        targets.Sort((a, b) => Vector2.Distance(me, a.r.transform.position).CompareTo(Vector2.Distance(me, b.r.transform.position)));
        for (int i = 0; i < targets.Count; i++)
            strikes.Add(new Strike { target = targets[i], delay = .08f + Mathf.Min(i, 40) * .015f });
    }

    void UpdateStrikes(float dt)
    {
        // Quay chậm tính theo thời gian thật, rồi trả tốc độ về bình thường.
        if (slowMo > 0)
        {
            slowMo -= Time.unscaledDeltaTime;
            if (slowMo <= 0) Time.timeScale = 1;
        }
        for (int i = strikes.Count - 1; i >= 0; i--)
        {
            var s = strikes[i];
            s.delay -= dt;
            if (s.delay > 0) continue;
            strikes.RemoveAt(i);
            if (s.target.hp <= 0 || !enemies.Contains(s.target)) continue;
            Vector2 at = s.target.r.transform.position;
            Hurt(s.target, Damage * 12);
            s.target.stun = 1.2f;
            fx.Lightning(at, .45f, s.target.boss || s.target.elite ? 1.6f : 1.1f);
            if (i % 4 == 0) sfx.Play("hit", .5f);
        }
    }

    void CollectChests(Vector2 me)
    {
        for (int i = chests.Count - 1; i >= 0; i--)
        {
            if (Vector2.Distance(chests[i].transform.position, me) > 1f) continue;
            Destroy(chests[i].gameObject);
            chests.RemoveAt(i);
            Burst(me, Color.yellow, 30);
            flashScreen = .2f;
            zoom = .8f;
            fx.Shockwave(me, Color.yellow, 6, .6f);
            sfx.Play("level", .8f);
            shake = .4f;
            if (skills.TryEvolve(out Skill evolved))
            {
                Banner("TIẾN HOÁ! " + skills.EvolveText(evolved));
                if (evolved == Skill.Bamboo) { foreach (var b in bamboo) Destroy(b.gameObject); bamboo.Clear(); }
            }
            else
            {
                hp = MaxHp;
                xp += need;
                Banner("Rương báu: hồi máu và lên cấp!");
            }
        }
    }

    void Choose(Skill k)
    {
        skills.Pick(k);
        if (k == Skill.Vigor) hp += 20;
        // Vòng tre đổi số lượng thì tạo lại.
        if (k == Skill.Bamboo) { foreach (var b in bamboo) Destroy(b.gameObject); bamboo.Clear(); }
        choices.Clear();
    }
}
