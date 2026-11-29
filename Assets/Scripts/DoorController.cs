using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class DoorController : MonoBehaviour
{
    [SerializeField] Transform doorPivot;
    [SerializeField] Collider doorCollider;
    [SerializeField] float openAngle = 95f;
    [SerializeField] float openDuration = 1.5f;
    [SerializeField] Vector3 openAxis = Vector3.up;
    [SerializeField] AudioClip openClip;
    [SerializeField] WinManager winManager;

    XRSimpleInteractable interactable;
    ExitZone exitZone;
    Collider doorwayBlocker;
    bool unlocked;

    public bool IsUnlocked => unlocked;
    public static bool IsAnyDoorUnlocked
    {
        get
        {
            foreach (var door in FindObjectsByType<DoorController>(FindObjectsInactive.Exclude))
            {
                if (door != null && door.unlocked)
                    return true;
            }

            return false;
        }
    }

    public void Configure(Transform pivot, Collider collider, WinManager win)
    {
        doorPivot = pivot;
        doorCollider = collider;
        winManager = win;
        EnsureThickDoorCollider();
        doorwayBlocker = EnsureDoorwayBlocker();
        interactable = EnsureInteractable();
        exitZone = EnsureExitZone();
        if (exitZone != null)
            exitZone.SetWinManager(winManager);
    }

    void Awake()
    {
        if (doorPivot == null && transform.parent != null)
        {
            var root = transform.parent.parent != null ? transform.parent.parent : transform.parent;
            doorPivot = root.Find("DoorPivot");
        }

        if (doorCollider == null)
            doorCollider = GetComponent<Collider>();

        if (doorCollider != null)
            doorCollider.isTrigger = false;

        EnsureThickDoorCollider();
        doorwayBlocker = EnsureDoorwayBlocker();
        interactable = EnsureInteractable();
        exitZone = EnsureExitZone();
    }

    void Start()
    {
        if (exitZone != null)
            exitZone.SetWinManager(winManager);
    }

    void OnEnable()
    {
        if (interactable != null)
            interactable.selectEntered.AddListener(OnDoorSelected);
    }

    void OnDisable()
    {
        if (interactable != null)
            interactable.selectEntered.RemoveListener(OnDoorSelected);
    }

    void OnDoorSelected(SelectEnterEventArgs args)
    {
        if (unlocked || !KeyInventory.HasKey)
            return;

        KeyInventory.ConsumeKey();
        Unlock();
    }

    public void Unlock()
    {
        if (unlocked)
            return;

        unlocked = true;

        if (openClip != null)
            AudioSource.PlayClipAtPoint(openClip, transform.position);
        else
            GameAudio.PlayDoorUnlock(transform.position);

        if (doorCollider != null)
            doorCollider.enabled = false;

        if (doorwayBlocker != null)
            doorwayBlocker.enabled = false;

        if (interactable != null)
            interactable.enabled = false;

        if (doorPivot != null)
            StartCoroutine(RotateDoor());
    }

    IEnumerator RotateDoor()
    {
        Quaternion start = doorPivot.localRotation;
        Quaternion end = start * Quaternion.AngleAxis(-Mathf.Abs(openAngle), openAxis);
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, openDuration);
            doorPivot.localRotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        doorPivot.localRotation = end;
    }

    void EnsureThickDoorCollider()
    {
        if (doorCollider is BoxCollider box)
        {
            // Local size on a scaled cube: keep coverage, thicken depth so you cannot slip through.
            box.size = new Vector3(1f, 1f, 1.8f);
            box.center = Vector3.zero;
            box.isTrigger = false;
            box.enabled = true;
        }
    }

    Collider EnsureDoorwayBlocker()
    {
        Transform root = doorPivot != null ? doorPivot.parent : transform.parent;
        if (root == null)
            return null;

        var existing = root.Find("DoorwayBlocker");
        if (existing != null)
            return existing.GetComponent<Collider>();

        var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blocker.name = "DoorwayBlocker";
        Object.Destroy(blocker.GetComponent<MeshRenderer>());
        blocker.transform.SetParent(root, false);
        blocker.transform.localPosition = new Vector3(0f, 1.2f, 0f);
        blocker.transform.localScale = new Vector3(1.35f, 2.5f, 0.35f);
        var col = blocker.GetComponent<BoxCollider>();
        col.isTrigger = false;
        return col;
    }

    XRSimpleInteractable EnsureInteractable()
    {
        var existing = GetComponent<XRSimpleInteractable>();
        if (existing != null)
            return existing;

        var created = gameObject.AddComponent<XRSimpleInteractable>();
        created.colliders.Clear();
        if (doorCollider != null)
            created.colliders.Add(doorCollider);
        return created;
    }

    ExitZone EnsureExitZone()
    {
        Transform root = doorPivot != null ? doorPivot.parent : transform.parent;
        if (root == null)
            return null;

        var existing = root.Find("ExitZone");
        if (existing != null)
            return existing.GetComponent<ExitZone>();

        var exitZoneGo = new GameObject("ExitZone");
        exitZoneGo.transform.SetParent(root, false);
        exitZoneGo.transform.localPosition = new Vector3(0f, 1.15f, -1.9f);

        var col = exitZoneGo.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(2.4f, 2.6f, 2f);

        var zone = exitZoneGo.AddComponent<ExitZone>();
        zone.SetWinManager(winManager);
        return zone;
    }
}
