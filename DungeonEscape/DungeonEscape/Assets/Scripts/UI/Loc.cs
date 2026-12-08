using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum Language { Korean, English }

// 언어 (한국어 / 영어)
// - 한국어 문장을 "열쇠"로 써서 영어 문장을 찾는다:  Loc.T("시작") → 영어일 때 "Start", 한국어일 때 "시작"
// - 표에 없는 문장은 한국어 그대로 나온다 (빠뜨려도 오류 없음)
// - 여러 줄 글은 통째로 없으면 줄마다 따로 찾는다
// - 고른 언어는 PlayerPrefs에 저장 (기본은 한국어)
// - LocalizeScene(): 씬 안의 모든 글자(Text)를 찾아, 표에 있는 것에 LocalizedText를 붙이고 지금 언어로 다시 씀
//   씬을 불러올 때, 시작 화면·일시정지 메뉴가 켜질 때, 언어를 바꿀 때마다 부른다
//   → 메뉴·시작 화면을 다시 만들지 않아도 번역됨. 알림 하나가 빠지거나 오류가 나도 다른 글자는 그대로 바뀜
public static class Loc
{
    const string Key = "settings.language";

    public static Language Current { get; private set; } = Language.Korean;
    public static event System.Action Changed;      // 언어가 바뀌면 알림 (글자들이 다시 씀)

    public static void Set(Language lang)
    {
        if (Current == lang) return;
        Current = lang;
        PlayerPrefs.SetInt(Key, (int)lang);
        PlayerPrefs.Save();

        LocalizeScene();                               // 씬의 모든 글자를 직접 다시 씀

        // 그 밖에 언어를 기다리는 곳 (로고 그림 등). 하나가 오류가 나도 나머지는 계속
        if (Changed == null) return;
        foreach (System.Action a in Changed.GetInvocationList())
        {
            try { a(); }
            catch (System.Exception e) { Debug.LogException(e); }
        }
    }

    // 영어 문장 (표에 없으면 한국어 그대로) — 지금 언어와 상관없이
    public static string ToEnglish(string korean)
    {
        Language keep = Current;
        Current = Language.English;
        string en = T(korean);
        Current = keep;
        return en;
    }

