using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // Moves the focus with a gamepad and a keyboard of its own, and tells frame by frame what became of a press that did nothing.
    public sealed partial class DemoRun
    {
        private const int MostStories = 2;

        private readonly List<string> _story = new List<string>();
        private int _storiesTold;

        /// <summary>Holds something down for a moment, lets it go, and notes in the story whatever changes meanwhile.</summary>
        private IEnumerator Press(string what, Action press, Action release)
        {
            string last = "";
            void Note(string when)
            {
                string now = DescribeFocus();
                if (now == last) return;
                last = now;
                _story.Add($"{what}, {when}: {now}");
            }

            _story.Add($"{what}, neighbours: {DescribeNeighbours()}");
            Note("before");
            press();
            for (float end = Time.unscaledTime + 0.1f; Time.unscaledTime < end;)
            {
                yield return null;
                Note("held");
            }

            release();
            for (float end = Time.unscaledTime + 0.5f; Time.unscaledTime < end;)
            {
                yield return null;
                Note("let go");
            }
        }

        private IEnumerator PressPad(Gamepad pad, GamepadButton button) => Press("gamepad " + button,
            () => InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button)), () => InputSystem.QueueStateEvent(pad, new GamepadState()));

        private string DescribeFocus()
        {
            Menus menus = _game.Menus;
            EventSystem events = EventSystem.current;
            InputAction move = MoveAction;
            return $"selected {NameOf(events.currentSelectedGameObject)}, pointed at {NameOf(menus.PointedAt)}, move {(move == null ? "missing" : move.ReadValue<Vector2>().ToString())}"
                + $" ({(move != null && move.enabled ? "on" : "off")}), uses gamepad {menus.UsesGamepad}, takes presses {menus.TakesPresses}"
                + $", window focused {events.isFocused}, navigation {events.sendNavigationEvents}";
        }

        private static InputAction MoveAction => (EventSystem.current.currentInputModule as InputSystemUIInputModule)?.move?.action;

        /// <summary>Where Unity would go from here, whatever the input does.</summary>
        private static string DescribeNeighbours()
        {
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            Selectable from = selected == null ? null : selected.GetComponent<Selectable>();
            if (from == null) return "nothing is selected";
            return $"left {NameOf(from.FindSelectableOnLeft())}, right {NameOf(from.FindSelectableOnRight())}, up {NameOf(from.FindSelectableOnUp())}, down {NameOf(from.FindSelectableOnDown())}";
        }

        private static string NameOf(Selectable button) => NameOf(button == null ? null : button.gameObject);

        /// <summary>Cards share a name, so their place among their siblings is added.</summary>
        private static string NameOf(GameObject thing) => thing == null ? "nothing" : $"'{thing.name}' {thing.transform.GetSiblingIndex()}";

        /// <summary>Writes down what was noted, and tries the same with a keyboard and without any device to see where it gets lost.</summary>
        /// <param name="start">Gets the focus before every try.</param>
        private IEnumerator TellStory(Selectable start)
        {
            if (_storiesTold >= MostStories) yield break;
            _storiesTold++;
            EventSystem events = EventSystem.current;
            InputSettings.BackgroundBehavior before = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keys = InputSystem.AddDevice<Keyboard>("Demo keyboard");
            InputSystem.settings.backgroundBehavior = before;
            try
            {
                yield return new WaitForSecondsRealtime(0.2f);
                events.SetSelectedGameObject(start.gameObject);
                yield return Press("right arrow key", () => InputSystem.QueueStateEvent(keys, new KeyboardState(Key.RightArrow)),
                    () => InputSystem.QueueStateEvent(keys, new KeyboardState()));
                events.SetSelectedGameObject(start.gameObject);
                yield return Press("move without a device", () => ExecuteEvents.Execute(start.gameObject,
                    new AxisEventData(events) { moveDir = MoveDirection.Right, moveVector = Vector2.right }, ExecuteEvents.moveHandler), () => { });
            }
            finally
            {
                InputSystem.RemoveDevice(keys);
            }

            InputAction move = MoveAction;
            if (move != null) _story.Add("move listens to " + string.Join(", ", move.controls.Select(c => c.path)));
            _story.Add("devices: " + string.Join(", ", InputSystem.devices.Select(d => d.name + (d.enabled ? "" : " (off)"))));
            _story.Add($"input module {(events.currentInputModule == null ? "missing" : events.currentInputModule.GetType().Name)}, runs in background {Application.runInBackground}");
            foreach (string line in _story) Debug.Log("DEMO press story: " + line);
        }

        /// <summary>The focus has to follow a gamepad on a menu that has nothing to do with cards, too.</summary>
        private IEnumerator CheckPadInTown()
        {
            _game.EnterTown();
            InputDevice[] real = SwitchToTestDevices();
            Gamepad pad = null;
            try
            {
                PointAt(new Vector2(Screen.width * 0.5f, Screen.height * 0.99f));
                pad = AddTestGamepad();
                yield return new WaitForSecondsRealtime(1f);
                GameObject first = EventSystem.current.currentSelectedGameObject;
                Selectable start = first == null ? null : first.GetComponent<Selectable>();
                _story.Clear();
                // Not every button has something on its right.
                foreach (GamepadButton way in new[] { GamepadButton.DpadRight, GamepadButton.DpadDown, GamepadButton.DpadLeft, GamepadButton.DpadUp })
                {
                    yield return PressPad(pad, way);
                    if (EventSystem.current.currentSelectedGameObject != first) break;
                }

                if (first != null && EventSystem.current.currentSelectedGameObject != first)
                {
                    Debug.Log($"DEMO a gamepad moves in town, from {NameOf(first)} to {NameOf(EventSystem.current.currentSelectedGameObject)}");
                }
                else
                {
                    Debug.LogError($"DEMO a gamepad does not move in town, {NameOf(first)} keeps the focus");
                    if (start != null) yield return TellStory(start);
                }
            }
            finally
            {
                if (pad != null) InputSystem.RemoveDevice(pad);
                SwitchBack(real);
            }
        }

        /// <summary>The first cards of a party that has found no gold.</summary>
        private IEnumerator CapturePoorReroll()
        {
            _game.StartRun();
            CombatSim sim = _game.Sim;
            sim.AutoCast = true;
            sim.Config.GoldScale *= 0.0001f;
            yield return PlayUntil(() => sim.IsChoosing && sim.Offer == null && sim.Question == null);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("RerollTooPoor");
            if (sim.CanReroll || sim.RerollsLeft == 0) Debug.LogError($"DEMO re-rolls are on offer for {sim.RerollCost:0.00} gold");
        }
    }
}
