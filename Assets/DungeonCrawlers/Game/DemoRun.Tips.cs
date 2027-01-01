using System;
using System.Collections;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace DungeonCrawlers.Game
{
    // Points, holds and taps with a mouse and a finger of its own, so that explanations are tried the way players use them.
    public sealed partial class DemoRun
    {
        private Mouse _testMouse;
        private Touchscreen _testScreen;
        private int _touches;

        private IEnumerator CheckTips()
        {
            string wrong = "";
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                // Another window can take the focus halfway, so once more before it counts.
                if (attempt == 2) Debug.Log($"DEMO tips are tried again: {wrong}");
                wrong = "";
                yield return TryTips(problem => wrong += (wrong == "" ? "" : ", ") + problem);
                if (wrong != "") continue;
                Debug.Log("DEMO tips work");
                yield break;
            }

            Debug.LogError($"DEMO tips are wrong: {wrong}");
        }

        /// <summary>What the highlighted button says about itself.</summary>
        private IEnumerator CaptureTip(string label)
        {
            // A screen that has just opened highlights its first button a moment later.
            yield return new WaitForSecondsRealtime(0.2f);
            _game.Menus.ToggleTip();
            yield return new WaitForSecondsRealtime(0.2f);
            if (!_game.Menus.IsTipShown) Debug.LogError($"DEMO {label} is missing");
            yield return Capture(label);
            _game.Menus.HideTip();
        }

        private IEnumerator TryTips(Action<string> report)
        {
            Menus menus = _game.Menus;
            void Check(bool isRight, string problem)
            {
                if (!isRight) report(problem);
            }

            Trinket shown = Trinket.All[(int)TrinketKind.FirewalkerAnklet], pressed = Trinket.All[(int)TrinketKind.SageLantern];
            menus.ShowSmithPage(2);
            menus.ShowTrinket(shown);

            InputDevice[] real = SwitchToTestDevices();
            try
            {
                yield return new WaitForSecondsRealtime(0.5f);
                Vector2 button = menus.MiddleOf(pressed), elsewhere = new Vector2(Screen.width * 0.5f, Screen.height * 0.99f);

                PointAt(elsewhere);
                yield return new WaitForSecondsRealtime(0.1f);
                PointAt(button);
                yield return new WaitForSecondsRealtime(TipBox.HoverSeconds * 0.4f);
                Check(!menus.IsTipShown, "the mouse shows one at once");
                yield return new WaitForSecondsRealtime(TipBox.HoverSeconds);
                Check(menus.IsTipShown, "a resting mouse shows none");
                yield return Capture("TipMouse");
                yield return new WaitForSecondsRealtime(0.1f);
                PointAt(elsewhere);
                yield return new WaitForSecondsRealtime(0.2f);
                Check(!menus.IsTipShown, "it stays when the mouse leaves");

                TouchAt(button, TouchPhase.Began);
                yield return new WaitForSecondsRealtime(TipBox.HoldSeconds * 0.4f);
                Check(!menus.IsTipShown, "a finger shows one at once");
                yield return new WaitForSecondsRealtime(TipBox.HoldSeconds);
                Check(menus.IsTipShown, "a finger that stays shows none");
                TouchAt(button, TouchPhase.Ended);
                yield return new WaitForSecondsRealtime(0.2f);
                Check(menus.IsTipShown, "it goes when the finger lifts");
                Check(menus.ShownTrinket == shown, "a held button is pressed");

                TouchAt(elsewhere, TouchPhase.Began);
                yield return new WaitForSecondsRealtime(0.1f);
                TouchAt(elsewhere, TouchPhase.Ended);
                yield return new WaitForSecondsRealtime(0.1f);
                Check(!menus.IsTipShown, "a tap elsewhere leaves it open");

                TouchAt(button, TouchPhase.Began);
                yield return new WaitForSecondsRealtime(0.1f);
                TouchAt(button, TouchPhase.Ended);
                yield return new WaitForSecondsRealtime(TipBox.HoldSeconds + 0.2f);
                Check(menus.ShownTrinket == pressed, "a tap does not press the button");
                Check(!menus.IsTipShown, "a tap shows one");
            }
            finally
            {
                SwitchBack(real);
                menus.HideTip();
            }
        }

        /// <returns>The mouse of the computer and the like, which would get in the way and are off for now.</returns>
        private InputDevice[] SwitchToTestDevices()
        {
            InputDevice[] real = InputSystem.devices.Where(d => (d is Pointer || d is Gamepad) && d.enabled).ToArray();
            foreach (InputDevice device in real) InputSystem.DisableDevice(device);
            // Devices that are added while another window has the focus are switched off, unless the focus doesn't matter.
            InputSettings.BackgroundBehavior before = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _testMouse = InputSystem.AddDevice<Mouse>("Demo mouse");
            _testScreen = InputSystem.AddDevice<Touchscreen>("Demo screen");
            InputSystem.settings.backgroundBehavior = before;
            return real;
        }

        private void SwitchBack(InputDevice[] real)
        {
            InputSystem.RemoveDevice(_testMouse);
            InputSystem.RemoveDevice(_testScreen);
            foreach (InputDevice device in real.Where(d => d.added)) InputSystem.EnableDevice(device);
        }

        private void PointAt(Vector2 position) => InputSystem.QueueStateEvent(_testMouse, new MouseState { position = position });

        private void TouchAt(Vector2 position, TouchPhase phase)
        {
            if (phase == TouchPhase.Began) _touches++;
            InputSystem.QueueStateEvent(_testScreen, new TouchState { touchId = _touches, phase = phase, position = position });
        }
    }
}
