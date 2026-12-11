using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SurfaceMaterialDatabase", menuName = "Scriptable Objects/Physics/SurfaceMaterialDatabase")]
public class SurfaceMaterialDatabase : ScriptableObject
{
    [SerializeField]
    private SurfaceMaterial2D[] materials;

    [SerializeField]
    private SurfaceMaterial2D defaultMaterial;

    private Dictionary<PhysicsMaterial2D, SurfaceMaterial2D> _lookup;

    private void OnEnable()
    {
        _lookup = null;
    }

    private void OnValidate()
    {
        _lookup = null;
    }

    private void _BuildLookup()
    {
        _lookup = new();

        foreach (var material in materials)
        {
            if (material == null ||
                material.PhysicsMaterial == null)
                continue;

            if (!_lookup.TryAdd(material.PhysicsMaterial, material))
            {
                Debug.LogWarning(
                    $"Duplicate surface material: {material.name}",
                    this);
            }
        }
    }

    public SurfaceMaterial2D Get(PhysicsMaterial2D material)
    {
        if (_lookup == null)
            _BuildLookup();

        if (material != null &&
            _lookup.TryGetValue(material, out var surface))
        {
            return surface;
        }

        return defaultMaterial;
    }
}