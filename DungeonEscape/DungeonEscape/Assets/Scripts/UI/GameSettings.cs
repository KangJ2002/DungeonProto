using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 설정 값 (마우스 감도, 화면 밝기, 효과음·음악 크기)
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
