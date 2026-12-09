using UnityEngine;

[CreateAssetMenu(fileName = "WeaponSO", menuName = "FPS/Weapon Stats")]
public class WeaponSO : ScriptableObject
{
    [Header("Ammunition")]
    public int maxMagazineAmmo = 17;
    public int startingReserveAmmo = 68;
    public int maxReserveAmmo = 136;

    [Header("Combat")]
    public float fireRate = 5f;
    public float reloadDuration = 1.45f;
    public float damage = 25f;
    public float maxRange = 250f;
    public float impactForce = 10f;

    [Header("Audio")]
    public AudioClip gunshot;
    public AudioClip reload;
    public AudioClip emptyMag;
    public AudioClip bulletImpact;
}