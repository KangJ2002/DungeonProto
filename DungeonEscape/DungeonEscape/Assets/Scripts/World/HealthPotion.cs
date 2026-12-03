using UnityEngine;

// 회복 물약: 빙글빙글 돌며 둥둥 뜬다.
// 플레이어가 닿으면 체력 +40 (최대 체력까지). 체력이 가득이면 줍지 않고 그대로 둔다.
public class HealthPotion : MonoBehaviour
{
    public int healAmount = 40;
    public float spinSpeed = 90f;
    public float bobHeight = 0.15f;
    public float bobSpeed = 2f;

    Vector3 startPos;

    void OnEnable()
    {
        startPos = transform.position;
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    // Stay: 체력이 가득일 때 서 있다가 맞아서 줄어들어도 바로 주울 수 있게
    void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerHealth health = other.GetComponent<PlayerHealth>();
        if (health == null || health.IsDead || health.Current >= health.Max) return;

        health.Heal(healAmount);
        AudioManager.Play2D(SoundId.PotionPickup);
        gameObject.SetActive(false);
    }
}
