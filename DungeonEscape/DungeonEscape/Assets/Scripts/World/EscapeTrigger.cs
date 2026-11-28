using UnityEngine;

// 출구 복도에 둔 Trigger 상자. 플레이어가 들어오면 탈출 성공!
public class EscapeTrigger : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        GameManager.Instance.Escape();
    }
}