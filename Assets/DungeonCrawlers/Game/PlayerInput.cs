using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.LowLevel;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace DungeonCrawlers.Game
{
    /// <summary>Turns touch, gamepad, keyboard or mouse into one steering direction, and reads the fight buttons.</summary>
    [DefaultExecutionOrder(-100)] // Before the game reads it, so a press is seen on its own frame.
    public sealed class PlayerInput : MonoBehaviour
    {
        private const float DeadZone = 0.15f;
        private const int NoPointer = -1;
        private const int MousePointer = -2;

        // One per hero, in party order.
        private static readonly GamepadButton[] CastButtons =
            { GamepadButton.South, GamepadButton.East, GamepadButton.West, GamepadButton.North };
        private static readonly GamepadButton[] AnyButton =
        {
            GamepadButton.South, GamepadButton.East, GamepadButton.West, GamepadButton.North, GamepadButton.LeftShoulder, GamepadButton.RightShoulder,
            GamepadButton.LeftTrigger, GamepadButton.RightTrigger, GamepadButton.Start, GamepadButton.Select,
            GamepadButton.DpadUp, GamepadButton.DpadDown, GamepadButton.DpadLeft, GamepadButton.DpadRight
        };
        private static readonly Key[] CastKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };

        private int _pointer = NoPointer;
        private ThumbStick _stick;
        private bool _changesAutoCast;
        private bool _shoulderUsed;
        private Vector2 _pointerPosition;

        /// <summary>Steering direction, at most 1 long.</summary>
        public Vector2 Move { get; private set; }

        public bool NextFormationPressed { get; private set; }

        public bool ScootPressed { get; private set; }

        /// <summary>Changes auto-cast for everyone.</summary>
        public bool AutoCastPressed { get; private set; }

        public bool PausePressed { get; private set; }
        public bool BackPressed { get; private set; }

        /// <summary>Asks what the highlighted button of a menu does.</summary>
        public bool ExplainPressed { get; private set; }

        /// <summary>A finger or the mouse has just come down somewhere.</summary>
        public bool PointerPressed { get; private set; }
        public bool HasGamepad => Gamepad.current != null;

        /// <summary>A gamepad was used after the mouse, the screen or the keyboard. One that only lies there doesn't count.</summary>
        public bool UsesGamepad { get; private set; }

        /// <summary>True while a finger or the mouse is steering. Positions are in screen pixels.</summary>
        public bool StickVisible => _pointer != NoPointer;
        public Vector2 StickCentre => _stick.Centre.ToUnity();
        public Vector2 StickKnob => _stick.Knob.ToUnity();
        public static float StickRadius => Screen.height * 0.13f;
        private static System.Numerics.Vector2 ScreenSize => new System.Numerics.Vector2(Screen.width, Screen.height);

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            _pointer = NoPointer;
            Move = Vector2.zero;
        }

        private void Update()
        {
            ReadPointers();

            Gamepad pad = Gamepad.current;
            Keyboard keys = Keyboard.current;
            Vector2 move = StickVisible ? (StickKnob - StickCentre) / StickRadius : Vector2.zero;
            if (pad != null) move += pad.leftStick.ReadValue() + pad.dpad.ReadValue();
            if (keys != null) move += KeyboardDirection(keys);
            Move = move.magnitude < DeadZone ? Vector2.zero : Vector2.ClampMagnitude(move, 1f);

            NextFormationPressed = Pressed(pad, GamepadButton.RightShoulder) || Pressed(keys, Key.Tab);
            ScootPressed = Pressed(pad, GamepadButton.RightTrigger) || Pressed(keys, Key.Space);
            ReadAutoCast(pad, keys);
            // The back button or gesture of an Android phone arrives as Escape.
            bool escape = Pressed(keys, Key.Escape);
            PausePressed = escape || Pressed(pad, GamepadButton.Start);
            ExplainPressed = Pressed(pad, GamepadButton.North) || Pressed(keys, Key.I);
            PointerPressed = Pointer.current?.press.wasPressedThisFrame == true;
            BackPressed = escape || Pressed(pad, GamepadButton.East);
            ReadLastUsed(pad, keys);
        }

        private void ReadLastUsed(Gamepad pad, Keyboard keys)
        {
            Pointer pointer = Pointer.current;
            Vector2 position = pointer == null ? _pointerPosition : pointer.position.ReadValue();
            bool isPointing = PointerPressed || (position - _pointerPosition).sqrMagnitude > 1f;
            _pointerPosition = position;
            if (pad == null || isPointing || keys?.anyKey.wasPressedThisFrame == true) UsesGamepad = false;
            if (pad != null && IsUsed(pad)) UsesGamepad = true;
        }

        private static bool IsUsed(Gamepad pad)
        {
            if (pad.leftStick.ReadValue().magnitude > DeadZone || pad.rightStick.ReadValue().magnitude > DeadZone) return true;
            foreach (GamepadButton button in AnyButton)
                if (pad[button].isPressed) return true;
            return false;
        }

        public bool CastPressed(int heroIndex) => !_changesAutoCast && AbilityPressed(heroIndex);

        /// <summary>Changes auto-cast for one hero: their ability button together with the left shoulder or Shift.</summary>
        public bool HeroAutoCastPressed(int heroIndex) => _changesAutoCast && AbilityPressed(heroIndex);

        private static bool AbilityPressed(int heroIndex) =>
            Pressed(Gamepad.current, CastButtons[heroIndex]) || Pressed(Keyboard.current, CastKeys[heroIndex]);

        /// <summary>The left shoulder changes everyone when it is let go, unless it was held to change one hero.</summary>
        private void ReadAutoCast(Gamepad pad, Keyboard keys)
        {
            bool shoulder = pad != null && pad[GamepadButton.LeftShoulder].isPressed;
            _changesAutoCast = shoulder || (keys != null && keys.shiftKey.isPressed);
            if (Pressed(pad, GamepadButton.LeftShoulder)) _shoulderUsed = false;
            foreach (GamepadButton button in CastButtons) _shoulderUsed |= shoulder && Pressed(pad, button);
            bool released = pad != null && pad[GamepadButton.LeftShoulder].wasReleasedThisFrame;
            AutoCastPressed = (released && !_shoulderUsed) || Pressed(keys, Key.C);
        }

        /// <summary>A stick appears wherever a pointer lands on the left half of the screen.</summary>
        private void ReadPointers()
        {
            bool stillHeld = false;
            foreach (Touch touch in Touch.activeTouches)
            {
                if (_pointer == NoPointer && touch.began) TryStartStick(touch.touchId, touch.screenPosition);
                if (_pointer != touch.touchId || touch.ended) continue;
                stillHeld = true;
                DragStick(touch.screenPosition);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 position = mouse.position.ReadValue();
                if (_pointer == NoPointer && mouse.leftButton.wasPressedThisFrame) TryStartStick(MousePointer, position);
                if (_pointer == MousePointer && mouse.leftButton.isPressed)
                {
                    stillHeld = true;
                    DragStick(position);
                }
            }

            if (!stillHeld) _pointer = NoPointer;
        }

        private void TryStartStick(int pointer, Vector2 position)
        {
            if (position.x > Screen.width * 0.5f) return;
            _pointer = pointer;
            _stick.Press(position.ToSim(), StickRadius, ScreenSize);
        }

        private void DragStick(Vector2 position) =>
            _stick.Drag(position.ToSim(), StickRadius, ScreenSize);

        private static Vector2 KeyboardDirection(Keyboard keys)
        {
            float x = Held(keys, Key.D, Key.RightArrow) - Held(keys, Key.A, Key.LeftArrow);
            float y = Held(keys, Key.W, Key.UpArrow) - Held(keys, Key.S, Key.DownArrow);
            return new Vector2(x, y);
        }

        private static float Held(Keyboard keys, Key a, Key b) => keys[a].isPressed || keys[b].isPressed ? 1f : 0f;

        private static bool Pressed(Keyboard keys, Key key) => keys != null && keys[key].wasPressedThisFrame;

        private static bool Pressed(Gamepad pad, GamepadButton button) =>
            pad != null && pad[button].wasPressedThisFrame;
    }
}
