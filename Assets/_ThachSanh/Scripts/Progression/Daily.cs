using UnityEngine;

// Hệ thống quay lại mỗi ngày (học từ Survivor.io, Archero):
//  - Quà đăng nhập 7 ngày: mỗi ngày mở game nhận 1 phần, lỡ ngày không mất chuỗi (kiểu cộng dồn, không phạt).
//  - Nhiệm vụ ngày: 3 nhiệm vụ chọn ngẫu nhiên theo ngày, làm được trong 1–2 trận, xong cả 3 có thêm thưởng.
// Toàn bộ lưu bằng PlayerPrefs, không cần mạng.
public static class Daily
{
    // ----- Quà đăng nhập -----
    public static readonly int[] LoginGold = { 60, 90, 120, 160, 200, 260, 500 };
    public static int LoginStep => PlayerPrefs.GetInt("lg_step", 0) % LoginGold.Length; // ngày kế tiếp sẽ nhận (0..6)
    public static bool LoginReady => PlayerPrefs.GetString("lg_last", "") != Today;

    public static int ClaimLogin()
    {
        if (!LoginReady) return 0;
        int gold = LoginGold[LoginStep];
        Meta.Gold += gold;
        PlayerPrefs.SetInt("lg_step", PlayerPrefs.GetInt("lg_step", 0) + 1);
        PlayerPrefs.SetString("lg_last", Today);
        PlayerPrefs.Save();
        return gold;
    }

    // ----- Nhiệm vụ ngày -----
    public enum Goal { Kills, Survive, Gold, Boss, Runs, Thunder, Evolve, Level }

    // Nội dung, mục tiêu, có cộng dồn qua nhiều trận không, thưởng.
    struct Def { public Goal goal; public string text; public int need; public bool total; public int reward; }
    static readonly Def[] Pool =
    {
        new Def { goal = Goal.Kills,   text = "Hạ {0} yêu quái",            need = 400, total = true,  reward = 100 },
        new Def { goal = Goal.Survive, text = "Sống sót {0} giây trong 1 trận", need = 120, total = false, reward = 100 },
        new Def { goal = Goal.Gold,    text = "Mang về {0} vàng",           need = 300, total = true,  reward = 80 },
        new Def { goal = Goal.Boss,    text = "Hạ boss {0} lần",            need = 1,   total = true,  reward = 150 },
        new Def { goal = Goal.Runs,    text = "Chơi {0} trận",              need = 3,   total = true,  reward = 80 },
        new Def { goal = Goal.Thunder, text = "Gọi Sấm {0} lần",            need = 6,   total = true,  reward = 90 },
        new Def { goal = Goal.Evolve,  text = "Tiến hoá {0} vũ khí trong 1 trận", need = 1, total = false, reward = 150 },
        new Def { goal = Goal.Level,   text = "Đạt cấp {0} trong 1 trận",  need = 15,  total = false, reward = 100 },
    };
    public const int BonusGold = 250;
    public const int Count = 3;

    static string Today => System.DateTime.Now.ToString("yyyyMMdd");

    // Sang ngày mới thì bốc 3 nhiệm vụ khác nhau. Dùng ngày làm hạt giống nên trong ngày luôn ra cùng một bộ.
    public static void EnsureToday()
    {
        if (PlayerPrefs.GetString("dm_day", "") == Today) return;
        var rng = new System.Random(int.Parse(Today));
        var ids = new System.Collections.Generic.List<int>();
        while (ids.Count < Count)
        {
            int id = rng.Next(Pool.Length);
            if (!ids.Contains(id)) ids.Add(id);
        }
        PlayerPrefs.SetString("dm_day", Today);
        for (int i = 0; i < Count; i++)
        {
            PlayerPrefs.SetInt("dm_id" + i, ids[i]);
            PlayerPrefs.SetInt("dm_p" + i, 0);
            PlayerPrefs.SetInt("dm_c" + i, 0);
        }
        PlayerPrefs.SetInt("dm_bonus", 0);
        PlayerPrefs.Save();
    }

    static Def At(int i) => Pool[PlayerPrefs.GetInt("dm_id" + i, 0) % Pool.Length];
    public static string Text(int i) => string.Format(At(i).text, At(i).need);
    public static int Need(int i) => At(i).need;
    public static int Reward(int i) => At(i).reward;
    public static int Progress(int i) => Mathf.Min(PlayerPrefs.GetInt("dm_p" + i, 0), Need(i));
    public static bool Done(int i) => Progress(i) >= Need(i);
    public static bool Claimed(int i) => PlayerPrefs.GetInt("dm_c" + i, 0) == 1;
    public static bool AllClaimed { get { for (int i = 0; i < Count; i++) if (!Claimed(i)) return false; return true; } }
    public static bool BonusClaimed => PlayerPrefs.GetInt("dm_bonus", 0) == 1;

    // Có gì đang chờ nhận không (để hiện chấm đỏ).
    public static bool AnyReady
    {
        get
        {
            EnsureToday();
            for (int i = 0; i < Count; i++) if (Done(i) && !Claimed(i)) return true;
            return AllClaimed && !BonusClaimed;
        }
    }

    public static int Claim(int i)
    {
        if (!Done(i) || Claimed(i)) return 0;
        PlayerPrefs.SetInt("dm_c" + i, 1);
        Meta.Gold += Reward(i);
        PlayerPrefs.Save();
        return Reward(i);
    }

    public static int ClaimBonus()
    {
        if (!AllClaimed || BonusClaimed) return 0;
        PlayerPrefs.SetInt("dm_bonus", 1);
        Meta.Gold += BonusGold;
        PlayerPrefs.Save();
        return BonusGold;
    }

    // Gọi khi kết thúc một trận (thắng, thua hoặc bỏ về sảnh) với số liệu của trận đó.
    public static void RecordRun(int kills, float seconds, int gold, bool bossKilled, int thunders, int evolved, int level)
    {
        EnsureToday();
        for (int i = 0; i < Count; i++)
        {
            var d = At(i);
            int value;
            switch (d.goal)
            {
                case Goal.Kills: value = kills; break;
                case Goal.Survive: value = (int)seconds; break;
                case Goal.Gold: value = gold; break;
                case Goal.Boss: value = bossKilled ? 1 : 0; break;
                case Goal.Runs: value = 1; break;
                case Goal.Thunder: value = thunders; break;
                case Goal.Evolve: value = evolved; break;
                default: value = level; break;
            }
            int old = PlayerPrefs.GetInt("dm_p" + i, 0);
            PlayerPrefs.SetInt("dm_p" + i, d.total ? old + value : Mathf.Max(old, value));
        }
        PlayerPrefs.Save();
    }
}
