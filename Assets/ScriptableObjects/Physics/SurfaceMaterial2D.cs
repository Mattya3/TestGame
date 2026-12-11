using UnityEngine;

[CreateAssetMenu(
    fileName = "SurfaceMaterial2D",
    menuName = "Scriptable Objects/Physics/SurfaceMaterial2D"
)]
public class SurfaceMaterial2D : ScriptableObject
{
    [SerializeField]
    private PhysicsMaterial2D _physicsMaterial;

    [SerializeField, Range(0f, 1f)]
    private float _velocityResponse = 1.0f;

    [SerializeField]
    private float _staticFriction = 1.0f;

    public PhysicsMaterial2D PhysicsMaterial => _physicsMaterial;
    public float Friction => _physicsMaterial?.friction ?? 0f;
    public float Bounciness => _physicsMaterial?.bounciness ?? 0f;
    public float VelocityResponse => _velocityResponse;
    public float StaticFriction => _staticFriction;
}
