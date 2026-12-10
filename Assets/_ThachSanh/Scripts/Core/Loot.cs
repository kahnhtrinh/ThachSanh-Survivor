using System.Collections.Generic;
using UnityEngine;

// Vàng và vật phẩm rơi trong trận, hồi sinh, cộng vàng khi kết thúc.
public partial class SanChanGame
{
    enum LootKind { Coin, Cake, Magnet, Firecracker }

    class Loot { public SpriteRenderer r; public LootKind kind; public int value; public bool pulled; }

    readonly List<Loot> loot = new List<Loot>();
    Sprite[] lootArt;
    int runGold, earned;
    bool revived, banked;

    void SetupLoot() =>
        lootArt = new[] { PixelArt.Coin, PixelArt.Cake, PixelArt.Icon(Skill.Magnet), PixelArt.Firecracker };

    void ResetLoot()
    {
        loot.Clear();
        runGold = earned = 0;
        revived = banked = false;
    }

    void Drop(LootKind kind, Vector2 at, int value = 1)
    {
        float[] sizes = { .45f, .7f, .7f, .7f };
        loot.Add(new Loot
        {
            r = Make(kind.ToString(), lootArt[(int)kind], Color.white, at + Random.insideUnitCircle * .4f, sizes[(int)kind], 2),
            kind = kind, value = value
        });
    }

    // Gọi khi một con yêu chết: thỉnh thoảng rơi vàng hoặc vật phẩm.
    void RollLoot(Unit e, Vector2 at)
    {
        if (e.boss) { for (int i = 0; i < 12; i++) Drop(LootKind.Coin, at + Random.insideUnitCircle * 2, 10); return; }
        if (e.elite) { for (int i = 0; i < 6; i++) Drop(LootKind.Coin, at + Random.insideUnitCircle * 1.5f, 5); return; }
        float roll = Random.Range(0f, 1f);
        if (roll < .006f) Drop(LootKind.Cake, at);
        else if (roll < .010f) Drop(LootKind.Magnet, at);
        else if (roll < .014f) Drop(LootKind.Firecracker, at);
        else if (roll < .14f) Drop(LootKind.Coin, at);
    }

    void CollectLoot(float dt, Vector2 me)
    {
        for (int i = loot.Count - 1; i >= 0; i--)
        {
            var l = loot[i];
            Vector2 at = l.r.transform.position;
            float d = Vector2.Distance(at, me);
            if (l.kind != LootKind.Coin) fx.Glow(at, new Color(1f, .9f, .5f, .25f), 1.4f, .05f);
            if (l.pulled || d < MagnetRange) l.r.transform.position = Vector2.MoveTowards(at, me, 14 * dt);
            if (d > .55f) continue;

            switch (l.kind)
            {
                case LootKind.Coin:
                    runGold += l.value;
                    sfx.Play("gem", .2f);
                    break;
                case LootKind.Cake:
                    hp = Mathf.Min(MaxHp, hp + MaxHp * .3f);
                    fx.Shockwave(me, new Color(.4f, 1f, .4f), 2.5f);
                    Banner("Bánh chưng: hồi 30% máu");
                    sfx.Play("level", .5f);
                    break;
                case LootKind.Magnet:
                    foreach (var g in gems) pulledGems.Add(g);
                    foreach (var c in loot) if (c.kind == LootKind.Coin) c.pulled = true;
                    fx.Shockwave(me, new Color(.4f, .8f, 1f), 12, .5f);
                    Banner("Túi càn khôn: hút sạch ngọc!");
                    sfx.Play("dash", .6f);
                    break;
                case LootKind.Firecracker:
                    Firecracker(me);
                    break;
            }
            Destroy(l.r.gameObject);
            loot.RemoveAt(i);
        }

        // Ngọc bị nam châm hút bay thẳng về người chơi.
        for (int i = pulledGems.Count - 1; i >= 0; i--)
        {
            var g = pulledGems[i];
            if (g == null || !gems.Contains(g)) { pulledGems.RemoveAt(i); continue; }
            g.transform.position = Vector2.MoveTowards(g.transform.position, me, 16 * dt);
        }
    }

    readonly List<SpriteRenderer> pulledGems = new List<SpriteRenderer>();

    // Pháo Tết: nổ dây chuyền quanh màn hình, xoá sạch yêu thường.
    void Firecracker(Vector2 me)
    {
        shake = .6f; flashScreen = .25f; freeze = .08f;
        sfx.Play("thunder", .8f);
        for (int i = 0; i < 16; i++)
        {
            Vector2 at = me + Random.insideUnitCircle * 8;
            fx.Sparks(at, i % 2 == 0 ? new Color(1f, .3f, .2f) : new Color(1f, .85f, .3f), 8, 12);
            fx.Shockwave(at, new Color(1f, .6f, .2f), 1.6f, .35f);
        }
        foreach (var e in enemies)
            if (!e.airborne && Vector2.Distance(me, e.r.transform.position) < 12) Hurt(e, e.boss || e.elite ? Damage * 15 : 9999);
        Banner("PHÁO TẾT!");
    }

    // Gọi khi máu về 0: dùng hồi sinh nếu có, không thì thua.
    void OnHeroDown()
    {
        if (Meta.HasRevive && !revived)
        {
            revived = true;
            hp = MaxHp * .5f;
            Firecracker(hero.transform.position);
            Banner("HỒI SINH!");
            return;
        }
        EndRun(false);
    }

    void EndRun(bool victory)
    {
        if (banked) return;
        over = true; won = victory;
        banked = true;
        if (victory) { runGold += 200; MarkCleared(); }
        earned = Mathf.RoundToInt(runGold * Meta.GoldBonus * S.GoldScale);
        Meta.Gold += earned;
        endTime = Time.unscaledTime;
        RecordRun(victory, earned);
    }
}
