using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CoinUI : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI label;

    void Start()
    {
        var canvas = GetComponent<Canvas>();
        if (canvas != null)
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        if (label == null)
            return;

        label.alignment = TextAlignmentOptions.BottomRight;
        label.fontSize = 42;
        label.color = new Color(1f, 0.96f, 0.75f);

        var rect = label.rectTransform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.sizeDelta = new Vector2(420f, 90f);
        rect.anchoredPosition = new Vector2(-36f, 28f);
    }

    void Update()
    {
        if (label == null || CoinManager.Instance == null)
            return;

        label.text = $"Coins: {CoinManager.Instance.CurrentCoins}/{CoinManager.Instance.CoinsNeeded}";
    }
}
