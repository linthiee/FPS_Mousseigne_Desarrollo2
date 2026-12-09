using UnityEngine;

public class Pickup : MonoBehaviour
{
    [SerializeField] private PickupSO stats;

    private Vector3 startPosition;
    private bool collected;

    private void Awake()
    {
        startPosition = transform.position;
        SphereCollider sphereCollider = GetComponent<SphereCollider>();
        sphereCollider.isTrigger = true;
    }

    private void Update()
    {
        float bob = Mathf.Sin(Time.time * stats.bobFrequency) * stats.bobAmplitude;
        transform.position = startPosition + Vector3.up * bob;
        transform.Rotate(Vector3.up, stats.rotateSpeed * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (collected)
            return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (!other.CompareTag("Player"))
            return;

        bool consumed = false;
        if (stats.pickupType == PickupType.Health)
        {
            consumed = player.Heal(stats.amount);
        }
        else if (stats.pickupType == PickupType.Ammo)
        {
            WeaponController weapon = player.GetComponentInChildren<WeaponController>();
            {
                consumed = weapon.AddAmmo(Mathf.RoundToInt(stats.amount));
            }
        }

        if (!consumed)
            return;

        collected = true;
        player.PlayVFX(stats.pickupSound);
        Destroy(gameObject);
    }
}