using UnityEngine;

namespace Week3
{
    /// <summary>
    /// Bridges the on-screen jump button to the player without a per-frame polling dependency:
    /// the button sets a flag, the player consumes it once. Keyboard input is read directly
    /// by PlayerController, so touch and keyboard work side by side.
    /// </summary>
    public static class TouchInput
    {
        static bool jumpPressed;

        public static void PressJump() { jumpPressed = true; }

        public static bool ConsumeJump()
        {
            bool value = jumpPressed;
            jumpPressed = false;
            return value;
        }

        public static void ClearJump() { jumpPressed = false; }
    }
}
