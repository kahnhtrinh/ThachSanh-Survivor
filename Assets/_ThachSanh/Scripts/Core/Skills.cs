using System;
using System.Collections.Generic;

// Dữ liệu và luật nâng cấp, thuần C# nên kiểm tra được mà không cần Unity.
public enum Skill { Axe, Bow, Zither, Bamboo, Power, Haste, Boots, Vigor, Magnet, RicePot, Armor }

public class Skills
{
    public const int MaxLevel = 5;
    public const int PassiveSlots = 4;
    readonly int[] levels = new int[11];
    readonly bool[] evolved = new bool[4];

    public Skills() { levels[(int)Skill.Axe] = 1; }

    public int Level(Skill s) => levels[(int)s];
    public bool IsWeapon(Skill s) => (int)s < 4;
    public bool Evolved(Skill s) => IsWeapon(s) && evolved[(int)s];

    // Kỹ năng phụ cần có để tiến hoá từng vũ khí.
    public static Skill Partner(Skill weapon) =>
        new[] { Skill.Power, Skill.Haste, Skill.Vigor, Skill.Boots }[(int)weapon];

    public bool CanEvolve(Skill s) =>
        IsWeapon(s) && !Evolved(s) && Level(s) == MaxLevel && Level(Partner(s)) > 0;

    public void Pick(Skill s)
    {
        if (Level(s) < MaxLevel) levels[(int)s]++;
    }

    // Gọi khi nhặt rương của yêu tướng: tiến hoá một vũ khí đủ điều kiện.
    public bool TryEvolve(out Skill result)
    {
        for (int i = 0; i < 4; i++)
            if (CanEvolve((Skill)i)) { evolved[i] = true; result = (Skill)i; return true; }
        result = Skill.Axe;
        return false;
    }

    int PassiveCount()
    {
        int n = 0;
        for (int i = 4; i < levels.Length; i++) if (levels[i] > 0) n++;
        return n;
    }

    // 3 lựa chọn ngẫu nhiên. Chỉ được mang tối đa 4 kỹ năng phụ.
    public List<Skill> Offer(Random random)
    {
        var result = new List<Skill>();
        var pool = new List<Skill>();
        foreach (Skill s in Enum.GetValues(typeof(Skill)))
            if (Level(s) < MaxLevel && (IsWeapon(s) || Level(s) > 0 || PassiveCount() < PassiveSlots))
                pool.Add(s);
        // Kỹ năng đang có dễ xuất hiện hơn (gấp 3) để người chơi xây được lối đánh.
        while (result.Count < 3 && pool.Count > 0)
        {
            int total = 0;
            foreach (var k in pool) total += Weight(k);
            int roll = random.Next(total), i = 0;
            while (roll >= Weight(pool[i])) roll -= Weight(pool[i++]);
            result.Add(pool[i]);
            pool.RemoveAt(i);
        }
        return result;
    }

    int Weight(Skill s) => Level(s) > 0 ? 3 : 1;

    static readonly string[] Names = { "Rìu thần", "Cung vàng", "Đàn thần", "Vòng tre", "Sức mạnh",
        "Nhanh tay", "Chân nhanh", "Sức bền", "Hút ngọc", "Niêu cơm thần", "Giáp mây" };
    static readonly string[] EvolvedNames = { "Búa khai sơn", "Thần tiễn", "Tiếng đàn lui giặc", "Luỹ tre làng" };
    static readonly string[] Descriptions = {
        "Ném rìu vào yêu gần nhất. Cấp 3, 5: thêm rìu", "Tên xuyên qua nhiều yêu", "Sóng âm đẩy lùi xung quanh", "Gậy tre xoay hộ thân",
        "Sát thương +15%", "Hồi chiêu nhanh +8%", "Chạy nhanh +0.4", "Máu tối đa +20", "Tầm hút ngọc +1",
        "Hồi 1 máu mỗi giây", "Giảm 8% sát thương nhận" };
    static readonly string[] EvolvedDescriptions = {
        "Rìu khổng lồ xuyên mọi thứ", "Bắn chùm 5 mũi tên", "Sóng cực lớn, làm choáng", "Nhiều gậy, xoay rộng và nhanh" };

    public string Describe(Skill s) => Evolved(s) ? EvolvedDescriptions[(int)s] : Descriptions[(int)s];

    public string EvolveText(Skill s) => $"{EvolvedNames[(int)s]}: {EvolvedDescriptions[(int)s]}";

    public string Name(Skill s) => Evolved(s) ? EvolvedNames[(int)s] : Names[(int)s];

    public string Card(Skill s)
    {
        string tag = Level(s) == 0 ? "MỚI" : $"Cấp {Level(s)} → {Level(s) + 1}";
        string hint = IsWeapon(s) ? $" (+ {Names[(int)Partner(s)]} + rương = tiến hoá)" : "";
        return $"{Names[(int)s]} - {tag}\n{Descriptions[(int)s]}{hint}";
    }
}