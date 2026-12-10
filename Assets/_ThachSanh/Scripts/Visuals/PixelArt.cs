using UnityEngine;

// Hình pixel tự vẽ: mỗi ký tự là một điểm ảnh, viền tối được thêm tự động.
public static class PixelArt
{
    public static Sprite Hero => Build(
        ".....kkkk.....",
        "....kkkkkk....",
        "....rrrrrrr...",
        "....sssssk.rr.",
        "....sesses....",
        ".....ssss.....",
        "...ssssssss...",
        "..ss.sssss.ss.",
        "..ss.sssss.ss.",
        ".....yyyyy....",
        ".....bbbbb....",
        ".....bbbbb....",
        ".....ss.ss....",
        "....kk...kk...");

    public static Sprite Imp => Build(
        "..w........w..",
        "..ww......ww..",
        "...rrrrrrrr...",
        "..rrrrrrrrrr..",
        "..rryrrrryrr..",
        "..rrrrrrrrrr..",
        "..rrwkwkwkrr..",
        "...rrrrrrrr...",
        ".rr.rrrrrr.rr.",
        "....bbbbbb....",
        "....rr..rr....",
        "...rr....rr...");

    public static Sprite Bat => Build(
        "p............p",
        "pp...p..p...pp",
        "ppp..pppp..ppp",
        "pppppypypppppp",
        "ppppppppppppp.",
        "p.pp.pwwp.pp.p",
        "......pp......");

    public static Sprite Golem => Build(
        "....ggggg.....",
        "...gGggggg....",
        "...gyggygg....",
        ".gg.ggggg.gg..",
        "gGggggGggggGg.",
        "ggg.ggggg.ggg.",
        "gg..gGggg..gg.",
        "....gg.gg.....",
        "...ggg.ggg....");

    public static Sprite Elite => Build(
        "..w........w..",
        "..ww......ww..",
        "...oooooooo...",
        "..oooooooooo..",
        "..ooeooooeoo..",
        "..oooooooooo..",
        "..oowwwwwwoo..",
        "...oooooooo...",
        "oo.yyyyyyyy.oo",
        "oooooooooooooo",
        "....bbbbbb....",
        "...ooo..ooo...");

    // Chằn Tinh: mãng xà xanh có mào đỏ.
    public static Sprite Boss => Build(
        "......r.r.r.......",
        ".....rrrrrrr......",
        "....GGGGGGGGG.....",
        "...GGyeGGGyeGG....",
        "...GGGGGGGGGGG....",
        "...GwrrrrrrrwG....",
        "....GwGrrGwGG.....",
        ".....GGrGGG.......",
        "......GyyGG.......",
        ".......GyyGG......",
        "...GGGGGyyyGG.....",
        "..GGyyyyyyyyGG....",
        ".GGyyGGGGGGyyGG...",
        ".GGGGG....GGGGGGG.",
        "..GGGGGGGGGGG...GG");

    public static Sprite Axe => Build(
        "..www...",
        ".wwwwb..",
        "wwwwbww.",
        "wwwb.ww.",
        ".wb.....",
        ".b......",
        "b.......");

    public static Sprite Arrow => Build(
        "........y..",
        "yy......yy.",
        ".bbbbbbbyyy",
        "yy......yy.",
        "........y..");

    public static Sprite Bamboo => Build(
        "..GG",
        ".llG",
        ".GG.",
        "llG.",
        "GG..",
        "lG..",
        "GG..");

    public static Sprite Gem => Build(
        "..c..",
        ".cwc.",
        "cwccc",
        ".ccc.",
        "..c..");

    public static Sprite Chest => Build(
        ".bbbbbbbbbb.",
        "byyyyyyyyyyb",
        "bbbbbyybbbbb",
        "yyyyywwyyyyy",
        "bbbbbyybbbbb",
        "bbbbbbbbbbbb",
        "byyyyyyyyyyb");

    // Biểu tượng nút Lướt: mũi tên kèm vệt gió.
    public static Sprite DashIcon => Build(
        "......ww....",
        ".......ww...",
        "cccc....ww..",
        "........www.",
        "cccccc..wwww",
        "........www.",
        "cccc....ww..",
        ".......ww...",
        "......ww....");

    // Biểu tượng nút Sấm: tia sét.
    public static Sprite ThunderIcon => Build(
        "....uuuu.",
        "...uwwu..",
        "...uwu...",
        "..uwwu...",
        "..uwwuuu.",
        ".uwwwwwu.",
        ".uuuwwu..",
        "...uwu...",
        "..uwu....",
        "..uu.....",
        ".uu......",
        ".u.......");

    // Màn 2: quạ tím, diều hâu, Đại Bàng Tinh và lông vũ.
    public static Sprite Crow => Build(
        "p...........p",
        "pp...ppp...pp",
        "ppp.ppppp.ppp",
        "ppppprprppppp",
        ".pppppyypppp.",
        "..ppppppppp..",
        "....pp.pp....");

    public static Sprite Hawk => Build(
        "bb.........bb",
        "bbb...o...bbb",
        "bbbbboyobbbbb",
        ".bbbbwowbbbb.",
        "..bbbbybbbb..",
        "....bbbbb....",
        ".....y.y.....");

