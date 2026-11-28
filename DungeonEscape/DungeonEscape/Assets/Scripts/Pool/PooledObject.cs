using UnityEngine;

// 풀에서 나온 오브젝트에 붙는 꼬리표. 다 쓰면 Release()로 자기 풀에 돌아간다.
// (SimplePool이 자동으로 붙여 주므로 프리팹에 직접 붙이지 않아도 된다)
public class PooledObject : MonoBehaviour
{
    [HideInInspector] public SimplePool pool;   // 돌아갈 풀

    public void Release()
    {
        if (pool != null) pool.Release(gameObject);
        else Destroy(gameObject);   // 풀 없이 씬에 직접 놓은 것이면 그냥 지움
    }
}