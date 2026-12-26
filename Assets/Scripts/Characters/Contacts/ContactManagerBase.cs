using System.Collections.Generic;
using UnityEngine;

public abstract class ContactManagerBase : MonoBehaviour
{
    private static readonly float MOVE_MARGIN = 1e-1f;

    [SerializeField]
    private Rigidbody2D _rigidBody;

    private readonly List<ContactPoint2D> _contactPoints = new();

    protected Rigidbody2D Rigidbody => _rigidBody;
    protected List<ContactPoint2D> ContactPoints => _contactPoints;

    protected bool InitializeContactComponents(
        ref Collider2D contactCollider,
        string colliderName,
        string detectorName
    )
    {
        if (contactCollider == null)
        {
            contactCollider = GetComponentInChildren<Collider2D>();
            if (contactCollider == null)
            {
                Debug.LogError(
                    $"{colliderName} Collider2D component not found on {detectorName} GameObject or its children."
                );
                enabled = false;
                return false;
            }
        }
        if (_rigidBody == null)
        {
            _rigidBody = GetComponent<Rigidbody2D>();
            if (_rigidBody == null)
            {
                Debug.LogError($"Rigidbody2D component not found on {detectorName} GameObject.");
                enabled = false;
                return false;
            }
        }

        return true;
    }

    protected bool IsMovingApart(ContactPoint2D contact)
    {
        var thisVelocity = _rigidBody.linearVelocity;
        var otherVelocity =
            contact.rigidbody != null
                ? contact.rigidbody.GetPointVelocity(contact.point)
                : Vector2.zero;
        Vector2 relativeVelocity = thisVelocity - otherVelocity;
        float relativeVelocityAlongNormal = Vector2.Dot(relativeVelocity, contact.normal);
        return relativeVelocityAlongNormal > MOVE_MARGIN;
    }

    protected static bool IsInLayerMask(Collider2D collider, int layerMask)
    {
        return (layerMask & (1 << collider.gameObject.layer)) != 0;
    }

    protected Vector2 DownDirection()
    {
        return (Physics2D.gravity * _rigidBody.gravityScale).normalized;
    }

    protected Vector2 UpDirection()
    {
        return -DownDirection();
    }

    protected Vector2 RightDirection()
    {
        return new Vector2(1f, 0f);
    }

    protected Vector2 LeftDirection()
    {
        return new Vector2(-1f, 0f);
    }
}
