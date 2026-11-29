using UnityEngine;

/// <summary>
/// Device Simulator walks by moving the HMD pose directly, so wall colliders alone do nothing.
/// This clamps the camera back into the sealed room by shifting the XR Origin each frame.
/// </summary>
public class PlayerCollisionEnforcer : MonoBehaviour
{
    [SerializeField] float roomMinX = -7.05f;
    [SerializeField] float roomMaxX = 7.05f;
    // Stop a bit before the door surface so the camera cannot clip into the door mesh.
    [SerializeField] float roomMinZ = -6.85f;
    [SerializeField] float roomMaxZ = 7.05f;
    [SerializeField] float minEyeY = 0.35f;
    [SerializeField] float maxEyeY = 2.55f;
    [SerializeField] float doorGapMinX = RoomSeal.DoorMinX + 0.05f;
    [SerializeField] float doorGapMaxX = RoomSeal.DoorMaxX - 0.05f;

    Transform xrOrigin;
    Camera playerCamera;

    void LateUpdate()
    {
        if (!EnsureRefs())
            return;

        var camPos = playerCamera.transform.position;
        var corrected = camPos;
        var doorOpen = DoorController.IsAnyDoorUnlocked;
        var inDoorGap = camPos.x > doorGapMinX && camPos.x < doorGapMaxX;
        var outsideThroughDoor = doorOpen && inDoorGap && camPos.z < -7.35f;

        if (outsideThroughDoor)
        {
            // Outside forest: keep grounded-ish eye height, free horizontal movement.
            corrected.y = Mathf.Clamp(camPos.y, minEyeY, 4f);
        }
        else
        {
            var minZ = roomMinZ;
            if (doorOpen && inDoorGap)
                minZ = -40f;

            corrected.x = Mathf.Clamp(camPos.x, roomMinX, roomMaxX);
            corrected.z = Mathf.Clamp(camPos.z, minZ, roomMaxZ);
            corrected.y = Mathf.Clamp(camPos.y, minEyeY, maxEyeY);
        }

        var delta = corrected - camPos;
        if (delta.sqrMagnitude > 0.0000001f)
            xrOrigin.position += delta;
    }

    bool EnsureRefs()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        if (xrOrigin == null)
        {
            var origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (origin != null)
                xrOrigin = origin.transform;
        }

        return playerCamera != null && xrOrigin != null;
    }
}