    public static Sprite Eagle => Build(
        "bb..............bb",
        "bbb....wwww....bbb",
        "bbbb..wwwwww..bbbb",
        "bbbbb.wewwew.bbbbb",
        "bbbbbbwwyywwbbbbbb",
        ".bbbbbbwyywbbbbbb.",
        "..bbbbbbyybbbbbb..",
        "...bbbbbbbbbbbb...",
        "....bbbbbbbbbb....",
        ".....bbobbobb.....",
        "......bbbbbb......",
        ".....yy....yy.....",
        ".....y......y.....");

    public static Sprite Feather => Build(
        "..w..",
        ".www.",
        ".wbw.",
        "wwbww",
        ".wbw.",
        ".wbw.",
        "..b..",
        "..b..");

    public static Sprite Coin => Build(
        ".yyyy.",
        "yywwyy",
        "yywyyy",
        "yyyyby",
        "yybbby",
        ".yyyy.");

    // Bánh chưng: lá xanh, lạt buộc chữ thập.
    public static Sprite Cake => Build(
        "GGGGlGGGGG",
        "GllGlGllGG",
        "GGGGlGGGGG",
        "llllllllll",
        "GGGGlGGGGG",
        "GllGlGllGG",
        "GGGGlGGGGG");

    public static Sprite Firecracker => Build(
        "....y...",
        "...b....",
        "..rrrr..",
        "..ryyr..",
        "..rrrr..",
        "..ryyr..",
        "..rrrr..",
        "..rrrr..");

    public static Sprite Icon(Skill skill)
    {
        switch (skill)
        {
            case Skill.Axe: return Axe;
            case Skill.Bow: return Arrow;
            case Skill.Bamboo: return Bamboo;
            case Skill.Zither: return Build( // đàn
                "....yy....", ".....b....", ".....b....", "...bbbbb..", "..bbwbbbb.",
                "..bbwbbbb.", "...bwbbb..", "..bbwbbbb.", ".bbbwbbbbb", "..bbbbbbb.");
            case Skill.Power: return Build( // nắm đấm
                "..ss.ss...", ".sssssss..", ".sssssssss", ".sssssssss", ".ssssssss.",
                "..sssssss.", "...rrrrr..", "...rrrrr..");
            case Skill.Haste: return Build( // tia chớp
                ".....yyy.", "....yyy..", "...yyy...", "..yyyyyy.", ".....yy..", "....yy...", "...yy....", "...y.....");
            case Skill.Boots: return Build( // giày
                "..bbbb....", "..byyb....", "..bbbb....", "..bbbb....", "..bbbbbbb.", "..bbbbbbbb", "..kkkkkkkk");
            case Skill.Vigor: return Build( // trái tim
                ".rr...rr.", "rwrr.rrrr", "rrrrrrrrr", "rrrrrrrrr", ".rrrrrrr.", "..rrrrr..", "...rrr...", "....r....");
            case Skill.Magnet: return Build( // nam châm
                "rr.....rr", "ww.....ww", "rr.....rr", "rr.....rr", "rrr...rrr", ".rrrrrrr.", "..rrrrr..");
            case Skill.RicePot: return Build( // niêu cơm
                "....bb....", "..wwwwww..", ".wwwwwwww.", "bbbbbbbbbb", "boooooooob", "boooooooob",
                ".boooooob.", "..bbbbbb..");
            default: return Build( // giáp
                "gg.gggg.gg", "gggg..gggg", "gggggggggg", ".gGGggGGg.", ".gggggggg.", ".gGGggGGg.", "..gggggg..");
        }
    }

    static Color32 Palette(char c)
    {
        switch (c)
        {
            case 'k': return new Color32(40, 28, 36, 255);
            case 's': return new Color32(232, 170, 118, 255);
            case 'e': return new Color32(60, 20, 20, 255);
            case 'r': return new Color32(214, 62, 62, 255);
            case 'y': return new Color32(255, 208, 72, 255);
            case 'b': return new Color32(128, 78, 46, 255);
            case 'w': return new Color32(245, 245, 235, 255);
            case 'p': return new Color32(190, 100, 200, 255);
            case 'g': return new Color32(130, 134, 150, 255);
            case 'G': return new Color32(56, 140, 84, 255);
            case 'l': return new Color32(150, 214, 90, 255);
            case 'o': return new Color32(240, 130, 44, 255);
            case 'c': return new Color32(70, 230, 200, 255);
            case 'u': return new Color32(110, 190, 255, 255);
            default: return new Color32(0, 0, 0, 0);
        }
    }

    static Sprite Build(params string[] rows)
    {
        int w = rows[0].Length + 2, h = rows.Length + 2;
        var t = new Texture2D(w, h) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        System.Func<int, int, bool> solid = (x, y) =>
            y >= 0 && y < rows.Length && x >= 0 && x < rows[y].Length && rows[y][x] != '.';
        for (int py = 0; py < h; py++)
            for (int px = 0; px < w; px++)
            {
                int x = px - 1, y = rows.Length - py; // hàng đầu tiên nằm trên cùng
                Color32 c = new Color32(0, 0, 0, 0);
                if (solid(x, y)) c = Palette(rows[y][x]);
                else if (solid(x - 1, y) || solid(x + 1, y) || solid(x, y - 1) || solid(x, y + 1))
                    c = new Color32(20, 14, 24, 255);
                t.SetPixel(px, py, c);
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 16);
    }
}