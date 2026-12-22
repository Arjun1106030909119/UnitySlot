namespace UnitySlot.Core
{
    /// <summary>
    /// High-level states of the slot machine game loop.
    /// </summary>
    public enum GameState
    {
        Idle,
        Spinning,
        Evaluating,
        PopupOpen
    }
}
