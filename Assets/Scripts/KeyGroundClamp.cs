using UnityEngine;

/// <summary>
/// Prevents the oversized key rigidbody from tunneling through the floor.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class KeyGroundClamp : MonoBehaviour
{
    [SerializeField] float minY = 0.08f;
    [SerializeField] float settleY = 0.12f;

    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        var pos = transform.position;
        if (pos.y >= minY)
            return;

        pos.y = settleY;
        transform.position = pos;

        if (rb == null)
            return;

        var velocity = rb.linearVelocity;
        if (velocity.y < 0f)
            velocity.y = Mathf.Abs(velocity.y) * 0.25f;

        velocity.x *= 0.7f;
        velocity.z *= 0.7f;
        rb.linearVelocity = velocity;
        rb.angularVelocity *= 0.7f;
    }
}
