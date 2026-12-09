public class FastAttacker : Enemy
{
    public override bool NeedsLineOfSight => true;
    public override bool CanRetreat => true;

    protected override void SetInitialStrategy()
    {
        attackStrategy = new ThrowProjectileStrategy();
    }
}