using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    public float Health = 100f;
    public float Stamina = 100f;
    public float Battery = 100f;
    public float Fear;
    public float Noise;

    public float MaxStamina = 100f;
    public float MaxBattery = 100f;

    bool sprinting;
    bool crouching;
    bool moving;
    float staminaDelay;
    float noiseTimer;
    float damageCooldown;

    public bool CanSprint { get { return Stamina > 4f; } }
    public bool IsDead { get { return Health <= 0f; } }

    public void SetMovement(bool isSprinting, bool isCrouching, bool isMoving)
    {
        sprinting = isSprinting;
        crouching = isCrouching;
        moving = isMoving;
    }

    public void SetNoise(float radius)
    {
        Noise = Mathf.Max(Noise, radius);
        noiseTimer = 0.45f;
    }

    public void AddBattery(float amount)
    {
        Battery = Mathf.Min(MaxBattery, Battery + amount);
    }

    public void DrainBattery(float amount)
    {
        Battery = Mathf.Max(0f, Battery - amount);
    }

    public void Damage(float amount, string cause)
    {
        if (damageCooldown > 0f || IsDead) return;
        damageCooldown = 1.2f;
        Health = Mathf.Max(0f, Health - amount);
        Fear = Mathf.Min(100f, Fear + 35f);
        GameManager.I.OnPlayerDamaged(amount);
        if (Health <= 0f) GameManager.I.KillPlayer(cause);
    }

    public void Heal(float amount)
    {
        Health = Mathf.Min(100f, Health + amount);
    }

    void Update()
    {
        if (GameManager.I == null || GameManager.I.Current != GameManager.GameState.Playing) return;
        float dt = Time.deltaTime;
        if (damageCooldown > 0f) damageCooldown -= dt;

        if (sprinting && moving)
        {
            Stamina = Mathf.Max(0f, Stamina - 17f * dt);
            staminaDelay = 1.1f;
        }
        else
        {
            staminaDelay -= dt;
            if (staminaDelay <= 0f)
                Stamina = Mathf.Min(MaxStamina, Stamina + (crouching ? 9f : 14f) * dt);
        }

        if (noiseTimer > 0f)
        {
            noiseTimer -= dt;
            if (noiseTimer <= 0f) Noise = 0f;
        }

        UpdateFear(dt);
    }

    void UpdateFear(float dt)
    {
        float target = 6f;

        bool lit = false;
        for (int i = 0; i < GameManager.I.Level.Lights.Count; i++)
        {
            Light l = GameManager.I.Level.Lights[i];
            if (l == null || !l.enabled || !l.gameObject.activeInHierarchy) continue;
            if ((l.transform.position - transform.position).sqrMagnitude < 42f) { lit = true; break; }
        }
        bool torchOn = GameManager.I.Player != null && GameManager.I.Player.Torch != null && GameManager.I.Player.Torch.IsOn;
        if (!lit && !torchOn) target += 34f;
        else if (!lit) target += 14f;

        EnemyAI enemy = GameManager.I.Enemy;
        if (enemy != null && enemy.IsHunting)
        {
            float d = Vector3.Distance(enemy.transform.position, transform.position);
            target += Mathf.Lerp(70f, 12f, Mathf.Clamp01(d / 26f));
        }

        if (GameManager.I.PowerRestored) target -= 8f;
        target += (1f - Health / 100f) * 22f;

        Fear = Mathf.MoveTowards(Fear, Mathf.Clamp(target, 0f, 100f), dt * (target > Fear ? 9f : 3.5f));
    }
}
