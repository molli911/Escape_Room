using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ExitZone : MonoBehaviour
{
    [SerializeField] WinManager winManager;

    public void SetWinManager(WinManager manager)
    {
        winManager = manager;
    }

    void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
            return;

        winManager?.ShowWin();
    }

    bool IsPlayer(Collider other)
    {
        if (other.GetComponentInParent<Camera>() != null)
            return true;

        if (other.GetComponentInParent<CharacterController>() != null)
            return true;

        return other.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>() != null;
    }
}
