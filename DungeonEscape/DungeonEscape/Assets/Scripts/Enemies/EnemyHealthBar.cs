using UnityEngine;

// 몬스터 머리 위 체력바
// - 항상 카메라를 향해 돌아서 정면으로 보이게 한다 (빌보드)
// - 채움 막대의 가로 크기 = 남은 체력 비율 (HUD 체력바와 같은 방식)
// - 죽으면 숨긴다
public class EnemyHealthBar : MonoBehaviour
{
    public EnemyBase enemy;       // 누구의 체력인지
    public Transform fill;        // 채움 막대 (Pivot X = 0 이라 왼쪽 기준으로 줄어듦)

    Transform cam;

    void Start()
    {
        cam = Camera.main.transform;
    }

    // 카메라가 움직인 뒤에 돌려야 떨리지 않아서 LateUpdate
    void LateUpdate()
    {
        if (!enemy.IsAlive)
        {
            gameObject.SetActive(false);   // 죽으면 숨김
            return;
        }

        // 카메라와 같은 방향을 보게 → 화면에 항상 똑바로 보임
        transform.rotation = cam.rotation;

        float ratio = (float)enemy.Health / enemy.MaxHealth;
        fill.localScale = new Vector3(ratio, 1f, 1f);
    }
}