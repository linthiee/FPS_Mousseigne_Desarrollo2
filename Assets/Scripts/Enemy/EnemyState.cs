using UnityEngine;

public interface IEnemyState
{
    void Enter();
    void UpdateState();
    void Exit();
}

public class IdleState : IEnemyState
{
    private readonly Enemy enemy;
    private readonly int idleHash = Animator.StringToHash("Idle");

    public IdleState(Enemy enemy) => this.enemy = enemy;

    public void Enter()
    {
        if (enemy.agent != null && enemy.agent.isOnNavMesh)
            enemy.agent.ResetPath();

        if (enemy.anim != null)
            enemy.anim.CrossFade(idleHash, 0.2f);
    }

    public void UpdateState()
    {
        if (enemy.GetHorizontalDistanceToPlayer() <= enemy.GetStats().range)
            enemy.ChangeState(new ChaseState(enemy));
    }

    public void Exit()
    {
    }
}

public class ChaseState : IEnemyState
{
    private readonly Enemy enemy;
    private readonly EnemySO stats;
    private readonly int walkHash = Animator.StringToHash("Walk");

    public ChaseState(Enemy enemy)
    {
        this.enemy = enemy;
        this.stats = enemy.GetStats();
    }

    public void Enter()
    {
        if (enemy.agent.enabled)
        {
            enemy.agent.speed = stats.moveSpeed;
            enemy.agent.stoppingDistance = enemy.GetEffectiveStoppingDistance();
        }

        enemy.audioSource.clip = stats.walk;
        enemy.audioSource.loop = true;
        if (!enemy.audioSource.isPlaying)
            enemy.audioSource.Play();

        enemy.anim.CrossFade(walkHash, 0.2f);
    }

    public void UpdateState()
    {
        if (!enemy.agent.isOnNavMesh)
            return;

        float distance = enemy.GetHorizontalDistanceToPlayer();

        if (enemy.CanRetreat && distance < stats.retreatDistance)
        {
            enemy.agent.stoppingDistance = 0.2f;
            if (enemy.TryRetreatFromPlayer())
                return;
        }
        else
        {
            enemy.agent.stoppingDistance = enemy.GetEffectiveStoppingDistance();
        }

        bool canSee = !enemy.NeedsLineOfSight || enemy.HasLineOfSight();
        if (distance <= stats.attackRange && canSee)
        {
            enemy.ChangeState(enemy.CreateAttackState());
            return;
        }

        enemy.agent.SetDestination(enemy.player.position);
    }

    public void Exit()
    {
        if (enemy.audioSource.isPlaying)
            enemy.audioSource.Stop();
    }
}

public class AttackState : IEnemyState
{
    private readonly Enemy enemy;
    private readonly EnemySO stats;
    private readonly int[] attackHashes;
    private readonly int idleHash = Animator.StringToHash("Idle");

    private float cycleTimer;
    private float cooldown;
    private float windupTime;
    private float idleTime;
    private int step;

    public AttackState(Enemy enemy)
    {
        this.enemy = enemy;
        this.stats = enemy.GetStats();

        string[] animNames = stats.attackAnimations;
        attackHashes = new int[animNames != null ? animNames.Length : 0];
        for (int i = 0; i < attackHashes.Length; i++)
            attackHashes[i] = Animator.StringToHash(animNames[i]);
    }

    public void Enter()
    {
        if (enemy.agent.isOnNavMesh)
            enemy.agent.ResetPath();

        StartAttackSwing();
    }

    private void StartAttackSwing()
    {
        cycleTimer = 0f;
        step = 0;
        cooldown = stats.attackCooldown;
        windupTime = Mathf.Min(stats.attackWindup, cooldown * 0.8f);
        idleTime = Mathf.Max(windupTime + 0.25f, cooldown - 0.3f);

        if (attackHashes.Length > 0)
        {
            int randomAttack = attackHashes[Random.Range(0, attackHashes.Length)];
            enemy.anim.CrossFade(randomAttack, 0.1f, -1, 0f);
        }

        enemy.PlaySound(stats.attack);
    }

