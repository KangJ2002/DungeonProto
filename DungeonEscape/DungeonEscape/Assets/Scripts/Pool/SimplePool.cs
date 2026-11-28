using System.Collections.Generic;
using UnityEngine;

// 오브젝트 풀: 프리팹 하나를 미리 여러 개 만들어 꺼 두고, 필요할 때 켜서 빌려준다.
// 다 쓴 것은 다시 꺼서 돌려받는다. (Instantiate / Destroy 반복을 없앰)
public class SimplePool : MonoBehaviour
{
    [Header("설정")]
    public GameObject prefab;          // 무엇을 담을지
    public int prewarm = 10;           // 시작할 때 미리 만들어 둘 개수

    [Header("확인용 (보기만 하세요)")]
    [SerializeField] int totalCount;   // 지금까지 만든 총 개수
    [SerializeField] int activeCount;  // 지금 사용 중인 개수

    readonly Queue<GameObject> idle = new Queue<GameObject>();   // 쉬는 것 (꺼져 있음, 줄 서 있음)
    readonly List<GameObject> active = new List<GameObject>();   // 사용 중인 것

    void Awake()
    {
        for (int i = 0; i < prewarm; i++)
            idle.Enqueue(Create());
    }

    // 새로 하나 만들어서 꺼 두기 (이 풀의 자식으로)
    GameObject Create()
    {
        GameObject obj = Instantiate(prefab, transform);

        // 돌아올 풀을 알려 줌 (PooledObject가 없으면 자동으로 붙임)
        PooledObject po = obj.GetComponent<PooledObject>();
        if (po == null) po = obj.AddComponent<PooledObject>();
        po.pool = this;

        obj.SetActive(false);
        totalCount++;
        return obj;
    }

    // 꺼내기: 쉬는 것이 있으면 그걸, 없으면 새로 만들어서
    public GameObject Get(Vector3 position, Quaternion rotation)
    {
        GameObject obj = idle.Count > 0 ? idle.Dequeue() : Create();
        obj.transform.SetPositionAndRotation(position, rotation);  // 켜기 전에 자리부터
        obj.SetActive(true);                                       // 켜지면 OnEnable에서 초기화
        active.Add(obj);
        activeCount = active.Count;
        return obj;
    }

    // 돌려놓기
    public void Release(GameObject obj)
    {
        if (!obj.activeSelf) return;    // 이미 돌아온 것 (두 번 돌려놓기 방지)
        obj.SetActive(false);
        active.Remove(obj);
        idle.Enqueue(obj);
        activeCount = active.Count;
    }

    // 사용 중인 것 전부 돌려놓기 (나중에 보스가 죽을 때 탄막 지우기 등에 씀)
    public void ReleaseAll()
    {
        foreach (GameObject obj in active.ToArray())
            Release(obj);
    }
}