using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRGrabInteractable))]
public class CoinPickup : MonoBehaviour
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
        grab.selectEntered.AddListener(OnSelected);
    }

    void OnDisable()
    {
        grab.selectEntered.RemoveListener(OnSelected);
    }

    void OnSelected(SelectEnterEventArgs args)
    {
        if (collected)
            return;

        collected = true;

        if (CoinManager.Instance != null)
            CoinManager.Instance.AddCoin();

        if (pickupClip != null)
            AudioSource.PlayClipAtPoint(pickupClip, transform.position);
        else
            GameAudio.PlayCoinJingle(transform.position);

        grab.enabled = false;
        Destroy(gameObject, destroyDelay);
    }
}
