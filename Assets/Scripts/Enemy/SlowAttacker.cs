using UnityEngine;

public class SlowAttacker : Enemy
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private Renderer[] renderers;
    private MaterialPropertyBlock propBlock;
    private bool isPrimed;

    public void SetPrimed(bool primed) => isPrimed = primed;
    
    protected override void Awake()
    {
        base.Awake();
        renderers = GetComponentsInChildren<Renderer>();
        propBlock = new MaterialPropertyBlock();
    }

    protected override void SetInitialStrategy()
    {
        attackStrategy = new KamikazeAttackStrategy();
    }

    public override IEnemyState CreateAttackState()
    {
        return new KamikazeFuseState(this);
    }

    public override void TakeDamage(float amount)
    {
        if (isDead) 
            return;

        currentHealth -= amount;

        if (currentHealth <= 0f)
        {
            ChangeState(new DeadState(this));
            return;
        }

        if (!isPrimed)
            ChangeState(new HitState(this));
    }

    public void UpdateFuseVisual(float progress)
    {
        float pulse = Mathf.PingPong(progress * 10f, 1f);
        Color tint = Color.Lerp(Color.white, Color.red, pulse);

        foreach (Renderer myRenderer in renderers)
        {
            myRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, tint);
            propBlock.SetColor(ColorId, tint);
            myRenderer.SetPropertyBlock(propBlock);
        }
    }

    public void ResetFuseVisual()
    {
        foreach (Renderer myRenderer in renderers)
        {
            myRenderer.SetPropertyBlock(null);
        }
    }

    public void OnDetonated()
    {
        if (isDead)
            return;

        isDead = true;
        isPrimed = false;
        ResetFuseVisual();
        DisablePhysicsAndNavigation();

        foreach (Renderer myRenderer in renderers)
        {
            myRenderer.enabled = false;
        }

        if (audioSource != null)
            audioSource.Stop();

        AudioClip boom = stats.explosionSound;

        PlaySound(boom);

        ServiceLocator.GetService<IEventBus>().Publish(new EnemyDeathEvent());
        Destroy(gameObject, boom.length);
    }
}