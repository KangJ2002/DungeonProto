using UnityEngine;

// 연습용 과녁: 맞으면 하얗게 번쩍이고 Console에 데미지를 찍는다.
// 체력이 0이 되면 다시 가득 채운다 (계속 연습할 수 있게).
public class TargetDummy : MonoBehaviour, IDamageable   // IDamageable = "맞을 수 있음"
{
    public int maxHealth = 100;

    int health;
    Renderer rend;
    Color originalColor;
    float flashTimer;            // 하얗게 보일 남은 시간

    void Awake()
    {
        health = maxHealth;
        rend = GetComponentInChildren<Renderer>();
        originalColor = rend.material.color;
    }

    public void TakeDamage(DamageInfo info)
    {
        health -= info.amount;
        Debug.Log($"{name}: {info.amount} 피해 → 남은 체력 {health}");

        flashTimer = 0.1f;
        rend.material.color = Color.white;

        if (health <= 0)
        {
            Debug.Log($"{name} 쓰러짐! (체력을 다시 채움)");
            health = maxHealth;
        }
    }

    void Update()
    {
        if (flashTimer <= 0f) return;
        flashTimer -= Time.deltaTime;
        if (flashTimer <= 0f) rend.material.color = originalColor;
    }
}