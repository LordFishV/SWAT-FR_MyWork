using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private float _maxHealth = 100f;

    public float Max => _maxHealth;
    public float Current { get; private set; }
    public bool IsDead => Current <= 0f;

    private void Awake() {
        Current = _maxHealth;
    }

    public void ApplyDamage(float amount) {
        if (IsDead)
            return;

        Current = Mathf.Max(0f, Current - amount);
    }
}