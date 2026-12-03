using UnityEngine;

// 계속 반복되는 3D 소리 (횃불 타닥거림 등). 오브젝트에 붙이면 시작할 때 소리 목록에서 찾아 재생
// 설정창의 효과음 크기를 계속 따라감
[RequireComponent(typeof(AudioSource))]
public class LoopSound : MonoBehaviour
{
    public SoundId sound = SoundId.TorchLoop;
    [Range(0f, 1f)] public float volume = 0.35f;
    public float maxDistance = 8f;

    AudioSource source;

    void Start()
    {
        source = GetComponent<AudioSource>();
        if (AudioManager.Instance == null || AudioManager.Instance.library == null) return;
        SoundLibrary.Entry e = AudioManager.Instance.library.Get(sound);
        if (e == null || e.clips == null || e.clips.Length == 0) return;

        source.clip = e.clips[Random.Range(0, e.clips.Length)];
        source.loop = true;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1f;
        source.maxDistance = maxDistance;
        source.time = Random.Range(0f, source.clip.length);   // 횃불마다 다른 곳부터 (똑같이 들리지 않게)
        source.Play();
    }

    void Update()
    {
        if (source != null) source.volume = volume * GameSettings.SfxVolume;
    }
}
