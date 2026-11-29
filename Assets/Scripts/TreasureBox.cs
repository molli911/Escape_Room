using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class TreasureBox : MonoBehaviour
{
    [SerializeField] Transform lid;
    [SerializeField] GameObject keyObject;
    [SerializeField] float openAngle = -110f;
    [SerializeField] float openDuration = 1.2f;
    [SerializeField] AudioClip openClip;
    [SerializeField] Vector3 lidOpenAxis = Vector3.right;
    [SerializeField] float keyPopForce = 2.2f;
    [SerializeField] float keySpinForce = 2.5f;

    bool opened;

    void Start()
    {
        if (keyObject != null)
        {
            if (keyObject.GetComponent<KeyPickup>() == null)
                keyObject.AddComponent<KeyPickup>();

            EnsureKeyCollider(keyObject);
            keyObject.SetActive(false);

            var grab = keyObject.GetComponent<XRGrabInteractable>();
            if (grab != null)
                grab.enabled = false;
        }
    }

    public void Open()
    {
        if (opened)
            return;

        opened = true;

        if (openClip != null)
            AudioSource.PlayClipAtPoint(openClip, transform.position);

        if (lid != null)
            StartCoroutine(RotateLid());
        else
            StartCoroutine(RevealKeyRoutine());
    }

    IEnumerator RotateLid()
    {
        Quaternion start = lid.localRotation;
        Quaternion end = start * Quaternion.AngleAxis(openAngle, lidOpenAxis);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, openDuration);
            lid.localRotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        lid.localRotation = end;
        yield return RevealKeyRoutine();
    }

    IEnumerator RevealKeyRoutine()
    {
        if (keyObject == null)
            yield break;

        // Pop toward the room center so it is clearly collectible in front of the chest.
        var spawnPos = transform.position + Vector3.up * 0.75f + Vector3.back * 0.35f;
        keyObject.transform.SetParent(null, true);
        keyObject.transform.SetPositionAndRotation(spawnPos, Quaternion.Euler(10f, 90f, 20f));
        keyObject.transform.localScale = new Vector3(18f, 18f, 18f);
        keyObject.SetActive(true);

        EnsureKeyCollider(keyObject);
        if (keyObject.GetComponent<KeyGroundClamp>() == null)
            keyObject.AddComponent<KeyGroundClamp>();

        var grab = keyObject.GetComponent<XRGrabInteractable>();
        if (grab != null)
            grab.enabled = false;

        var rb = keyObject.GetComponent<Rigidbody>();
        if (rb == null)
            rb = keyObject.AddComponent<Rigidbody>();

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.mass = 0.45f;
        rb.linearDamping = 0.35f;
        rb.angularDamping = 0.55f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Wait one physics step so non-kinematic state is applied before impulse.
        yield return new WaitForFixedUpdate();

        rb.AddForce(Vector3.up * keyPopForce + Vector3.back * 0.7f, ForceMode.VelocityChange);
        rb.AddTorque(new Vector3(1.2f, 0.35f, 0.6f) * keySpinForce, ForceMode.VelocityChange);

        if (lid != null)
        {
            var lidCol = lid.GetComponent<Collider>();
            if (lidCol != null)
                lidCol.enabled = false;
        }

        // Let it bounce a moment, then make it grabbable.
        yield return new WaitForSeconds(0.35f);
        if (grab != null)
            grab.enabled = true;
    }

    static void EnsureKeyCollider(GameObject key)
    {
        // Dynamic rigidbodies cannot use non-convex mesh colliders, which is a common
        // reason the Blender key falls through the floor.
        foreach (var col in key.GetComponentsInChildren<Collider>(true))
        {
            if (col is MeshCollider mesh)
            {
                if (!mesh.convex)
                    mesh.convex = true;
                // Prefer a stable box collider for bounce reliability.
                mesh.enabled = false;
            }
        }

        var box = key.GetComponent<BoxCollider>();
        if (box == null)
            box = key.AddComponent<BoxCollider>();

        // Local size; with scale ~18 this becomes a usable world collider.
        box.enabled = true;
        box.size = new Vector3(0.05f, 0.02f, 0.012f);
        box.center = Vector3.zero;
    }
}
