using UnityEngine;

// 보스 모델(Animator 있는 곳)에 붙임
// 발사 클립(Ranged_Magic_Shoot)에는 플레이어용 FireStaff 이벤트가 들어 있다.
// 보스 탄막은 코드가 시간으로 쏘므로, 이벤트를 받기만 하고 아무것도 안 한다.
// (이 함수가 없으면 "FireStaff has no receiver" 오류가 남)
public class BossAnimEvents : MonoBehaviour
{
    public void FireStaff() { }
}