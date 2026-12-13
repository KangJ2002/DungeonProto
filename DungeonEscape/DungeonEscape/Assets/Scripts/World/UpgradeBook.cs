using UnityEngine;

// 마법서: 몬스터 무리를 다 잡으면 마지막으로 쓰러진 자리에 나타남 (RoomManager가 Create로 만듦)
// 빙글빙글 돌며 둥둥 뜨고 금빛으로 빛남. 플레이어가 닿으면 카드 고르기 화면(UpgradeScreen)을 연다
// 모양은 직접 만든 모델(Resources/Spellbook, tools/genspellbook.py). 모델을 못 찾으면 상자 두 개(표지 + 종이)로 대신함
public class UpgradeBook : MonoBehaviour
{
    // 씬에 있는 마법서들 (길 안내 화살표가 가장 가까운 것을 가리킴)
    static readonly System.Collections.Generic.List<UpgradeBook> all = new System.Collections.Generic.List<UpgradeBook>();

    public static Transform Nearest(Vector3 from)
    {
        UpgradeBook best = null;
        float bestD = float.MaxValue;
        foreach (UpgradeBook b in all)
        {
            if (b == null || b.taken) continue;
            float d = (b.transform.position - from).sqrMagnitude;
            if (d < bestD) { bestD = d; best = b; }
        }
        return best != null ? best.transform : null;
    }

    void OnEnable()  { all.Add(this); }
    void OnDisable() { all.Remove(this); }

    int key;                 // 무리 번호 (Upgrades.GroupKey)
    Vector3 startPos;
    bool taken;

    public static UpgradeBook Create(Vector3 position, int key)
    {
        var root = new GameObject("UpgradeBook_" + key);
        root.transform.position = position + Vector3.up * 0.9f;

        // 마법서 모델 (진홍 표지 + 금 장식 + 주황 보석). 없으면 상자로
        if (!AddModel(root.transform))
        {
            Box(root.transform, "Cover", new Vector3(0.55f, 0.12f, 0.42f), Vector3.zero, new Color(0.45f, 0.08f, 0.06f), new Color(0.6f, 0.2f, 0f));
            Box(root.transform, "Pages", new Vector3(0.5f, 0.13f, 0.38f), new Vector3(0.03f, 0f, 0f), new Color(0.95f, 0.9f, 0.75f), Color.black);
        }

        // 금빛 조명
        var lightGo = new GameObject("BookGlow");
        lightGo.transform.SetParent(root.transform, false);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.8f, 0.35f);
        light.intensity = 3f;
        light.range = 5f;
        light.shadows = LightShadows.None;

        // 닿는 판정 (트리거) + 움직이지 않는 Rigidbody (트리거가 확실히 불리게)
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.2f;
        root.AddComponent<Rigidbody>().isKinematic = true;

        var book = root.AddComponent<UpgradeBook>();
        book.key = key;
        return book;
    }

    static GameObject modelPrefab;    // Resources/Spellbook/Spellbook.obj
    static Material modelMat;         // 색상표 그림을 쓰는 재질 (한 번만 만들어 모든 마법서가 같이 씀)

    static bool AddModel(Transform parent)
    {
        if (modelPrefab == null) modelPrefab = Resources.Load<GameObject>("Spellbook/Spellbook");
        if (modelPrefab == null) return false;

        GameObject m = Instantiate(modelPrefab, parent, false);
        m.name = "Model";
        m.transform.localScale = Vector3.one * 1.2f;
        foreach (Collider c in m.GetComponentsInChildren<Collider>()) Destroy(c);   // 모양만

        if (modelMat == null)
        {
            Texture2D tex = Resources.Load<Texture2D>("Spellbook/kaykit_palette");
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (tex != null && lit != null)
            {
                modelMat = new Material(lit);
                modelMat.SetTexture("_BaseMap", tex);
                modelMat.EnableKeyword("_EMISSION");                       // 어두운 동굴에서도 은은하게 보이게
                modelMat.SetTexture("_EmissionMap", tex);
                modelMat.SetColor("_EmissionColor", new Color(0.3f, 0.25f, 0.2f));
            }
        }
        if (modelMat != null)
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) r.sharedMaterial = modelMat;
        return true;
    }

    static void Box(Transform parent, string name, Vector3 size, Vector3 pos, Color color, Color emission)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        Object.Destroy(g.GetComponent<Collider>());     // 모양만 (부딪히지 않게)
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = size;
        Material m = g.GetComponent<Renderer>().material;   // 이 상자만의 복사본
        m.color = color;
        if (emission != Color.black)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
        }
    }

    void Start()
    {
        startPos = transform.position;
        transform.rotation = Quaternion.Euler(0f, 0f, 20f);   // 살짝 기울여 책처럼 보이게
    }

    void Update()
    {
        transform.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.15f);
    }

    // Stay: 마법서 여러 권이 겹쳐 있어도, 앞의 카드 화면이 닫힌 뒤 차례로 열림
    void OnTriggerStay(Collider other)
    {
        if (taken || UpgradeScreen.IsOpen || !other.CompareTag("Player")) return;
        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health != null && health.IsDead) return;
        if (!UpgradeScreen.Open(key)) return;

        taken = true;
        AudioManager.Play2D(SoundId.BookPickup);
        Destroy(gameObject);
    }
}
