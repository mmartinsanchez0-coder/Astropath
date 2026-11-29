using UnityEngine;
using UnityEngine.InputSystem;


public class ShipMovementInput: MonoBehaviour
{
    [SerializeField] ShipInputManager.InputType _inputType = ShipInputManager.InputType.HumanDesktop;

    [Header("Input Actions")]
    [SerializeField] InputActionReference thrustAction;

    public IMovementControls MovementControls { get; private set; }

    /// <summary>
    /// Enables the configured thrust input action.
    /// </summary>
    void OnEnable()
    {
        if (thrustAction != null && thrustAction.action != null)
        {
            thrustAction.action.Enable();
        }
    }

    /// <summary>
    /// Disables the configured thrust input action.
    /// </summary>
    void OnDisable()
    {
        if (thrustAction != null && thrustAction.action != null)
        {
            thrustAction.action.Disable();
        }
    }
    /// <summary>
    /// Selects the platform's movement controls and binds the thrust action for desktop input.
    /// </summary>
    void Start()
    {
        ShipInputManager.InputType inputType = _inputType;
        if (Application.platform == RuntimePlatform.Android && inputType == ShipInputManager.InputType.HumanDesktop)
            inputType = ShipInputManager.InputType.HumanMobile;
        MovementControls = ShipInputManager.GetInputControls(inputType, gameObject);

        if (MovementControls is DesktopMovementControls desktop)
        {
            desktop.BindActions(thrustAction != null ? thrustAction.action : null);
        }
    }   

    /// <summary>
    /// Clears the movement control reference when this component is destroyed.
    /// </summary>
    void OnDestroy()
    {
        MovementControls = null;
    }
}
