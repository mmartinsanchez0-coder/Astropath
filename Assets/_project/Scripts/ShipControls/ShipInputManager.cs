using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

public class ShipInputManager : MonoBehaviour
{
    
    public enum InputType
    {
        HumanDesktop,
        HumanMobile,
        Bot
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    /// <summary>
    /// Creates the movement controls for the requested input type and attaches the mobile controls to the ship when needed.
    /// </summary>
    public static IMovementControls GetInputControls(InputType inputType, GameObject ship)
    {
        return inputType switch
        {
            InputType.HumanDesktop => new DesktopMovementControls(),
            InputType.HumanMobile => ship.AddComponent<AndroidFlightControls>(),
            InputType.Bot => null,
            _ => throw new ArgumentOutOfRangeException(nameof(inputType), inputType, null)
        };
    }

}
