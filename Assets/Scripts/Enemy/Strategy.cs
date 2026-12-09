using UnityEngine;

public interface IAttackStrategy
{
    void ExecuteAttack(Enemy attacker, Transform player, EnemySO stats);
}

public class MeleeAttackStrategy : IAttackStrategy
{
    public void ExecuteAttack(Enemy attacker, Transform player, EnemySO stats)
    {
        float horizontalDist = attacker.GetHorizontalDistanceToPlayer();
        float verticalDiff = Mathf.Abs(player.position.y - attacker.transform.position.y);

        if (horizontalDist > stats.attackRange + 0.8f || verticalDiff > 2.6f)
            return;

        IDamageable target = player.GetComponentInParent<IDamageable>();
        target?.TakeDamage(stats.damage);

        if (stats.knockbackForce > 0f && player.TryGetComponent(out Rigidbody playerRb))
        {
            Vector3 pushDir = player.position - attacker.transform.position;
            pushDir.y = 0.2f;
            playerRb.AddForce(pushDir.normalized * stats.knockbackForce, ForceMode.Impulse);
        }
    }
}

public class ThrowProjectileStrategy : IAttackStrategy
{
    public void ExecuteAttack(Enemy attacker, Transform player, EnemySO stats)
    {
        Vector3 spawnPos = attacker.GetProjectileSpawnPosition();
        Vector3 direction = (player.position + Vector3.up * 0.35f - spawnPos).normalized;
        float speed = stats.projectileSpeed;

        GameObject projObj = Object.Instantiate(stats.projectilePrefab, spawnPos, Quaternion.LookRotation(direction));
        EnemyProjectile projectile = projObj.GetComponent<EnemyProjectile>() ?? projObj.AddComponent<EnemyProjectile>();

        projectile.Initialize(
            direction,
            speed,
            stats.damage,
            stats.knockbackForce,
            stats.projectileImpactSound,
            attacker.gameObject
        );

        attacker.PlaySound(stats.throwSound);
    }
}

public class KamikazeAttackStrategy : IAttackStrategy
{
    public void ExecuteAttack(Enemy attacker, Transform player, EnemySO stats)
    {
        Vector3 blastCenter = attacker.transform.position + Vector3.up * 0.8f;
        float radius = stats.explosionRadius;
        float knockback = Mathf.Max(4f, stats.knockbackForce);

        if (player != null && Vector3.Distance(blastCenter, player.position) <= radius)
        {
            IDamageable target = player.GetComponentInParent<IDamageable>() ?? player.GetComponentInChildren<IDamageable>();
            target?.TakeDamage(stats.damage);

            Rigidbody playerRb = player.GetComponentInParent<Rigidbody>();
            if (playerRb != null && !playerRb.isKinematic)
            {
                Vector3 pushDir = (player.position - blastCenter).normalized + Vector3.up * 0.35f;
                playerRb.AddForce(pushDir.normalized * knockback, ForceMode.Impulse);
            }
        }

        foreach (Collider myCollider in Physics.OverlapSphere(blastCenter, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            Rigidbody rb = myCollider.attachedRigidbody;
            if (rb != null && !rb.isKinematic && myCollider.transform.root != player.root)
            {
                rb.AddExplosionForce(knockback * 40f, blastCenter, radius, 1f, ForceMode.Impulse);
            }
        }

        if (attacker is SlowAttacker kamikaze)
        {
            kamikaze.OnDetonated();
        }
        else
        {
            attacker.PlaySound(stats.explosionSound );
            attacker.ChangeState(new DeadState(attacker, false));
        }
    }
}