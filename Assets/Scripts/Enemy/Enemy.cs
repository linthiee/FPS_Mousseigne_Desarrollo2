using UnityEngine;
using UnityEngine.AI;

public abstract class Enemy : MonoBehaviour, IDamageable
{
    [SerializeField] protected EnemySO stats;
    [SerializeField] public AudioSource audioSource;
    [SerializeField] private LayerMask lineOfSightObstacles = ~0;

    public NavMeshAgent agent;
    public Animator anim;
    public Transform player;

    protected IAttackStrategy attackStrategy;
    private IEnemyState currentState;
    protected float currentHealth;

    private int losMask;

    public bool isDead = false;

    public virtual bool NeedsLineOfSight => false;
    public virtual bool CanRetreat => stats.retreatDistance > 0f;
    
    public virtual IEnemyState CreateAttackState() => new AttackState(this);

    public EnemySO GetStats() => stats;

    public float GetEffectiveStoppingDistance() => Mathf.Min(stats.stoppingDistance, Mathf.Max(0.5f, stats.attackRange - 0.35f));

    public float GetHorizontalDistanceToPlayer() => GetFlatOffsetToPlayer().magnitude;

    public Vector3 GetProjectileSpawnPosition() => transform.position + Vector3.up * 1.4f + transform.forward * 0.75f;
    
    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        losMask = lineOfSightObstacles & ~LayerMask.GetMask("Enemy", "Ignore Raycast", "UI");

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        player = playerObj.transform;

        agent.speed = stats.moveSpeed;
        agent.stoppingDistance = GetEffectiveStoppingDistance();

        currentHealth = stats.maxHealth;

        SetInitialStrategy();
    }

    protected virtual void Start()
    {
        ChangeState(new IdleState(this));
    }

    protected virtual void Update()
    {
        if (!isDead && currentState != null)
            currentState.UpdateState();
    }

    protected abstract void SetInitialStrategy();

    public virtual void TakeDamage(float amount)
    {
        if (isDead)
            return;

        currentHealth -= amount;
        ChangeState(currentHealth <= 0f ? new DeadState(this) : new HitState(this));
    }

    public void PerformAttack()
    {
        if (!isDead)
            attackStrategy.ExecuteAttack(this, player, stats);
    }

    public void ChangeState(IEnemyState newState)
    {
        if (isDead)
            return;

        currentState?.Exit();
        currentState = newState;
        currentState.Enter();
    }

    public void PlaySound(AudioClip clip, float volume = 1f)
    {
        audioSource.PlayOneShot(clip, volume);
    }

    public void FacePlayer(float turnSpeed = 12f)
    {
        Vector3 direction = GetFlatOffsetToPlayer();
        if (direction.sqrMagnitude < 0.001f)
            return;

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction),
            turnSpeed * Time.deltaTime);
    }

    public bool HasLineOfSight()
    {
        Vector3 origin = transform.position + Vector3.up * 1.4f;
        Vector3 target = player.position + Vector3.up * 0.4f;

        if (Physics.Linecast(origin, target, out RaycastHit hit, losMask, QueryTriggerInteraction.Ignore))
        {
            return hit.transform == player || hit.transform.IsChildOf(player) ||
                   hit.collider.GetComponentInParent<PlayerController>() != null;
        }

        return true;
    }

    public bool TryRetreatFromPlayer()
    {
        Vector3 offset = GetFlatOffsetToPlayer();
        Vector3 awayDir = offset.sqrMagnitude > 0.001f ? -offset.normalized : -transform.forward;
        
        float retreatDist = stats.retreatDistance > 0.1f ? stats.retreatDistance : 5.5f;
        
        Vector3 candidate = transform.position + awayDir * Mathf.Max(3f, retreatDist * 0.75f);

        if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
            return true;
        }

        return false;
    }

    public void DisablePhysicsAndNavigation()
    {
        if (agent.isOnNavMesh)
            agent.ResetPath();
        
        agent.enabled = false;

        foreach (Collider myCollider in GetComponentsInChildren<Collider>())
            myCollider.enabled = false;
    }

    private Vector3 GetFlatOffsetToPlayer()
    {
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        
        return offset;
    }
}