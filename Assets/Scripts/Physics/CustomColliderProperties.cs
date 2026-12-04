using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class CustomColliderProperties : MonoBehaviour
{
    [SerializeField]
    private float _friction = 0.5f;

    public float Friction => _friction;
}