    // 번역: 한국어 문장 → 지금 언어의 문장
    public static string T(string korean)
    {
        if (Current == Language.Korean || string.IsNullOrEmpty(korean)) return korean;
        if (English.TryGetValue(korean, out string en)) return en;

        if (korean.Contains("\n"))                     // 여러 줄: 줄마다 번역
        {
            string[] lines = korean.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (English.TryGetValue(lines[i], out string line)) lines[i] = line;
                else ReportMissing(lines[i]);
            }
            return string.Join("\n", lines);
        }
        ReportMissing(korean);
        return korean;
    }

    // 표에 없는 한국어가 영어 화면에 나오면 로그에 한 번 남김 (에디터에서만) → 나중에 표에 추가
    static readonly HashSet<string> reported = new HashSet<string>();
    static void ReportMissing(string text)
    {
#if UNITY_EDITOR
        if (!HasKorean(text) || !reported.Add(text)) return;
        Debug.LogWarning("[번역 없음] " + text);
#endif
    }

    static bool HasKorean(string s)
    {
        foreach (char c in s)
            if (c >= '\uAC00' && c <= '\uD7A3') return true;
        return false;
    }

    // 번역 + 빈칸 채우기:  Loc.F("죽은 횟수  {0}번", 3) → "Deaths  3"
    public static string F(string korean, params object[] args) => string.Format(T(korean), args);

    // 표에 있는 문장인지 (여러 줄이면 한 줄이라도 있으면)
    public static bool Has(string korean)
    {
        if (string.IsNullOrEmpty(korean)) return false;
        if (English.ContainsKey(korean)) return true;
        foreach (string line in korean.Split('\n'))
            if (English.ContainsKey(line)) return true;
        return false;
    }

    // 게임이 켜질 때 한 번: 저장된 언어 불러오기 + "씬을 불러올 때마다 글자 찾기" 등록
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Current = (Language)PlayerPrefs.GetInt(Key, (int)Language.Korean);
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => LocalizeScene();

    // 씬의 모든 글자(꺼진 것 포함): 번역이 붙어 있으면 다시 쓰고, 표에 있는 한국어면 번역을 붙임
    public static void LocalizeScene()
    {
        int count = 0;
        foreach (Text t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            try
            {
                LocalizedText lt = t.GetComponent<LocalizedText>();
                if (lt != null) { lt.Refresh(); count++; }
                else if (Has(t.text)) { LocalizedText.Attach(t, t.text); count++; }
                else if (HasKorean(t.text)) ReportMissingInScene(t);
            }
            catch (System.Exception e) { Debug.LogException(e); }
        }
#if UNITY_EDITOR
        Debug.Log($"[언어] {Current}: 글자 {count}개 번역 연결");
#endif
    }

    // 씬에 있는데 표에 없는 한국어 글자 → 로그에 (에디터에서만)
    static void ReportMissingInScene(Text t)
    {
#if UNITY_EDITOR
        if (t.text == "한국어" || t.name == "Value") return;   // 언어 이름·코드가 바꾸는 숫자 칸은 일부러 그대로
        if (reported.Add(t.text)) Debug.LogWarning($"[번역 없음] 씬 글자 '{t.name}': {t.text}");
#endif
    }

    // ───── 번역 표 (한국어 → 영어) ─────
    static readonly Dictionary<string, string> English = new Dictionary<string, string>
    {
        // 이름
        { "3D 던전 탈출!", "3D Dungeon Escape!" },
        { "감옥의 파수꾼", "Prison Guardian" },
        { "— 감옥을 지키는 해골 전사 —", "— The skeleton warrior who guards the prison —" },
        { "동굴 입구의 서재", "The Cave Library" },
        { "버려진 창고", "The Abandoned Storeroom" },
        { "해골들의 무기고", "The Skeleton Armory" },

        // 시작 화면
        { "감옥의 파수꾼을 쓰러뜨리고 빠져나가라", "Defeat the Prison Guardian and escape" },
        { "시작", "Start" },
        { "게임 방법", "How to Play" },
        { "종료", "Quit" },
        { "조작", "Controls" },
        { "규칙", "Rules" },
        { "WASD  이동", "WASD  Move" },
        { "Space  점프", "Space  Jump" },
        { "마우스  둘러보기 · 조준", "Mouse  Look · Aim" },
        { "왼쪽 클릭  파이어볼", "Left click  Fireball" },
        { "오른쪽 클릭  누르고 조준 → 떼면 범위 폭발", "Right click  Hold to aim → release to blast" },
        { "    (누른 채 왼쪽 클릭 = 취소)", "    (Left click while holding = cancel)" },
        { "왼쪽 Shift  순간이동", "Left Shift  Teleport" },
        { "ESC  일시정지 · 설정", "ESC  Pause · Settings" },
        { "• 동굴 깊은 곳으로 나아가 감옥의 파수꾼을 쓰러뜨려라", "• Go deep into the cave and defeat the Prison Guardian" },
        { "• 금색 화살표가 갈 길을 알려 준다", "• The gold arrow shows the way" },
        { "• 구역에 들어가면 체크포인트. 죽으면 그 구역 처음부터", "• Entering an area saves a checkpoint. If you die, you restart that area" },
        { "• 빨간 바닥은 곧 터지거나 가시가 솟는다 — 피하라", "• Red floors are about to explode or grow spikes — move away" },
        { "• 방패병은 정면 공격을 막는다 — 옆·뒤를 노려라", "• Shield skeletons block attacks from the front — hit their side or back" },
        { "• 보스가 노랗게 빛나면 눈·가슴을 맞혀라 (2배)", "• When the boss glows yellow, hit its eyes or chest (x2 damage)" },
        { "• 구역의 몬스터를 다 잡으면 빨간 물약 (체력 +40)", "• Clear an area to get a red potion (+40 HP)" },

        // 일시정지·설정
        { "일시정지", "PAUSED" },
        { "계속하기", "Resume" },
        { "설정", "Settings" },
        { "게임 종료", "Quit Game" },
        { "마우스 감도", "Sensitivity" },
        { "화면 밝기", "Brightness" },
        { "효과음", "Sound FX" },
        { "음악", "Music" },
        { "언어", "Language" },
        { "난이도", "Difficulty" },
        { "쉬움", "Easy" },
        { "매우 어려움", "Very Hard" },
        { "보통", "Normal" },
        { "어려움", "Hard" },
        { "기본값으로", "Defaults" },
        { "뒤로", "Back" },
        { "정말 종료할까요?", "Quit the game?" },
        { "예", "Yes" },
        { "아니오", "No" },
        { "{0:0.0}배", "x{0:0.0}" },

        // HUD
        { "체력", "HP" },
        { "좌클릭", "L-Click" },
        { "우클릭", "R-Click" },
        { "파이어볼", "Fireball" },
        { "범위 공격", "Area Blast" },
        { "순간이동", "Teleport" },
        { "막힘", "Blocked" },

        // 길 안내
        { "동굴 깊은 곳으로 나아가라", "Go deeper into the cave" },
        { "동굴 깊은 곳으로 나아가라  (이 구역 몬스터 {0})", "Go deeper into the cave  (monsters here: {0})" },
        { "보스 동굴로 들어가라", "Enter the boss cave" },
        { "감옥의 파수꾼을 쓰러뜨려라", "Defeat the Prison Guardian" },
        { "출구로 탈출하라", "Escape through the exit" },
        { "구역 {0} — {1}", "Area {0} — {1}" },
        { "체크포인트 저장", "Checkpoint saved" },

        // 게임 오버·탈출
        { "게임 오버", "GAME OVER" },
        { "클릭: 이 구역 처음부터", "Click: restart this area" },
        { "화면을 클릭하면 계속", "Click the screen to continue" },
        { "탈출 성공!  등급 {0}", "ESCAPED!  Rank {0}" },
        { "걸린 시간  {0}분 {1:00}초", "Time  {0}m {1:00}s" },
        { "죽은 횟수  {0}번", "Deaths  {0}" },
        { "클릭: 시작 화면으로", "Click: back to the title screen" },
        { "R: (테스트) 이 방 처음부터", "R: (test) restart this room" },
        { "1 또는 클릭: 처음부터", "1 or click: start over" },

        // 강화 (마법서)
        { "마법서 — 강화 하나를 고르세요", "Spellbook — choose one upgrade" },
        { "클릭해서 고르기", "Click to choose" },
        { "강화", "Upgrades" },
        { "{0}연발 파이어볼", "{0}-Shot Fireball" },
        { "{0}갈래 파이어볼", "{0}-Way Fireball" },
        { "관통 파이어볼", "Piercing Fireball" },
        { "화상", "Burn" },
        { "터지는 파이어볼", "Exploding Fireball" },
        { "불바다", "Sea of Fire" },
        { "연쇄 번개", "Chain Lightning" },
        { "유도 파이어볼", "Homing Fireball" },
        { "마력 강화", "Power Up" },
        { "빠른 손", "Quick Hands" },
        { "{0} {1}단계", "{0} Lv.{1}" },
        { "한 번에 파이어볼 {0}발이 연달아 나간다 (두 번째부터 피해 {1}%)", "Fires {0} fireballs in a row ({1}% damage after the first)" },
        { "파이어볼이 {0}갈래로 나간다 (옆 파이어볼 피해 {1}%)", "Fireballs split into {0} ways (side fireballs deal {1}%)" },
        { "몬스터를 뚫고 뒤의 몬스터를 {0}마리까지 더 맞힌다", "Passes through monsters and hits up to {0} more behind" },
        { "파이어볼에 맞은 몬스터가 3초 동안 불에 탄다 (0.5초마다 {0})", "Monsters hit by a fireball burn for 3 seconds ({0} every 0.5s)" },
        { "파이어볼이 맞은 곳이 터져 반지름 {0}m 안의 몬스터도 맞힌다 (피해 {1}%)", "Fireballs explode on impact, hitting monsters within {0}m ({1}% damage)" },
        { "범위 폭발 자리에 {0}초 동안 불이 남는다 (0.5초마다 {1})", "Area Blast leaves fire for {0} seconds ({1} every 0.5s)" },
        { "파이어볼이 맞으면 근처 몬스터 {0}마리에게 번개가 튄다 (피해 {1}%)", "Fireball hits arc lightning to {0} nearby monsters ({1}% damage)" },
        { "파이어볼이 조준선 근처 몬스터 쪽으로 살짝 휘어 날아간다 (1초에 {0}° 꺾임)", "Fireballs curve slightly toward monsters near your aim (turns {0}° per second)" },
        { "파이어볼·범위 폭발 피해 +{0}%", "Fireball and Area Blast damage +{0}%" },
        { "파이어볼 쿨타임 -{0}%", "Fireball cooldown -{0}%" },

        // 오른쪽 위 방 정보 (지금은 꺼 둠)
        { "방 4 — 보스", "Room 4 — Boss" },
        { "방 {0}\n남은 몬스터: {1}\n열쇠: {2}", "Room {0}\nMonsters left: {1}\nKey: {2}" },
        { "보유!", "Got it!" },
        { "문 앞에 나타남", "At the door" },
        { "없음", "None" },

        // 옛 게임 방법 (동굴 던전 만들기 전 씬에 남아 있는 줄)
        { "• 방의 몬스터를 모두 쓰러뜨리면 열쇠가 나타난다", "• Defeat every monster in a room to make the key appear" },
        { "• 열쇠를 들고 문으로 가면 다음 방으로", "• Take the key to the door to reach the next room" },
        { "• 방에 들어가면 체크포인트. 죽으면 그 방 처음부터", "• Entering a room saves a checkpoint. If you die, you restart that room" },
        { "• 빨간 물약: 체력 +40", "• Red potion: +40 HP" },
    };
}
