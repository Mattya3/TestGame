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
}
