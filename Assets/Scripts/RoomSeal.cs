using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

/// <summary>
/// Builds solid room colliders and installs a camera-space collision enforcer.
/// Needed because XR Device Simulator walks by moving the HMD pose, not CharacterController.
/// </summary>
public class RoomSeal : MonoBehaviour
{
    // Realistic ~1m door clear opening centered at x = -1.5
    public const float DoorCenterX = -1.5f;
    public const float DoorClearWidth = 1.0f;
    public const float DoorMinX = DoorCenterX - DoorClearWidth * 0.5f; // -2.0
    public const float DoorMaxX = DoorCenterX + DoorClearWidth * 0.5f; // -1.0

    [SerializeField] float roomHeight = 3f;

    void Start()
    {
        EnsureCollisionShell();
        EnsureDoorIsSolidAndInteractive();
        ReinforceNamedWalls();
        DisableFlyMovement();
        EnlargeCharacterController();
        EnsureCollisionEnforcer();

        if (FindAnyObjectByType<RoomLighting>() == null)
            gameObject.AddComponent<RoomLighting>();
    }

    void EnsureCollisionShell()
    {
        var existing = GameObject.Find("RoomCollisionShell");
        if (existing != null)
            Destroy(existing);

        var root = new GameObject("RoomCollisionShell");

        // Thick floor with top surface at y=0 so rigidbodies (key) can rest on it.
        CreateShellBox(root.transform, "Shell_Floor", new Vector3(0f, -0.25f, 0f), new Vector3(16f, 0.5f, 16f), false);
        CreateShellBox(root.transform, "Shell_Ceiling", new Vector3(0f, roomHeight + 0.15f, 0f), new Vector3(16f, 0.3f, 16f), true);
        CreateShellBox(root.transform, "Shell_Back", new Vector3(0f, 1.5f, 7.5f), new Vector3(15.5f, 3.2f, 0.6f), false);
        CreateShellBox(root.transform, "Shell_Left", new Vector3(-7.5f, 1.5f, 0f), new Vector3(0.6f, 3.2f, 15.5f), false);
        CreateShellBox(root.transform, "Shell_Right", new Vector3(7.5f, 1.5f, 0f), new Vector3(0.6f, 3.2f, 15.5f), false);

        // Walls stop exactly at the door frame edges.
        var leftWidth = DoorMinX - (-8f);
        var leftCenterX = (-8f + DoorMinX) * 0.5f;
        var rightWidth = 8f - DoorMaxX;
        var rightCenterX = (DoorMaxX + 8f) * 0.5f;

        CreateShellBox(root.transform, "Shell_FrontLeft", new Vector3(leftCenterX, 1.5f, -7.5f), new Vector3(leftWidth, 3.2f, 0.7f), false);
        CreateShellBox(root.transform, "Shell_FrontRight", new Vector3(rightCenterX, 1.5f, -7.5f), new Vector3(rightWidth, 3.2f, 0.7f), false);
        CreateShellBox(root.transform, "Shell_FrontTop", new Vector3(DoorCenterX, 2.75f, -7.5f), new Vector3(DoorClearWidth + 0.08f, 0.7f, 0.7f), false);

        if (GameObject.Find("RoomCeiling") == null)
        {
            var ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.name = "RoomCeiling";
            ceiling.transform.position = new Vector3(0f, roomHeight, 0f);
            ceiling.transform.localScale = new Vector3(15.2f, 0.2f, 15.2f);
            SetColor(ceiling, new Color(0.75f, 0.78f, 0.72f));
        }
    }

    void EnsureDoorIsSolidAndInteractive()
    {
        var doorRoot = GameObject.Find("EscapeDoor");
        if (doorRoot == null)
            return;

        doorRoot.transform.position = new Vector3(DoorCenterX, 0f, -7.25f);

        var pivot = doorRoot.transform.Find("DoorPivot");
        if (pivot != null)
            pivot.localPosition = new Vector3(-DoorClearWidth * 0.5f, 0f, 0f);

        Transform leaf = null;
        foreach (var t in doorRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "DoorLeaf")
            {
                leaf = t;
                break;
            }
        }

        if (leaf == null)
            return;

        // Door fills the frame; tiny overlap into walls for a sealed look.
        leaf.localScale = new Vector3(DoorClearWidth + 0.06f, 2.45f, 0.45f);
        leaf.localPosition = new Vector3(DoorClearWidth * 0.5f, 1.2f, 0.04f);

        var leafCollider = leaf.GetComponent<BoxCollider>();
        if (leafCollider == null)
            leafCollider = leaf.gameObject.AddComponent<BoxCollider>();
        leafCollider.isTrigger = false;
        leafCollider.enabled = true;
        leafCollider.size = Vector3.one;

