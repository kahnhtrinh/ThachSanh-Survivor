using UnityEngine;

// Nâng cấp vĩnh viễn mua bằng vàng, lưu giữa các lần chơi (PlayerPrefs).
public enum Perk { Might, Health, Swift, Reach, Fortune, Revive }

public static class Meta
{
    public static readonly string[] Names = { "Rèn rìu", "Thân đồng", "Gió lốc", "Túi càn khôn", "Lộc trời", "Hồi sinh" };
    public static readonly string[] Descriptions =
    {
        "+8% sát thương mỗi cấp", "+15 máu tối đa mỗi cấp", "+4% tốc chạy mỗi cấp",
        "+0.3 tầm hút ngọc mỗi cấp", "+15% vàng nhặt được mỗi cấp", "Sống lại 1 lần mỗi trận"
    };
    public static readonly int[] MaxLevels = { 10, 10, 5, 5, 5, 1 };
    static readonly int[] BaseCost = { 60, 50, 80, 40, 100, 600 };

    public static int Gold
    {
        get => PlayerPrefs.GetInt("gold", 0);
        set { PlayerPrefs.SetInt("gold", value); PlayerPrefs.Save(); }
    }

    public static int Level(Perk p) => PlayerPrefs.GetInt("perk" + (int)p, 0);
    public static bool Maxed(Perk p) => Level(p) >= MaxLevels[(int)p];

    // Giá tăng dần theo cấp: gốc × (cấp + 1)^1.4.
    public static int Cost(Perk p) => Mathf.RoundToInt(BaseCost[(int)p] * Mathf.Pow(Level(p) + 1, 1.4f) / 10) * 10;

    public static bool Buy(Perk p)
    {
        if (Maxed(p) || Gold < Cost(p)) return false;
        Gold -= Cost(p);
        PlayerPrefs.SetInt("perk" + (int)p, Level(p) + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static float DamageBonus => 1 + .08f * Level(Perk.Might);
    public static float HealthBonus => 15 * Level(Perk.Health);
    public static float SpeedBonus => 1 + .04f * Level(Perk.Swift);
    public static float ReachBonus => .3f * Level(Perk.Reach);
    public static float GoldBonus => 1 + .15f * Level(Perk.Fortune);
    public static bool HasRevive => Level(Perk.Revive) > 0;

    // Có món nâng cấp nào đủ vàng mua không (để hiện chấm đỏ ở nút Lò Rèn).
    public static bool AnyAffordable
    {
        get
        {
            for (int i = 0; i < Names.Length; i++)
                if (!Maxed((Perk)i) && Cost((Perk)i) <= Gold) return true;
            return false;
        }
    }
}
