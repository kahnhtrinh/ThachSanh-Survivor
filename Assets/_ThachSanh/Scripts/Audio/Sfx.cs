using System.Collections.Generic;
using UnityEngine;

// Âm thanh và nhạc nền tạo bằng code, không cần file.
public class Sfx : MonoBehaviour
{
    const int Rate = 22050;
    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, float> last = new Dictionary<string, float>();
    AudioSource effects, music;

    // Cài đặt người chơi, lưu lại giữa các lần mở game.
    public static bool SoundOn { get => PlayerPrefs.GetInt("set_sound", 1) == 1; set => PlayerPrefs.SetInt("set_sound", value ? 1 : 0); }
    public static bool MusicOn { get => PlayerPrefs.GetInt("set_music", 1) == 1; set => PlayerPrefs.SetInt("set_music", value ? 1 : 0); }
    public void ApplySettings() { if (music != null) music.mute = !MusicOn; }

    void Awake()
    {
        effects = gameObject.AddComponent<AudioSource>();
        clips["throw"] = Tone("throw", .09f, 500, 250, .15f);
        clips["hit"] = Tone("hit", .06f, 180, 90, .7f);
        clips["die"] = Tone("die", .12f, 320, 60, .5f);
        clips["gem"] = Tone("gem", .08f, 900, 1500, 0);
        clips["level"] = Tone("level", .45f, 400, 1200, 0);
        clips["dash"] = Tone("dash", .15f, 200, 700, .6f);
        clips["thunder"] = Tone("thunder", .9f, 120, 40, .9f);
        clips["hurt"] = Tone("hurt", .2f, 220, 110, .2f);
        clips["tap"] = Tone("tap", .05f, 1100, 700, .05f);
        clips["coin"] = Tone("coin", .25f, 1300, 2000, 0);

        music = gameObject.AddComponent<AudioSource>();
        music.clip = Music();
        music.loop = true;
        music.volume = .25f;
        music.Play();
        ApplySettings();
    }

    public void Play(string name, float volume = .5f)
    {
        // Không phát cùng một tiếng quá dày, tránh chói tai.
        if (!SoundOn) return;
        if (last.TryGetValue(name, out float t) && Time.unscaledTime - t < .06f) return;
        last[name] = Time.unscaledTime;
        effects.PlayOneShot(clips[name], volume);
    }

    static AudioClip Make(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Một tiếng trượt cao độ từ 'from' tới 'to', trộn thêm nhiễu.
    static AudioClip Tone(string name, float seconds, float from, float to, float noise)
    {
        var data = new float[(int)(Rate * seconds)];
        var random = new System.Random(name.Length);
        float phase = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float k = (float)i / data.Length;
            phase += Mathf.Lerp(from, to, k) / Rate;
            float wave = Mathf.Sin(phase * Mathf.PI * 2);
            float hiss = (float)random.NextDouble() * 2 - 1;
            data[i] = Mathf.Lerp(wave, hiss, noise) * (1 - k) * .6f;
        }
        return Make(name, data);
    }

    // Giai điệu ngũ cung lặp lại, tiếng gảy dây, kèm nhịp trống.
    static AudioClip Music()
    {
        float[] scale = { 293.7f, 329.6f, 392f, 440f, 523.3f, 587.3f };
        int[] notes = { 0, 2, 3, 2, 4, 3, 2, 1, 0, 2, 3, 5, 4, 3, 2, 0 };
        int step = Rate / 4;
        var data = new float[step * notes.Length];
        for (int i = 0; i < data.Length; i++)
        {
            int n = i / step;
            float t = (float)(i % step) / Rate;
            float f = scale[notes[n]];
            float pluck = (Mathf.Sin(2 * Mathf.PI * f * t) + .4f * Mathf.Sin(4 * Mathf.PI * f * t)) * Mathf.Exp(-9 * t);
            float drum = n % 4 == 0 ? Mathf.Sin(2 * Mathf.PI * 70 * t) * Mathf.Exp(-18 * t) : 0;
            data[i] = (pluck * .4f + drum * .6f) * Mathf.Min(1, t * 200);
        }
        return Make("music", data);
    }
}
