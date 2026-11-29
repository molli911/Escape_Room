public static class KeyInventory
{
    public static bool HasKey { get; private set; }
    public static int CurrentKeys => HasKey ? 1 : 0;
    public const int KeysNeeded = 1;

    public static void CollectKey()
    {
        HasKey = true;
    }

    public static void ConsumeKey()
    {
        HasKey = false;
    }

    public static void ResetState()
    {
        HasKey = false;
    }
}