    public void UpdateState()
    {
        enemy.FacePlayer();
        cycleTimer += Time.deltaTime;

        float distance = enemy.GetHorizontalDistanceToPlayer();
        bool shouldRetreat = enemy.CanRetreat && distance < stats.retreatDistance;

        if (shouldRetreat && step >= 1)
        {
            enemy.ChangeState(new ChaseState(enemy));
            return;
        }

        if (step == 0 && cycleTimer >= windupTime)
        {
            step = 1;
            if (!enemy.NeedsLineOfSight || enemy.HasLineOfSight())
                enemy.PerformAttack();
        }

        if (step == 1 && cycleTimer >= idleTime)
        {
            step = 2;
            enemy.anim.CrossFade(idleHash, 0.15f);
        }

        if (cycleTimer >= cooldown)
        {
            bool lostSight = enemy.NeedsLineOfSight && !enemy.HasLineOfSight();
            if (distance > stats.attackRange + 0.25f || lostSight || shouldRetreat)
                enemy.ChangeState(new ChaseState(enemy));
            else
                StartAttackSwing();
        }
    }

    public void Exit()
    {
    }
}

public class HitState : IEnemyState
{
    private readonly Enemy enemy;
    private readonly int hitHash = Animator.StringToHash("Get_Hit");
    private float hitTimer;
    private const float StunDuration = 0.45f;

    public HitState(Enemy enemy) => this.enemy = enemy;

    public void Enter()
    {
        if (enemy.agent.isOnNavMesh)
            enemy.agent.ResetPath();

        enemy.anim.CrossFade(hitHash, 0.15f);

        enemy.PlaySound(enemy.GetStats().hit);
        hitTimer = StunDuration;
    }

    public void UpdateState()
    {
        hitTimer -= Time.deltaTime;
        if (enemy.player == null) 
            return;

        float distance = enemy.GetHorizontalDistanceToPlayer();
        EnemySO stats = enemy.GetStats();

        if (distance <= stats.attackRange && (!enemy.NeedsLineOfSight || enemy.HasLineOfSight()))
            enemy.ChangeState(enemy.CreateAttackState());
        else if (distance <= stats.range)
            enemy.ChangeState(new ChaseState(enemy));
        else
            enemy.ChangeState(new IdleState(enemy));
    }

    public void Exit()
    {
    }
}

public class DeadState : IEnemyState
{
    private readonly Enemy enemy;
    private readonly bool playDeathSound;
    private readonly int deadHash = Animator.StringToHash("Dead");

    public DeadState(Enemy enemy, bool playDeathSound = true)
    {
        this.enemy = enemy;
        this.playDeathSound = playDeathSound;
    }

    public void Enter()
    {
        if (enemy.isDead)
            return;
        
        enemy.isDead = true;

        enemy.DisablePhysicsAndNavigation();

        if (playDeathSound)
            enemy.PlaySound(enemy.GetStats().dead);

        if (enemy.anim != null)
            enemy.anim.CrossFade(deadHash, 0.2f);

        ServiceLocator.GetService<IEventBus>().Publish(new EnemyDeathEvent());
    }

    public void UpdateState()
    {
    }

    public void Exit()
    {
    }
}

public class KamikazeFuseState : IEnemyState
{
    private readonly SlowAttacker kamikaze;
    private readonly int attackHash;
    private float fuseTimer;
    private float totalFuse;
    private bool detonated;

    public KamikazeFuseState(SlowAttacker kamikaze)
    {
        this.kamikaze = kamikaze;
        string[] animNames = kamikaze.GetStats().attackAnimations;
        attackHash = animNames.Length > 0 ? Animator.StringToHash(animNames[0]) : 0;
    }

    public void Enter()
    {
        EnemySO stats = kamikaze.GetStats();
        kamikaze.SetPrimed(true);

        totalFuse = stats.fuseDuration;
        fuseTimer = totalFuse;
        detonated = false;

        if (kamikaze.agent.isOnNavMesh)
        {
            kamikaze.agent.stoppingDistance = 0.8f;
            kamikaze.agent.speed = stats.moveSpeed;
        }

        if (attackHash != 0)
            kamikaze.anim.CrossFade(attackHash, 0.1f, -1, 0f);

        kamikaze.PlaySound(stats.fuseSound);
    }

    public void UpdateState()
    {
        if (detonated || kamikaze.isDead)
            return;

        kamikaze.FacePlayer(15f);
        if (kamikaze.agent.isOnNavMesh)
            kamikaze.agent.SetDestination(kamikaze.player.position);

        fuseTimer -= Time.deltaTime;
        kamikaze.UpdateFuseVisual(1f - Mathf.Clamp01(fuseTimer / totalFuse));

        if (fuseTimer <= 0f)
        {
            detonated = true;
            kamikaze.PerformAttack();
        }
    }

    public void Exit() => kamikaze.ResetFuseVisual();
}