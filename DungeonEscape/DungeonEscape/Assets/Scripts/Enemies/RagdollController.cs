using UnityEngine;
using UnityEngine.AI;

// 래그돌: 살아 있는 동안은 뼈 물리를 꺼 두고(애니메이션이 뼈를 움직임),
// 죽는 순간 애니메이션을 끄고 뼈 물리를 켜서 쓰러지게 한다.
// (해골 몬스터·보스 루트에 붙임)
public class RagdollController : MonoBehaviour
{
    [Header("연결")]
    public Animator animator;        // 모델의 Animator
    public Collider mainCollider;    // 살아 있을 때 맞는 몸통 캡슐 (Enemy 레이어)

    Rigidbody[] bones;               // Ragdoll Wizard가 뼈마다 붙인 Rigidbody
    Collider[] boneColliders;

    // 래그돌 몸 가운데 (첫 뼈 = 엉덩이). 뼛가루 위치 등에 씀
    public Vector3 CenterPosition => bones.Length > 0 ? bones[0].position : transform.position;

    void Awake()
    {
        bones = animator.GetComponentsInChildren<Rigidbody>();
        boneColliders = new Collider[bones.Length];
        for (int i = 0; i < bones.Length; i++)
            boneColliders[i] = bones[i].GetComponent<Collider>();

        SetRagdoll(false);           // 처음엔 꺼 둠
    }

    // on = true: 물리가 뼈를 움직임 / false: 애니메이션이 뼈를 움직임
    void SetRagdoll(bool on)
    {
        for (int i = 0; i < bones.Length; i++)
        {
            bones[i].isKinematic = !on;      // Kinematic = 물리 영향을 안 받음
            boneColliders[i].enabled = on;
        }
    }

    // 죽는 순간 부름. hitPoint·hitDir = 마지막으로 맞은 곳과 날아온 방향
    public void Activate(Vector3 hitPoint, Vector3 hitDir, float force)
    {
        // 1) 애니메이션·길찾기·몸통 판정 끄기
        animator.enabled = false;
        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.enabled = false;
        mainCollider.enabled = false;

        // 2) 뼈 물리 켜기
        SetRagdoll(true);

        // 3) 맞은 곳에서 가장 가까운 뼈를 찾아 맞은 방향(+ 살짝 위)으로 밀기
        Rigidbody nearest = bones[0];
        float best = float.MaxValue;
        foreach (Rigidbody b in bones)
        {
            float d = (b.worldCenterOfMass - hitPoint).sqrMagnitude;
            if (d < best) { best = d; nearest = b; }
        }
        Vector3 push = (hitDir.normalized + Vector3.up * 0.3f).normalized;
        nearest.AddForce(push * force, ForceMode.Impulse);   // Impulse = 한 번에 확 밀기
    }
}