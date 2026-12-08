using UnityEngine;
using UnityEngine.UI;

// 글자 하나(Text)를 지금 언어로 보여 준다. 언어가 바뀌면 Loc.LocalizeScene이 Refresh()로 다시 씀.
// - korean: 원래 한국어 문장 (번역 표의 열쇠)
// - 다른 코드가 글자를 바꿔 놓았으면 건드리지 않는다 (내가 쓴 글자 그대로일 때만 바꿈)
// - 영어가 더 길어도 칸 안에 들어가게 Best Fit(자동 글자 크기 줄이기)을 켠다
[RequireComponent(typeof(Text))]
public class LocalizedText : MonoBehaviour
{
    [TextArea] public string korean;

    Text text;
    string lastWritten;     // 내가 마지막으로 쓴 글자

    // 코드에서 붙이기 (이미 붙어 있으면 그것을 씀)
    public static LocalizedText Attach(Text t, string korean)
    {
        LocalizedText lt = t.GetComponent<LocalizedText>();
        if (lt == null) lt = t.gameObject.AddComponent<LocalizedText>();
        lt.korean = korean;
        lt.Refresh();
        return lt;
    }

    // 켜질 때도 한 번 (꺼져 있는 동안 언어가 바뀌었을 수 있음)
    void OnEnable() { Refresh(); }

    public void Refresh()
    {
        if (string.IsNullOrEmpty(korean)) return;   // 아직 문장을 받기 전 (AddComponent 직후)
        if (text == null)
        {
            text = GetComponent<Text>();
            lastWritten = text.text;
            // 원래 크기를 최대로, 넘치면 작게
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = Mathf.Min(text.fontSize, 12);
            text.resizeTextForBestFit = true;
        }
        // 다른 코드가 바꾼 글자는 건드리지 않음 (한국어 원문·영어 번역·내가 쓴 글자일 때만 바꿈)
        string now = text.text;
        if (now != korean && now != lastWritten && now != Loc.ToEnglish(korean)) return;

        text.text = Loc.T(korean);
        lastWritten = text.text;
    }
}
