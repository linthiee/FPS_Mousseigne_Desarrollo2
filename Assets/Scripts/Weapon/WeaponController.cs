using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public class WeaponController : MonoBehaviour
{
    [Header("Config")] [SerializeField] private WeaponSO stats;

    [Header("References")] [SerializeField]
    private Camera playerCamera;

    [SerializeField] private Animator gunAnimator;

    [Header("Effects")] [SerializeField] private ParticleSystem muzzleFlash;
    [SerializeField] private AudioSource audioSource;

    private IEventBus _eventBus;
    private int currentBullets;
    private int reserveAmmo;
    private float nextTimeToFire = 0f;
    private bool isTriggerPulled = false;
    private bool isReloading = false;
    private bool isDead = false;
    private float reloadTimer = 0f;
    private float activeReloadDuration = 1.45f;

    private readonly int fireHash = Animator.StringToHash("Fire");

    void Awake()
    {
        _eventBus = ServiceLocator.GetService<IEventBus>();
        _eventBus.Subscribe<PlayerShootEvent>(OnPlayerShoot);
        _eventBus.Subscribe<PlayerRechargeEvent>(OnPlayerRecharge);
        _eventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);
    }

    void Start()
    {
        int maxMag = stats.maxMagazineAmmo;
        int startReserve = stats.startingReserveAmmo;

        currentBullets = maxMag;
        reserveAmmo = startReserve;
        PublishAmmo();
    }

    void Update()
    {
        if (isDead)
            return;

        if (isReloading)
        {
            UpdateReload();
            return;
        }

        float fireRate = stats.fireRate;

        if (isTriggerPulled && Time.time >= nextTimeToFire)
        {
            nextTimeToFire = Time.time + 1f / Mathf.Max(0.1f, fireRate);

            if (currentBullets > 0)
            {
                ExecuteShoot();
            }
            else
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(stats.emptyMag);

                isTriggerPulled = false;

                if (reserveAmmo > 0)
                {
                    TryStartReload();
                }
            }
        }
    }

    private void ExecuteShoot()
    {
        currentBullets--;
        PublishAmmo();

        audioSource.pitch = Random.Range(0.97f, 1.03f);
        audioSource.PlayOneShot(stats.gunshot);

        gunAnimator.CrossFade(fireHash, 0.05f, 0, 0f);

        muzzleFlash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        muzzleFlash.Play(true);

        float maxRange = stats.maxRange;
        float damage = stats.damage;
        float impactForce = stats.impactForce;
        int hitMask = ~LayerMask.GetMask("Player", "Ignore Raycast", "UI");

        if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out RaycastHit hit,
                maxRange, hitMask))
        {
            Enemy enemyHit = hit.collider.GetComponentInParent<Enemy>();
            if (enemyHit != null)
            {
                enemyHit.TakeDamage(damage);
            }
            else
            {
                if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                {
                    hit.rigidbody.WakeUp();
                    hit.rigidbody.AddForceAtPosition(playerCamera.transform.forward * impactForce, hit.point,
                        ForceMode.Impulse);
                }

                audioSource.PlayOneShot(stats.bulletImpact);
            }
        }

        if (currentBullets <= 0)
        {
            isTriggerPulled = false;
        }
    }

    private void OnDestroy()
    {
        if (_eventBus != null)
        {
            _eventBus.Unsubscribe<PlayerShootEvent>(OnPlayerShoot);
            _eventBus.Unsubscribe<PlayerRechargeEvent>(OnPlayerRecharge);
            _eventBus.Unsubscribe<PlayerDeathEvent>(OnPlayerDeath);
        }
    }

    private void OnPlayerShoot(PlayerShootEvent eventData)
    {
        if (isDead || isReloading)
        {
            isTriggerPulled = false;
            return;
        }

        isTriggerPulled = eventData.isShooting;
    }

    private void OnPlayerRecharge(PlayerRechargeEvent eventData)
    {
        if (isDead)
            return;

        TryStartReload();
    }

    private void OnPlayerDeath(PlayerDeathEvent obj)
    {
        isDead = true;
        isTriggerPulled = false;

        isReloading = false;
    }

    private void TryStartReload()
    {
        if (isReloading)
            return;

        int maxMag = stats.maxMagazineAmmo;
        if (currentBullets >= maxMag)
            return;

        if (reserveAmmo <= 0)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(stats.emptyMag);

            return;
        }

        StartReload();
    }

    private void StartReload()
    {
        isReloading = true;
        isTriggerPulled = false;

        reloadTimer = 0f;
        activeReloadDuration = stats.reloadDuration;
        PublishAmmo();

        audioSource.pitch = 1f;
        audioSource.PlayOneShot(stats.reload);
    }
    
    private void UpdateReload()
    {
        reloadTimer += Time.deltaTime;
       
        if (reloadTimer >= activeReloadDuration)
        {
            CompleteReload();
        }
    }

    private void CompleteReload()
    {
        int maxMag = stats.maxMagazineAmmo;
        int needed = maxMag - currentBullets;
        int loaded = Mathf.Min(needed, reserveAmmo);
        
        currentBullets += loaded;
        reserveAmmo -= loaded;
        isReloading = false;
        reloadTimer = 0f;
        nextTimeToFire = Time.time + 0.05f;

        PublishAmmo();
    }

    public bool AddAmmo(int amount)
    {
        int maxReserve = stats.maxReserveAmmo;
        if (amount <= 0 || reserveAmmo >= maxReserve)
            return false;

        reserveAmmo = Mathf.Min(maxReserve, reserveAmmo + amount);
        PublishAmmo();
        return true;
    }

    private void PublishAmmo()
    {
        if (_eventBus != null)
        {
            _eventBus.Publish(new AmmoChangedEvent(currentBullets, reserveAmmo, isReloading));
        }
    }
}