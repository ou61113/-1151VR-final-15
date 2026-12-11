
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class GamepadTest : MonoBehaviour
{
    public TMP_Text gamepadInfo;

    void Update()
    {
        Gamepad pad = Gamepad.current;

        if (pad == null)
        {
            gamepadInfo.text = "No Gamepad Connected";
            return;
        }

        Vector2 left = pad.leftStick.ReadValue();
        Vector2 right = pad.rightStick.ReadValue();
        Vector2 dpad = pad.dpad.ReadValue();

        gamepadInfo.text =
            "Gamepad Connected\n" +
            "Name: " + pad.displayName + "\n\n" +

            $"Left Stick:  {left.x:F2}, {left.y:F2}\n" +
            $"Right Stick: {right.x:F2}, {right.y:F2}\n" +
            $"D-Pad:       {dpad.x:F2}, {dpad.y:F2}\n\n" +

            $"Cross (X):     {pad.buttonSouth.isPressed}\n" +
            $"Circle (O):    {pad.buttonEast.isPressed}\n" +
            $"Square:        {pad.buttonWest.isPressed}\n" +
            $"Triangle:      {pad.buttonNorth.isPressed}\n\n" +

            $"L1: {pad.leftShoulder.isPressed}   " +
            $"R1: {pad.rightShoulder.isPressed}\n" +

            $"L2: {pad.leftTrigger.ReadValue():F2}   " +
            $"R2: {pad.rightTrigger.ReadValue():F2}\n" +

            $"L3: {pad.leftStickButton.isPressed}   " +
            $"R3: {pad.rightStickButton.isPressed}\n" +

            $"Options: {pad.startButton.isPressed}   " +
            $"Share: {pad.selectButton.isPressed}";
    }
}
