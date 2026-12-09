using UnityEngine;

[CreateAssetMenu(fileName = "PlayerSO", menuName = "FPS/Player Stats")]
public class PlayerSO : ScriptableObject
{
    [Header("Health")]
    public float maxHealth = 100f;

    [Header("Movement")]
    public float walkSpeed = 4.5f;
    public float runSpeed = 7.5f;
    public float jumpHeight = 1.25f;
    public float gravity = -9.81f;
    public float groundDistance = 0.28f;
    public float maxSlopeAngle = 48f;
    public Vector2 cameraSensitivity = new Vector2(0.2f, 0.2f);

    [Header("Audio")]
    public float walkStepInterval = 0.55f;
    public float runStepInterval = 0.32f;
    public AudioClip breathing;
    public AudioClip hurt;
    public AudioClip death;
    public AudioClip jump;
    public AudioClip land;
    public AudioClip[] footsteps;
}