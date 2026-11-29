using UnityEngine;
using UnityEngine.Events;

public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance { get; private set; }

    [SerializeField] int coinsNeeded = 5;
    public UnityEvent onAllCoinsCollected = new UnityEvent();

    public int CoinsNeeded => coinsNeeded;
    public int CurrentCoins { get; private set; }
    public bool AllCollected => CurrentCoins >= coinsNeeded;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void AddCoin(int amount = 1)
    {
        if (AllCollected)
            return;

        CurrentCoins = Mathf.Min(CurrentCoins + amount, coinsNeeded);
        Debug.Log($"Érmék: {CurrentCoins}/{coinsNeeded}");

        if (AllCollected)
            onAllCoinsCollected?.Invoke();
    }
}
