using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour, IDamageable
{
    [SerializeField] private PlayerSO stats;

    [SerializeField] AudioSource audioSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] Camera playerCamera;

    private IEventBus _eventBus;
    private InputSystem_Actions actions;
    public float Health { get; private set; }
    public float MaxHealth => stats.maxHealth;
    private bool isDead = false;

    private void OnEnable()
    {
        actions.Player.Enable();

        actions.Player.Shoot.performed += DoShoot;
        actions.Player.Recharge.performed += DoRecharge;
        actions.Player.Shoot.canceled += DoNotShoot;
    }

    public void Awake()
    {
        _eventBus = ServiceLocator.GetService<IEventBus>();
        actions = new InputSystem_Actions();

        AudioSource[] sources = GetComponents<AudioSource>();
    }

    public void Start()
    {
        Health = MaxHealth;
        _eventBus.Publish(new PlayerHealthChangedEvent(Health, MaxHealth));

        audioSource.clip = stats.breathing;
        audioSource.loop = true;
        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    private void OnDisable()
    {
        actions.Player.Shoot.performed -= DoShoot;
        actions.Player.Recharge.performed -= DoRecharge;
        actions.Player.Shoot.canceled -= DoNotShoot;

        actions.Player.Disable();
    }

    private void OnDestroy()
    {
        actions.Dispose();
    }

    public void TakeDamage(float amount)
    {
        if (isDead)
            return;

        float roundedDamage = Mathf.Max(1f, Mathf.Round(amount));
        Health = Mathf.Max(0f, Mathf.Round(Health - roundedDamage));
        _eventBus.Publish(new TakeDmgEvent());
        _eventBus.Publish(new PlayerHealthChangedEvent(Health, MaxHealth));

        if (Health <= 0f)
        {
            Die();
        }

        sfxSource.pitch = Random.Range(0.96f, 1.04f);
        sfxSource.PlayOneShot(stats.hurt);
    }

    public bool Heal(float amount)
    {
        if (isDead || Health >= MaxHealth)
            return false;

        Health = Mathf.Min(MaxHealth, Mathf.Round(Health + amount));
        if (MaxHealth - Health < 1f)
        {
            Health = MaxHealth;
        }

        _eventBus.Publish(new PlayerHealthChangedEvent(Health, MaxHealth));

        return true;
    }

    private void Die()
    {
        isDead = true;
        actions.Player.Disable();

        if (audioSource.isPlaying)
        {
            audioSource.Stop();
        }

        sfxSource.PlayOneShot(stats.death);

        _eventBus.Publish(new PlayerDeathEvent());
    }

    private void DoShoot(InputAction.CallbackContext value)
    {
        if (Time.timeScale <= 0f || isDead)
            return;

        Debug.Log("llamando a shoot event");
        _eventBus.Publish(new PlayerShootEvent(true));
    }

    private void DoRecharge(InputAction.CallbackContext value)
    {
        if (isDead)
            return;

        Debug.Log("llamando a recharge event");
        _eventBus.Publish(new PlayerRechargeEvent());
    }

    private void DoNotShoot(InputAction.CallbackContext value)
    {
        if (isDead)
            return;

        Debug.Log("not shooting");
        _eventBus.Publish(new PlayerShootEvent(false));
    }

    public void PlayVFX(AudioClip clip)
    {
        sfxSource.PlayOneShot(clip);
    }
}