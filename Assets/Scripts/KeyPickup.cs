using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public class KeyPickup : MonoBehaviour
{
    [SerializeField] AudioClip pickupClip;
    [SerializeField] float destroyDelay = 0.05f;

    XRGrabInteractable grab;
    bool collected;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
    }

    void OnEnable()
    {
        if (grab != null)
            grab.selectEntered.AddListener(OnSelected);
    }

    void OnDisable()
    {
        if (grab != null)
            grab.selectEntered.RemoveListener(OnSelected);
    }

    void OnSelected(SelectEnterEventArgs args)
    {
        if (collected)
            return;

        collected = true;
        KeyInventory.CollectKey();

        if (pickupClip != null)
            AudioSource.PlayClipAtPoint(pickupClip, transform.position);

        if (grab != null)
            grab.enabled = false;

        Destroy(gameObject, destroyDelay);
    }
}
