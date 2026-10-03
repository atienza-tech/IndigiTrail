/// <summary>
/// Optional extension for interactables that require holding the interaction key.
/// PlayerInteractor falls back to normal press-E behavior for every IInteractable
/// that does not implement this interface.
/// </summary>
public interface IHoldInteractable
{
    bool RequiresHoldInteraction { get; }
    float HoldDuration { get; }
}
