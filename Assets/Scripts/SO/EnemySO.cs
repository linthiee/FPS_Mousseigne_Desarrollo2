using UnityEngine;

[CreateAssetMenu(fileName = "EnemySO", menuName = "FPS/Enemy Stats")]
public class EnemySO : ScriptableObject
{
    [Header("Movement")]
    public float moveSpeed;
    public float stoppingDistance;
    public float range;

    [Header("Combat")]
    public float damage;
    public float attackRange;
    public float attackCooldown;
    public float attackWindup = 0.35f;
    public float knockbackForce = 4f;
    public string[] attackAnimations;

    [Header("Ranged / Thrower")]
    public GameObject projectilePrefab;
    public float projectileSpeed = 18f;
    public float retreatDistance = 5.5f;
    public AudioClip throwSound;
    public AudioClip projectileImpactSound;

    [Header("Kamikaze / Explosion")]
    public float explosionRadius = 5.5f;
    public float fuseDuration = 0.65f;
    public AudioClip fuseSound;
    public AudioClip explosionSound;

    [Header("Health")]
    public int maxHealth;

    [Header("Audio")]
    public AudioClip walk;
    public AudioClip attack;
    public AudioClip hit;
    public AudioClip dead;
}
