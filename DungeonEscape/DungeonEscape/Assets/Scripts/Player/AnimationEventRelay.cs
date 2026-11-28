using UnityEngine;

// 애니메이션 이벤트 중계 (Animator가 있는 자식 모델 Mage에 붙임)
// 애니메이션 이벤트는 "Animator가 붙은 오브젝트"의 스크립트로만 전달된다.
// PlayerAttack은 루트에 있으므로, 여기서 받아서 넘겨 준다.
public class AnimationEventRelay : MonoBehaviour
{
    public PlayerAttack attack;

    // Ranged_Magic_Shoot 클립의 이벤트 이름과 똑같아야 함
    public void FireStaff()
    {
        attack.OnFireEvent();
    }
}