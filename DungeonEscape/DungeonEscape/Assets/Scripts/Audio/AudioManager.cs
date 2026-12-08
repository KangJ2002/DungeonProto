using System.Collections.Generic;
using UnityEngine;

// 소리 관리자 (씬에 하나)
// - AudioManager.Play(SoundId.FireballHit, 위치) : 그 자리에서 나는 효과음 (멀면 작게)
// - AudioManager.Play2D(SoundId.UIClick)         : 어디서나 같은 크기 (UI, 내 피격 등)
// - AudioManager.PlayMusic(MusicId.Boss)         : 배경음악을 1.5초 동안 부드럽게 바꿈
// - 효과음은 "소리 내는 자식 오브젝트"를 미리 여러 개 만들어 돌려 씀 (오브젝트 풀과 같은 생각)
// - 방을 다시 시작해도(씬 다시 불러오기) 음악이 끊기지 않게, 씬이 바뀌어도 살아남음
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public SoundLibrary library;
    public int voices = 24;                 // 동시에 낼 수 있는 효과음 수
    public float musicFadeTime = 1.5f;

    readonly List<AudioSource> voicePool = new List<AudioSource>();
    int next;                               // 다음에 쓸 소리 오브젝트 번호 (가장 오래된 것부터 돌아가며)

    AudioSource musicA, musicB;             // 음악 두 개를 겹쳐서 부드럽게 바꿈
    AudioSource musicNow, musicOld;
    MusicId currentMusic = MusicId.None;
    float fadeTimer = -1f;
    float oldStartVolume;                   // 바꾸기 시작할 때 이전 음악의 크기

    void Awake()
    {
        // 씬을 다시 불러오면 새 AudioManager가 또 생김 → 먼저 있던 것을 남기고 새 것은 지움
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < voices; i++)
        {
            var go = new GameObject("Voice_" + i);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.rolloffMode = AudioRolloffMode.Linear;   // 거리에 따라 똑바로 작아짐 (멀리서 확 사라지지 않게)
            s.minDistance = 2f;
            voicePool.Add(s);
        }
        musicA = MakeMusicSource();
        musicB = MakeMusicSource();
        musicNow = musicA;
    }

    AudioSource MakeMusicSource()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;                // 음악은 2D
        s.volume = 0f;
        return s;
    }

    // ── 효과음 ──
    public static void Play(SoundId id, Vector3 position, float volumeScale = 1f)
    {
        if (Instance != null) Instance.PlayVoice(id, position, false, volumeScale);
    }

    public static void Play2D(SoundId id)
    {
        if (Instance != null) Instance.PlayVoice(id, Vector3.zero, true);
    }

    void PlayVoice(SoundId id, Vector3 position, bool force2D, float volumeScale = 1f)
    {
        if (id == SoundId.None || library == null) return;
        SoundLibrary.Entry e = library.Get(id);
        if (e == null || e.clips == null || e.clips.Length == 0) return;

        AudioSource s = voicePool[next];
        next = (next + 1) % voicePool.Count;

        bool is3D = e.is3D && !force2D;
        s.transform.position = position;                         // 소리 나는 곳으로 옮김
        s.spatialBlend = is3D ? 1f : 0f;                         // 1 = 3D (위치·거리), 0 = 2D
        s.maxDistance = e.maxDistance;
        s.clip = e.clips[Random.Range(0, e.clips.Length)];       // 여러 개 중 무작위
        s.volume = e.volume * volumeScale * GameSettings.SfxVolume;   // 설정창 효과음 크기 (× 이번만 배율)
        s.pitch = 1f + Random.Range(-e.pitchJitter, e.pitchJitter);
        s.Play();
    }

    // ── 배경음악 ──
    public static void PlayMusic(MusicId id)
    {
        if (Instance != null) Instance.ChangeMusic(id);
    }

    void ChangeMusic(MusicId id)
    {
        if (id == currentMusic || library == null) return;
        currentMusic = id;

        // 새 음악은 다른 쪽 AudioSource에서 0부터 키우고, 지금 음악은 줄여서 끔
        musicOld = musicNow;
        oldStartVolume = musicOld.volume;
        musicNow = musicNow == musicA ? musicB : musicA;
        musicNow.clip = library.GetMusic(id);
        musicNow.volume = 0f;
        if (musicNow.clip != null) musicNow.Play();
        fadeTimer = 0f;
    }

    void Update()
    {
        float target = currentMusic == MusicId.None ? 0f : library.musicVolume * GameSettings.MusicVolume;

        if (fadeTimer >= 0f)
        {
            // 일시정지(timeScale 0) 중에도 바뀌도록 unscaledDeltaTime
            fadeTimer += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(fadeTimer / musicFadeTime);
            musicNow.volume = target * k;
            musicOld.volume = oldStartVolume * (1f - k);
            if (k >= 1f)
            {
                musicOld.Stop();
                fadeTimer = -1f;
            }
        }
        else
        {
            musicNow.volume = target;        // 설정창 음악 크기를 바로 반영
        }
    }
}
