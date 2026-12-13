using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 설정 값 (마우스 감도, 화면 밝기, 효과음·음악 크기, 난이도)
// - 바꾸면 바로 적용되고 PlayerPrefs에 자동 저장 → 게임을 껐다 켜도 유지
// - static: 씬을 다시 불러와도(방 처음부터) 값이 그대로

public enum Difficulty { Easy, Normal, Hard, VeryHard }

public static class GameSettings
{
    // 기본값과 범위
    public const float DefaultSensitivity = 1f, MinSensitivity = 0.3f, MaxSensitivity = 3f;   // 배율
    public const float DefaultBrightness = 0f, MinBrightness = -1f, MaxBrightness = 1.5f;      // 노출 (밝기 단계)
    public const float DefaultVolume = 0.8f;                                                   // 효과음·음악 (0 ~ 1)

    const string KeySensitivity = "settings.sensitivity";
    const string KeyBrightness = "settings.brightness";
    const string KeySfx = "settings.sfx";
    const string KeyMusic = "settings.music";
    const string KeyDifficulty = "settings.difficulty4";

    // ── 난이도 표 (데이터에 적힌 수치에 곱함) ──    쉬움   보통   어려움  매우 어려움
    static readonly float[] EnemyHealthTable = { 0.7f, 1.2f, 1.6f, 2.2f };   // 몬스터 체력 (도깨비불 포함)
    static readonly float[] EnemyDamageTable = { 0.6f, 1.0f, 1.3f, 1.7f };   // 플레이어가 받는 피해 (몬스터·보스·가시)
    static readonly float[] BossHealthTable  = { 0.7f, 1.3f, 1.8f, 2.5f };   // 보스 체력

    public static Difficulty CurrentDifficulty { get; private set; } = Difficulty.Normal;
    public static float EnemyHealthMult => EnemyHealthTable[(int)CurrentDifficulty];
    public static float EnemyDamageMult => EnemyDamageTable[(int)CurrentDifficulty];
    public static float BossHealthMult => BossHealthTable[(int)CurrentDifficulty];
    public static event System.Action DifficultyChanged;   // 바뀌면 지금 있는 몬스터·보스 체력도 같은 비율로 맞춤

    public static string DifficultyName(Difficulty d)
    {
        switch (d)
        {
            case Difficulty.Easy:   return Loc.T("쉬움");
            case Difficulty.Normal: return Loc.T("보통");
            case Difficulty.Hard:   return Loc.T("어려움");
            default:                return Loc.T("매우 어려움");
        }
    }

    // 마우스 감도 배율 (PlayerLook이 CameraData의 감도에 곱함)
    public static float Sensitivity { get; private set; } = DefaultSensitivity;
    // 화면 밝기 (Global Volume의 Color Adjustments → Post Exposure에 더함)
    public static float Brightness { get; private set; } = DefaultBrightness;
    // 효과음·음악 크기 (AudioManager가 곱함)
    public static float SfxVolume { get; private set; } = DefaultVolume;
    public static float MusicVolume { get; private set; } = DefaultVolume;

    static ColorAdjustments colorAdjust;   // 지금 씬의 밝기 조절 칸
    static float baseExposure;             // 씬에 원래 정해 둔 노출 (여기에 설정 값을 더함)

    // 씬의 어떤 오브젝트보다도 먼저 저장된 값을 불러옴
    // (전에는 PauseMenu.Awake에서만 불러와서, 보스·몬스터가 먼저 체력을 정하면 난이도가 "보통"으로 들어갔음)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LoadEarly() { LoadValues(); }

    // 저장된 값 불러오기 (게임 시작할 때·씬을 불러올 때 PauseMenu가 부름) + 밝기 적용
    public static void Load()
    {
        LoadValues();
        FindVolume();
        ApplyBrightness();
    }

    static void LoadValues()
    {
        Sensitivity = PlayerPrefs.GetFloat(KeySensitivity, DefaultSensitivity);
        Brightness = PlayerPrefs.GetFloat(KeyBrightness, DefaultBrightness);
        SfxVolume = PlayerPrefs.GetFloat(KeySfx, DefaultVolume);
        MusicVolume = PlayerPrefs.GetFloat(KeyMusic, DefaultVolume);
        CurrentDifficulty = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(KeyDifficulty, (int)Difficulty.Normal), 0, 3);
    }

    public static void SetSensitivity(float v)
    {
        Sensitivity = Mathf.Clamp(v, MinSensitivity, MaxSensitivity);
        PlayerPrefs.SetFloat(KeySensitivity, Sensitivity);
        PlayerPrefs.Save();
    }

    public static void SetBrightness(float v)
    {
        Brightness = Mathf.Clamp(v, MinBrightness, MaxBrightness);
        PlayerPrefs.SetFloat(KeyBrightness, Brightness);
        PlayerPrefs.Save();
        ApplyBrightness();
    }

    public static void SetSfxVolume(float v)
    {
        SfxVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(KeySfx, SfxVolume);
        PlayerPrefs.Save();
    }

    public static void SetMusicVolume(float v)
    {
        MusicVolume = Mathf.Clamp01(v);
        PlayerPrefs.SetFloat(KeyMusic, MusicVolume);
        PlayerPrefs.Save();
    }

    // 난이도 바꾸기 ("기본값으로"는 난이도를 건드리지 않음, 언어처럼)
    public static void SetDifficulty(Difficulty d)
    {
        if (CurrentDifficulty == d) return;
        CurrentDifficulty = d;
        PlayerPrefs.SetInt(KeyDifficulty, (int)d);
        PlayerPrefs.Save();
        DifficultyChanged?.Invoke();
    }

    public static void ResetToDefault()
    {
        SetSensitivity(DefaultSensitivity);
        SetBrightness(DefaultBrightness);
        SetSfxVolume(DefaultVolume);
        SetMusicVolume(DefaultVolume);
    }

    // 씬의 Global Volume에서 Color Adjustments를 찾고, 없으면 새로 붙임
    static void FindVolume()
    {
        colorAdjust = null;
        Volume volume = Object.FindFirstObjectByType<Volume>();
        if (volume == null) return;

        VolumeProfile profile = volume.profile;   // .profile = 이 씬에서만 쓰는 복사본 (원본 파일은 안 바뀜)
        if (!profile.TryGet(out colorAdjust))
            colorAdjust = profile.Add<ColorAdjustments>(false);
        baseExposure = colorAdjust.postExposure.overrideState ? colorAdjust.postExposure.value : 0f;
    }

    static void ApplyBrightness()
    {
        if (colorAdjust == null) return;
        colorAdjust.active = true;
        colorAdjust.postExposure.overrideState = true;
        colorAdjust.postExposure.value = baseExposure + Brightness;
    }
}
