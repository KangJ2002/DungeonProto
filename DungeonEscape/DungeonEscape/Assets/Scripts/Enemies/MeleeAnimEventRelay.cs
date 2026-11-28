using UnityEngine;

// 근접 해골용 애니메이션 이벤트 중계 (Animator가 있는 모델에 붙임)
// 공격 클립(Melee_1H_Attack_Chop)의 MeleeHit 이벤트 → MeleeEnemy.OnStrikeEvent
public class MeleeAnimEventRelay : MonoBehaviour
{
    public MeleeEnemy enemy;

    public void MeleeHit()
    {
        enemy.OnStrikeEvent();
    }
}
