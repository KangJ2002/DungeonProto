using UnityEngine;

// 해골 몬스터용 애니메이션 이벤트 중계 (Animator가 있는 모델에 붙임)
// 공격 클립(Ranged_Magic_Shoot)에 이미 넣어 둔 FireStaff 이벤트를 받아 GroundEnemy에 넘김
public class EnemyAnimEventRelay : MonoBehaviour
{
    public GroundEnemy enemy;

    public void FireStaff()
    {
        enemy.OnFireEvent();
    }
}