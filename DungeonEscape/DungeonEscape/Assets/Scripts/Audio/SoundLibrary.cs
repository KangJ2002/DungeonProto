using System.Collections.Generic;
using UnityEngine;

// 소리 목록 데이터 파일: 이름표(SoundId)마다 소리 파일 여러 개 + 크기 + 높낮이 흔들림
// 여러 개면 재생할 때마다 무작위로 골라서 같은 소리가 반복되는 느낌을 줄임
[CreateAssetMenu(menuName = "Dungeon/Sound Library", fileName = "SoundLibrary")]
public class SoundLibrary : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public SoundId id;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.3f)] public float pitchJitter = 0.06f;   // 재생할 때마다 높낮이를 이만큼 무작위로
        public bool is3D = true;                              // true = 나는 곳에서 들림 (멀면 작게)
        public float maxDistance = 30f;                       // 3D 소리가 들리는 최대 거리
    }

    public List<Entry> entries = new List<Entry>();

    [Header("배경음악")]
    public AudioClip dungeonMusic;
    public AudioClip bossMusic;
    [Range(0f, 1f)] public float musicVolume = 0.5f;

    Dictionary<SoundId, Entry> table;

    public Entry Get(SoundId id)
    {
        if (table == null)
        {
            table = new Dictionary<SoundId, Entry>();
            foreach (Entry e in entries) table[e.id] = e;
        }
        return table.TryGetValue(id, out Entry found) ? found : null;
    }

    public AudioClip GetMusic(MusicId id)
    {
        if (id == MusicId.Dungeon) return dungeonMusic;
        if (id == MusicId.Boss) return bossMusic;
        return null;
    }

    void OnValidate() { table = null; }   // 인스펙터에서 바꾸면 다시 만들기
}
