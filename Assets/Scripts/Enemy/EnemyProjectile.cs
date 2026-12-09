using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float radius = 0.28f;
    [SerializeField] private float maxLifetime = 5f;
    [SerializeField] private LayerMask hitMask = ~0;
    [SerializeField] private AudioSource audioSource;

    private Vector3 direction;
    
    private float speed;
    private float damage;
    private float knockbackForce;
    
    private AudioClip impactSound;
    
    private Transform owner;
    
    private float lifeTimer;
    
    private int effectiveMask;

    private bool IsOwner(Collider myCollider) => myCollider.transform.IsChildOf(owner);
    
    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        effectiveMask = hitMask & ~LayerMask.GetMask("Enemy", "Ignore Raycast", "UI");

        foreach (Rigidbody rb in GetComponentsInChildren<Rigidbody>())
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        foreach (Collider myCollider in GetComponentsInChildren<Collider>())
            myCollider.enabled = false;
    }

    public void Initialize(Vector3 direction, float speed, float damage, float knockbackForce, AudioClip impactSound,
        GameObject owner)
    {
        this.direction = direction.normalized;
        this.speed = speed;
        this.damage = damage;
        this.knockbackForce = knockbackForce;
        this.impactSound = impactSound;
        this.owner = owner.transform;
        lifeTimer = maxLifetime;
    }

    private void Update()
    {
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        if (Physics.SphereCast(transform.position, radius, direction, out RaycastHit hit, speed * Time.deltaTime, effectiveMask, QueryTriggerInteraction.Ignore) && !IsOwner(hit.collider))
        {
            Vector3 hitPoint = hit.distance > 0f ? hit.point : transform.position;
            HandleImpact(hit.collider, hitPoint);
            return;
        }

        transform.position += direction * (speed * Time.deltaTime);;
    }
    
    private void HandleImpact(Collider myCollider, Vector3 hitPoint)
    {
        PlayerController player = myCollider.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            player.TakeDamage(damage);

            if (knockbackForce > 0f && player.TryGetComponent(out Rigidbody rb))
                rb.AddForce(direction * knockbackForce, ForceMode.Impulse);
        }
        else if (knockbackForce > 0f && myCollider.attachedRigidbody != null &&
                 !myCollider.attachedRigidbody.isKinematic)
        {
            myCollider.attachedRigidbody.AddForceAtPosition(direction * knockbackForce, hitPoint, ForceMode.Impulse);
        }

        enabled = false;
        transform.position = hitPoint;

        foreach (Renderer myRenderer in GetComponentsInChildren<Renderer>())
            myRenderer.enabled = false;

        audioSource.PlayOneShot(impactSound, 0.9f);
        Destroy(gameObject, impactSound.length);
    }
}