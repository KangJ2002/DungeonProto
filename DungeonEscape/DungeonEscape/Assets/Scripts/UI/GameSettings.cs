using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 설정 값 (마우스 감도, 화면 밝기, 효과음·음악 크기, 난이도)
// - 바꾸면 바로 적용되고 PlayerPrefs에 자동 저장 → 게임을 껐다 켜도 유지
// - static: 씬을 다시 불러와도(방 처음부터) 값이 그대로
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
    const string KeyHard = "settings.difficulty";

    // 어려움일 때 체력 배율 (몬스터가 주는 피해는 그대로)
    public const float HardEnemyHealth = 1.3f;   // 해골들 (도깨비불은 제외)
    public const float HardBossHealth = 1.5f;    // 보스

    // 난이도: false = 보통(기본), true = 어려움
    public static bool Hard { get; private set; }
    public static float EnemyHealthMult => Hard ? HardEnemyHealth : 1f;
    public static float BossHealthMult => Hard ? HardBossHealth : 1f;
    public static event System.Action DifficultyChanged;   // 바뀌면 지금 있는 몬스터·보스 체력도 같은 비율로 맞춤

    // 마우스 감도 배율 (PlayerLook이 CameraData의 감도에 곱함)
    public static float Sensitivity { get; private set; } = DefaultSensitivity;
    // 화면 밝기 (Global Volume의 Color Adjustments → Post Exposure에 더함)
    public static float Brightness { get; private set; } = DefaultBrightness;
    // 효과음·음악 크기 (AudioManager가 곱함)
    public static float SfxVolume { get; private set; } = DefaultVolume;
    public static float MusicVolume { get; private set; } = DefaultVolume;

    static ColorAdjustments colorAdjust;   // 지금 씬의 밝기 조절 칸
    static float baseExposure;             // 씬에 원래 정해 둔 노출 (여기에 설정 값을 더함)

    // 저장된 값 불러오기 (게임 시작할 때·씬을 불러올 때 PauseMenu가 부름)
    public static void Load()
    {
        Sensitivity = PlayerPrefs.GetFloat(KeySensitivity, DefaultSensitivity);
        Brightness = PlayerPrefs.GetFloat(KeyBrightness, DefaultBrightness);
        SfxVolume = PlayerPrefs.GetFloat(KeySfx, DefaultVolume);
        MusicVolume = PlayerPrefs.GetFloat(KeyMusic, DefaultVolume);
        Hard = PlayerPrefs.GetInt(KeyHard, 0) == 1;
        FindVolume();
        ApplyBrightness();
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
    public static void SetHard(bool hard)
    {
        if (Hard == hard) return;
        Hard = hard;
        PlayerPrefs.SetInt(KeyHard, hard ? 1 : 0);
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
