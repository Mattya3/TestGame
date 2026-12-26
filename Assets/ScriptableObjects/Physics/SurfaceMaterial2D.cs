using UnityEngine;

[CreateAssetMenu(
    fileName = "SurfaceMaterial2D",
    menuName = "Scriptable Objects/Physics/SurfaceMaterial2D"
)]
public class SurfaceMaterial2D : ScriptableObject
{
    [SerializeField]
    private PhysicsMaterial2D _physicsMaterial;

    public PhysicsMaterial2D PhysicsMaterial => _physicsMaterial;
}
