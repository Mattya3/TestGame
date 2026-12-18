using UnityEngine;

[CreateAssetMenu(fileName = "Data", menuName = "ScriptableObjects/CreatePlayerActionConfiguration")]
public class PlayerActionConfiguration : ScriptableObject
{
    [SerializeField, Range(0f, 20f)]
    public float _moveSpeed;

    [SerializeField, Range(0f, 40f)]
    public float _jumpInitialVelocity;

    [SerializeField, Range(0f, 1f)]
    public float _airControlFactor;

    [SerializeField, Range(0f, 1f)]
    public float _jumpVelocityDampingFactor;

    [SerializeField, Min(1f)]
    public float _pushForceStrength = 4f;

    [SerializeField, Range(0f, 1f)]
    public float _pushVelocityScale = 0.5f;

    [SerializeField, Range(0f, 1f)]
    public float _pilingSnapStrength = 0.5f;

    [SerializeField, Min(0f)]
    public float _pilingSnapResetDistance = 0.05f;

    [SerializeField, Min(0f)]
    public float _pilingSnapEnableDelayTime = 0.1f;
}
