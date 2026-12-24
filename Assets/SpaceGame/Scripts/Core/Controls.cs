using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SpaceGame
{
    /// <summary>Everything with a key that the player can change. The names are saved, the order is that of <see cref="Controls.All"/>.</summary>
    public enum Control
    {
        WalkForward, WalkBack, WalkLeft, WalkRight, Sprint, Jump, Use, Reel, Build, Help,
        ThrottleUp, ThrottleDown, StrafeLeft, StrafeRight, Up, Down, RollLeft, RollRight, Boost, Warp, Land, Stop, LookAround, View, NextTarget,
        Place, Remove, Turn, Colour, Undo, Swap, Pick, Clip, Cancel, BuildView, NewShip, NextItem, PreviousItem, NextGroup, PreviousGroup
    }

    /// <summary>Which key does what. The player can change that in the pause menu, and it is kept in keys.json.</summary>
    public static class Controls
    {
        const string What = "list of keys", Keyboards = "<Keyboard>/", Mice = "<Mouse>/";
        public const string OnFoot = "ON FOOT AND OUTSIDE", Flying = "FLYING", Building = "BUILDING";

        /// <summary>When something can be done. One key can do different things, as long as it is never at the same time.</summary>
        [Flags]
        internal enum When
        {
            Walk = 1, Fly = 2, Float = 4, Drone = 8, Build = 16, BuildOutside = 32,
            Move = Walk | Float | Drone | Build | BuildOutside,
            Always = Move | Fly
        }

        public sealed class Entry
        {
            public readonly Control control;
            public readonly string group, name;
            /// <summary>The key it has if the player did not change it, for the input system.</summary>
            public readonly string standard;
            internal readonly When when;
            internal InputAction action;
            internal int binding;

            /// <summary>For the input system. Empty if it has no key.</summary>
            public string Path { get; internal set; }
            public bool Changed => Path != standard;

            internal Entry(Control control, string group, string name, string key, When when)
            {
                this.control = control;
                this.group = group;
                this.name = name;
                this.when = when;
                Path = standard = key[0] == '<' ? key : Keyboards + key;
            }
        }

        [Serializable]
        class SavedKey
        {
            public string control = "", key = "";
        }

        [Serializable]
        class Saved
        {
            /// <summary>Only what the player changed.</summary>
            public List<SavedKey> keys = new List<SavedKey>();
        }

        public static readonly Entry[] All =
        {
            new Entry(Control.WalkForward, OnFoot, "Walk forward", "w", When.Move),
            new Entry(Control.WalkBack, OnFoot, "Walk back", "s", When.Move),
            new Entry(Control.WalkLeft, OnFoot, "Walk left", "a", When.Move),
            new Entry(Control.WalkRight, OnFoot, "Walk right", "d", When.Move),
            new Entry(Control.Sprint, OnFoot, "Sprint", "leftShift", When.Walk | When.Build | When.BuildOutside),
            new Entry(Control.Jump, OnFoot, "Jump", "space", When.Walk | When.Build),
            new Entry(Control.Use, OnFoot, "Use, leave the seat", "f", When.Walk | When.Fly | When.Float | When.Drone),
            new Entry(Control.Reel, OnFoot, "Reel in the tether", "r", When.Float),
            new Entry(Control.Build, OnFoot, "Build the ship", "b", When.Walk | When.Build | When.BuildOutside),
            new Entry(Control.Help, OnFoot, "Show or hide the keys", "h", When.Always),

            new Entry(Control.ThrottleUp, Flying, "Throttle up", "w", When.Fly),
            new Entry(Control.ThrottleDown, Flying, "Throttle down", "s", When.Fly),
            new Entry(Control.StrafeLeft, Flying, "Strafe left", "a", When.Fly),
            new Entry(Control.StrafeRight, Flying, "Strafe right", "d", When.Fly),
            new Entry(Control.Up, Flying, "Fly up", "space", When.Fly | When.Float | When.Drone | When.BuildOutside),
            new Entry(Control.Down, Flying, "Fly down", "leftCtrl", When.Fly | When.Float | When.Drone | When.BuildOutside),
            new Entry(Control.RollLeft, Flying, "Roll left", "q", When.Fly | When.Float),
            new Entry(Control.RollRight, Flying, "Roll right", "e", When.Fly | When.Float),
            new Entry(Control.Boost, Flying, "Boost", "leftShift", When.Fly | When.Drone),
            new Entry(Control.Warp, Flying, "Warp drive", "r", When.Fly),
            new Entry(Control.Land, Flying, "Dock, land, take off", "g", When.Fly),
            new Entry(Control.Stop, Flying, "Stop", "x", When.Fly | When.Float),
            new Entry(Control.LookAround, Flying, "Look around", Mice + "rightButton", When.Fly),
            new Entry(Control.View, Flying, "Outside view", "v", When.Fly | When.Drone),
            new Entry(Control.NextTarget, Flying, "Next target", "t", When.Fly),

            new Entry(Control.Place, Building, "Build, move", Mice + "leftButton", When.Build | When.BuildOutside),
            new Entry(Control.Remove, Building, "Remove", "x", When.Build | When.BuildOutside),
            new Entry(Control.Turn, Building, "Turn", "r", When.Build | When.BuildOutside),
            new Entry(Control.Colour, Building, "Colour", "c", When.Build | When.BuildOutside),
            new Entry(Control.Undo, Building, "Undo", "z", When.Build | When.BuildOutside),
            new Entry(Control.Swap, Building, "Swap blocks", "f", When.Build | When.BuildOutside),
            new Entry(Control.Pick, Building, "Take the same block", Mice + "middleButton", When.Build | When.BuildOutside),
            new Entry(Control.Clip, Building, "Clipping on, off", "v", When.Build | When.BuildOutside),
            new Entry(Control.Cancel, Building, "Cancel, empty hands", Mice + "rightButton", When.Build | When.BuildOutside),
            new Entry(Control.BuildView, Building, "Fly around the ship", "tab", When.Build | When.BuildOutside),
            new Entry(Control.NewShip, Building, "New ship", "n", When.Build | When.BuildOutside),
            new Entry(Control.NextItem, Building, "Next item", "rightArrow", When.Build | When.BuildOutside),
            new Entry(Control.PreviousItem, Building, "Previous item", "leftArrow", When.Build | When.BuildOutside),
            new Entry(Control.NextGroup, Building, "Next category", "e", When.Build | When.BuildOutside),
            new Entry(Control.PreviousGroup, Building, "Previous category", "q", When.Build | When.BuildOutside)
        };

        /// <summary>Escape is always the menu, and the others belong to Windows.</summary>
        static readonly HashSet<string> Reserved = new HashSet<string> { "escape", "leftMeta", "rightMeta", "contextMenu", "printScreen" };

        /// <summary>Short names, for keys that don't have a letter on them.</summary>
        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            ["leftButton"] = "Left click", ["rightButton"] = "Right click", ["middleButton"] = "Middle click", ["backButton"] = "Mouse 4", ["forwardButton"] = "Mouse 5",
            ["leftShift"] = "Shift", ["rightShift"] = "Right Shift", ["leftCtrl"] = "Ctrl", ["rightCtrl"] = "Right Ctrl", ["leftAlt"] = "Alt", ["rightAlt"] = "Right Alt",
            ["space"] = "Space", ["tab"] = "Tab", ["enter"] = "Enter", ["backspace"] = "Backspace", ["capsLock"] = "Caps Lock",
            ["insert"] = "Insert", ["delete"] = "Delete", ["home"] = "Home", ["end"] = "End", ["pageUp"] = "Page Up", ["pageDown"] = "Page Down",
            ["leftArrow"] = "Arrow left", ["rightArrow"] = "Arrow right", ["upArrow"] = "Arrow up", ["downArrow"] = "Arrow down"
        };

        public static string SavePath => System.IO.Path.Combine(Application.persistentDataPath, "keys.json");

        /// <summary>Goes up when a key changes, for texts that name keys.</summary>
        public static int Version { get; private set; }

        public static Entry Get(Control control) => All[(int)control];

        // ---------------------------------------------------------------- Names

        /// <summary>What is on the key, like "F" or "Shift".</summary>
        public static string Label(Control control)
        {
            string path = Get(control).Path;
            if (path == "") return "no key";
            string key = path.Substring(path.IndexOf('/') + 1);
            if (Names.TryGetValue(key, out string name)) return name;
            // The input system goes by the place of a key. What is on it depends on the player's keyboard.
            name = Keyboard.current?.TryGetChildControl<KeyControl>(key)?.displayName;
            if (string.IsNullOrEmpty(name)) name = key;
            return char.ToUpperInvariant(name[0]) + name.Substring(1);
        }

        /// <summary>The same as a picture of the key, in a <see cref="KeyText"/>.</summary>
        public static string Key(this Control control) => $"[{Label(control)}]";

        public static string Keys(params Control[] controls)
        {
            var text = new StringBuilder();
            foreach (Control control in controls) text.Append(control.Key());
            return text.ToString();
        }

        // ---------------------------------------------------------------- Changing them

        /// <summary>The key or mouse button that was pressed in this frame, for the input system. Null if there is none.</summary>
        public static string Pressed()
        {
            if (Keyboard.current != null)
                foreach (KeyControl key in Keyboard.current.allKeys)
                    if (key != null && key.wasPressedThisFrame && !Reserved.Contains(key.name)) return Keyboards + key.name;
            Mouse mouse = Mouse.current;
            if (mouse == null) return null;
            foreach (ButtonControl button in new[] { mouse.leftButton, mouse.rightButton, mouse.middleButton, mouse.backButton, mouse.forwardButton })
                if (button != null && button.wasPressedThisFrame) return Mice + button.name;
            return null;
        }

        /// <summary>A key or mouse button is down.</summary>
        public static bool AnyHeld
        {
            get
            {
                Mouse mouse = Mouse.current;
                return Keyboard.current != null && Keyboard.current.anyKey.isPressed ||
                       mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed);
            }
        }

        /// <summary>
        /// Gives it another key. What was on that key gets the old one, if it is free then.
        /// </summary>
        /// <returns>What else has changed, or null.</returns>
        public static string Change(Control control, string path)
        {
            Entry entry = Get(control);
            string old = entry.Path;
            if (path == old) return null;
            entry.Path = path;
            var told = new List<string>();
            foreach (Entry other in All)
            {
                if (other == entry || other.Path != path || (other.when & entry.when) == 0) continue;
                other.Path = "";
                if (old != "" && IsFree(old, other)) other.Path = old;
                told.Add(other.Path == "" ? $"\"{other.name}\" has no key now." : $"\"{other.name}\" is on {Label(other.control)} now.");
            }
            Apply();
            Save();
            return told.Count > 0 ? string.Join("  ", told) : null;
        }

        static bool IsFree(string path, Entry entry)
        {
            foreach (Entry other in All)
                if (other != entry && other.Path == path && (other.when & entry.when) != 0) return false;
            return true;
        }

        public static void Reset()
        {
            foreach (Entry entry in All) entry.Path = entry.standard;
            Apply();
            Save();
        }

        // ---------------------------------------------------------------- For the input system

        /// <summary>Tells which binding of an action has the key.</summary>
        internal static void Connect(Control control, InputAction action, int binding)
        {
            Entry entry = Get(control);
            entry.action = action;
            entry.binding = binding;
        }

        internal static void Apply()
        {
            InputActionMap map = All[0].action.actionMap;
            map.Disable();
            foreach (Entry entry in All) entry.action.ApplyBindingOverride(entry.binding, entry.Path);
            map.Enable();
            Version++;
        }

        /// <summary>The names of the keys change when the player switches to another keyboard layout.</summary>
        internal static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Keyboard) Version++;
        }

        // ---------------------------------------------------------------- Saving

        static void Save()
        {
            var saved = new Saved();
            foreach (Entry entry in All)
                if (entry.Changed) saved.keys.Add(new SavedKey { control = entry.control.ToString(), key = entry.Path });
            SaveFile.Write(SavePath, JsonUtility.ToJson(saved, true), What);
        }

        internal static void Load()
        {
            foreach (Entry entry in All) entry.Path = entry.standard;
            var saved = SaveFile.Read<Saved>(SavePath, What);
            if (saved == null) return;
            foreach (SavedKey key in saved.keys)
                if (Enum.TryParse(key.control, out Control control) && Enum.IsDefined(typeof(Control), control) &&
                    (key.key == "" || key.key.StartsWith(Keyboards) || key.key.StartsWith(Mice)))
                    Get(control).Path = key.key;
        }
    }
}
