using UnityEngine;

/// <summary>
/// Locks and centers the cursor while playing so Device Simulator look stays stable.
/// Esc unlocks; clicking the Game view locks again.
/// </summary>
public class GameCursorLock : MonoBehaviour
{
    void OnEnable()
    {
        LockCursor();
    }

    void OnDisable()
    {
        UnlockCursor();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UnlockCursor();
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            LockCursor();
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            LockCursor();
        else
            UnlockCursor();
    }

    static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    static void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
