using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ColliderMaterialSwitcher : MonoBehaviour
{
    [SerializeField]
    private List<PhysicsMaterial2D> _materials;

    private Collider2D _collider;
    private int _currentIndex = -1;

    private void Awake()
    {
        _collider = GetComponent<Collider2D>();
        foreach (var material in _materials)
        {
            if (material == null)
            {
                Debug.LogError(
                    "PhysicsMaterial2Dが未設定です。_materials に有効なPhysicsMaterial2Dを設定してください。",
                    this
                );
            }
        }
        SetMaterial(0);
    }

    public void SetMaterial(int index)
    {
        if (index == _currentIndex)
            return;

        if (index < 0 || index >= _materials.Count)
        {
            Debug.LogWarning("index が指定可能範囲外です", this);
            return;
        }

        _currentIndex = index;
        _collider.sharedMaterial = _materials[index];
    }
}
