using System;
using Tilevault.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tilevault.Game.Presentation
{
    // Input System directly: the legacy input manager is disabled, where UnityEngine.Input throws.
    public sealed class SwipeInput : MonoBehaviour
    {
        const float SwipeFractionOfScreen = 0.045f;

        // Below this a drag is a tap and belongs to whatever was under it.
        const float MinimumPixels = 24f;

        public event Action<Direction> Swiped;

        public bool Enabled { get; set; } = true;

        bool tracking;
        Vector2 start;

        float Threshold => Mathf.Max(MinimumPixels, Mathf.Min(Screen.width, Screen.height) * SwipeFractionOfScreen);

        void Update()
        {
            if (!Enabled) return;

            ReadKeyboard();
            ReadPointer();
        }

        void ReadKeyboard()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
                Swiped?.Invoke(Direction.Left);
            else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
                Swiped?.Invoke(Direction.Right);
            else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
                Swiped?.Invoke(Direction.Up);
            else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
                Swiped?.Invoke(Direction.Down);
        }

        void ReadPointer()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            if (pointer.press.wasPressedThisFrame)
            {
                tracking = true;
                start = pointer.position.ReadValue();
                return;
            }

            if (!tracking) return;

            Vector2 delta = pointer.position.ReadValue() - start;

            // Fire mid-drag rather than on release, so fast repeated swipes feel responsive.
            if (delta.magnitude >= Threshold)
            {
                tracking = false;
                Swiped?.Invoke(DirectionOf(delta));
                return;
            }

            if (pointer.press.wasReleasedThisFrame)
                tracking = false;
        }

        static Direction DirectionOf(Vector2 delta)
        {
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                return delta.x > 0 ? Direction.Right : Direction.Left;
            return delta.y > 0 ? Direction.Up : Direction.Down;
        }

        public void Simulate(Direction direction) => Swiped?.Invoke(direction);
    }
}
