using TMPro;
using UnityEngine;

public class KeyUI : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI label;

    public void SetLabel(TextMeshProUGUI uiLabel)
    {
        label = uiLabel;
    }

    void Start()
    {
        var canvas = GetComponent<Canvas>();
        if (canvas != null)
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        if (label == null)
            return;

        label.alignment = TextAlignmentOptions.BottomLeft;
        label.fontSize = 42;
        label.color = new Color(0.85f, 0.95f, 1f);

        var rect = label.rectTransform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.sizeDelta = new Vector2(420f, 90f);
        rect.anchoredPosition = new Vector2(36f, 28f);
    }

    void Update()
    {
        if (label == null)
            return;

        label.text = $"Key: {KeyInventory.CurrentKeys}/{KeyInventory.KeysNeeded}";
    }
}