        CloseDoorWallGap();

        var blockerTransform = doorRoot.transform.Find("DoorwayBlocker");
        if (blockerTransform == null)
        {
            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.name = "DoorwayBlocker";
            Object.Destroy(blocker.GetComponent<MeshRenderer>());
            blocker.transform.SetParent(doorRoot.transform, false);
            blockerTransform = blocker.transform;
        }

        blockerTransform.localPosition = new Vector3(0f, 1.2f, 0.04f);
        blockerTransform.localScale = new Vector3(DoorClearWidth + 0.08f, 2.55f, 0.5f);
        var blockerCol = blockerTransform.GetComponent<Collider>();
        if (blockerCol != null)
        {
            blockerCol.isTrigger = false;
            blockerCol.enabled = true;
        }

        var win = FindAnyObjectByType<WinManager>();
        var oldControllers = doorRoot.GetComponentsInChildren<DoorController>(true);
        var leafDoor = leaf.GetComponent<DoorController>();
        if (leafDoor == null)
            leafDoor = leaf.gameObject.AddComponent<DoorController>();

        leafDoor.Configure(pivot, leafCollider, win);

        foreach (var old in oldControllers)
        {
            if (old != null && old != leafDoor)
                Destroy(old);
        }

        var keyTrigger = doorRoot.transform.Find("KeyTrigger");
        if (keyTrigger != null)
            keyTrigger.gameObject.SetActive(false);
    }

    void CloseDoorWallGap()
    {
        // Visual walls meet the door frame with a couple centimeters of overlap.
        var left = GameObject.Find("Elulso_fal_bal");
        if (left != null)
        {
            var leftEdge = -8f;
            var rightEdge = DoorMinX + 0.04f;
            left.transform.position = new Vector3((leftEdge + rightEdge) * 0.5f, 1.5f, -7.5f);
            left.transform.localScale = new Vector3(rightEdge - leftEdge, 3f, 0.5f);
        }

        var right = GameObject.Find("Elulso_fal_jobb");
        if (right != null)
        {
            var leftEdge = DoorMaxX - 0.04f;
            var rightEdge = 8f;
            right.transform.position = new Vector3((leftEdge + rightEdge) * 0.5f, 1.5f, -7.5f);
            right.transform.localScale = new Vector3(rightEdge - leftEdge, 3f, 0.5f);
        }

        var top = GameObject.Find("Elulso_fal_felso");
        if (top != null)
        {
            top.transform.position = new Vector3(DoorCenterX, 2.72f, -7.5f);
            top.transform.localScale = new Vector3(DoorClearWidth + 0.12f, 0.65f, 0.5f);
        }
    }

    void ReinforceNamedWalls()
    {
        string[] names =
        {
            "Hatso_fal",
            "Bal_oldali_fal",
            "Jobb_oldali_fal",
            "Elulso_fal_bal",
            "Elulso_fal_jobb",
            "Elulso_fal_felso",
            "DoorLeaf",
            "DoorwayBlocker",
            "Plane"
        };

        foreach (var name in names)
        {
            var go = GameObject.Find(name);
            if (go == null)
                continue;

            var col = go.GetComponent<Collider>();
            if (col == null)
                col = go.AddComponent<BoxCollider>();

            col.isTrigger = false;
            col.enabled = true;
        }
    }

    void DisableFlyMovement()
    {
        foreach (var move in FindObjectsByType<DynamicMoveProvider>())
            move.enableFly = false;
    }

    void EnlargeCharacterController()
    {
        var origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (origin == null)
            return;

        var cc = origin.GetComponent<CharacterController>();
        if (cc == null)
            return;

        cc.radius = Mathf.Max(cc.radius, 0.28f);
        cc.skinWidth = 0.08f;
        cc.enabled = true;
    }

    void EnsureCollisionEnforcer()
    {
        if (FindAnyObjectByType<PlayerCollisionEnforcer>() == null)
            gameObject.AddComponent<PlayerCollisionEnforcer>();

        if (FindAnyObjectByType<GameCursorLock>() == null)
            gameObject.AddComponent<GameCursorLock>();
    }

    static void CreateShellBox(Transform parent, string name, Vector3 position, Vector3 scale, bool visible)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.position = position;
        box.transform.localScale = scale;

        var col = box.GetComponent<Collider>();
        col.isTrigger = false;

        var renderer = box.GetComponent<Renderer>();
        if (!visible && renderer != null)
            renderer.enabled = false;
        else if (visible)
            SetColor(box, new Color(0.75f, 0.78f, 0.72f));
    }

    static void SetColor(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();
        if (renderer == null)
            return;

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        renderer.sharedMaterial = new Material(shader) { color = color };
    }
}
