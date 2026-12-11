using UnityEngine;

[CreateAssetMenu(fileName = "CustomPhysicsMaterialProperties", menuName = "Scriptable Objects/Physics/CustomPhysicsMaterialProperties")]
public class CustomPhysicsMaterialProperties : ScriptableObject
{
    [SerializeField]
    private PhysicsMaterial2D _physicsMaterial;

    [SerializeField]
    private float _speedTrackingRate = 1.0f;

    [SerializeField]
    private float _staticFriction = 1.0f;

    public float Friction => _physicsMaterial?.friction ?? 0f;
    public float Bounciness => _physicsMaterial?.bounciness ?? 0f;
    public float SpeedTrackingRate => _speedTrackingRate;
    public float StaticFriction => _staticFriction;
}
