using UnityEngine;

public enum PickupType
{
    Health,
    Ammo
}

[CreateAssetMenu(fileName = "PickupSO", menuName = "FPS/Pickup Stats")]
public class PickupSO : ScriptableObject
{
    [Header("Pickup")]
    public PickupType pickupType;
    public float amount = 35f;

    [Header("Motion")]
    public float bobAmplitude = 0.15f;
    public float bobFrequency = 2f;
    public float rotateSpeed = 60f;

    [Header("Audio")]
    public AudioClip pickupSound;
}