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
    [SerializeField] private Transform gunVisualRoot;

    [Header("Effects")] [SerializeField] private ParticleSystem muzzleFlash;
    [SerializeField] private AudioSource audioSource;

    private IEventBus _eventBus;
    private int currentBullets;
    private int reserveAmmo;
    private float nextTimeToFire = 0f;
    private bool isTriggerPulled = false;
    private bool isReloading = false;
    private bool isDead = false;
    private Coroutine reloadCoroutine;
    private Quaternion baseVisualRot;
    private Vector3 baseVisualPos;

    private readonly int fireHash = Animator.StringToHash("Fire");

    void Awake()
    {
        _eventBus = ServiceLocator.GetService<IEventBus>();
        _eventBus.Subscribe<PlayerShootEvent>(OnPlayerShoot);
        _eventBus.Subscribe<PlayerRechargeEvent>(OnPlayerRecharge);
        _eventBus.Subscribe<PlayerDeathEvent>(OnPlayerDeath);

        if (gunVisualRoot == null && gunAnimator != null)
        {
            gunVisualRoot = gunAnimator.transform;
        }

        if (gunVisualRoot != null)
        {
            baseVisualRot = gunVisualRoot.localRotation;
            baseVisualPos = gunVisualRoot.localPosition;
        }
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
        if (isDead || isReloading)
            return;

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
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }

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

        reloadCoroutine = StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        isReloading = true;
        isTriggerPulled = false;
        PublishAmmo();

        audioSource.pitch = 1f;
        audioSource.PlayOneShot(stats.reload);

        float duration = Mathf.Max(0.4f, stats.reloadDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float norm = Mathf.Clamp01(elapsed / duration);
            float curve = Mathf.Sin(norm * Mathf.PI);
            gunVisualRoot.localRotation = baseVisualRot * Quaternion.Euler(curve * 28f, 0f, -curve * 18f);
            gunVisualRoot.localPosition = baseVisualPos + new Vector3(0f, -curve * 0.06f, -curve * 0.03f);

            yield return null;
        }

        gunVisualRoot.localRotation = baseVisualRot;
        gunVisualRoot.localPosition = baseVisualPos;

        int maxMag = stats.maxMagazineAmmo;
        int needed = maxMag - currentBullets;
        int loaded = Mathf.Min(needed, reserveAmmo);
        currentBullets += loaded;
        reserveAmmo -= loaded;

        isReloading = false;
        nextTimeToFire = Time.time + 0.05f;
        reloadCoroutine = null;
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