using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceGame
{
    /// <summary>All player input in one place. Keyboard + mouse and gamepad. The keys are in <see cref="Controls"/>.</summary>
    public static class GameInput
    {
        const float MouseSensitivity = 0.08f;   // degrees per pixel
        const float StickLookSpeed = 160f;      // degrees per second

        static InputActionMap map;
        static InputAction move, lookMouse, lookStick, sprint, jump, interact;
        static InputAction steerStick, throttle, strafeX, strafeY, roll, boost, allStop, freeLook, view, nextTarget, warp, land;
        static InputAction reel;
        static InputAction build, place, cancel, turn, paint, remove, undo, buildView, newShip, swap, pick, clip;
        static InputAction wheel, nextItem, previousItem, nextGroup, previousGroup;
        static InputAction pause, help;
        static int interactConsumedFrame;
        static float lastWheelStep;

        // On foot
        public static Vector2 Move => move.ReadValue<Vector2>();
        /// <summary>Look rotation for this frame, in degrees.</summary>
        public static Vector2 Look =>
            lookMouse.ReadValue<Vector2>() * MouseSensitivity +
            lookStick.ReadValue<Vector2>() * (StickLookSpeed * Time.deltaTime);
        public static bool Sprint => sprint.IsPressed();
        public static bool JumpPressed => jump.WasPressedThisFrame();

        // Piloting
        public static Vector2 MouseDelta => lookMouse.ReadValue<Vector2>();
        public static Vector2 SteerStick => steerStick.ReadValue<Vector2>();
        public static float ThrottleChange => throttle.ReadValue<float>();
        public static Vector2 Strafe => new Vector2(strafeX.ReadValue<float>(), strafeY.ReadValue<float>());
        public static float Roll => roll.ReadValue<float>();
        public static bool Boost => boost.IsPressed();
        public static bool AllStopPressed => allStop.WasPressedThisFrame();
        public static bool FreeLook => freeLook.IsPressed();
        // On a gamepad the warp drive uses the same button, together with another one
        public static bool ViewPressed => view.WasPressedThisFrame() && !warp.WasPressedThisFrame();
        public static bool NextTargetPressed => nextTarget.WasPressedThisFrame();
        public static bool WarpPressed => warp.WasPressedThisFrame();
        public static bool LandPressed => land.WasPressedThisFrame();

        // Spacewalk
        public static Vector3 Thrust => new Vector3(Move.x, Strafe.y, Move.y);
        public static bool Brake => allStop.IsPressed();
        public static bool Reel => reel.IsPressed();

        // Building
        public static bool BuildPressed => build.WasPressedThisFrame();
        public static bool PlacePressed => place.WasPressedThisFrame();
        public static bool PlaceHeld => place.IsPressed();
        public static bool CancelPressed => cancel.WasPressedThisFrame();
        public static bool TurnPressed => turn.WasPressedThisFrame();
        public static bool PaintPressed => paint.WasPressedThisFrame();
        public static bool PaintHeld => paint.IsPressed();
        public static bool RemovePressed => remove.WasPressedThisFrame();
        public static bool RemoveHeld => remove.IsPressed();
        public static bool UndoPressed => undo.WasPressedThisFrame();
        public static bool BuildViewPressed => buildView.WasPressedThisFrame();
        public static bool SwapPressed => swap.WasPressedThisFrame();
        public static bool PickPressed => pick.WasPressedThisFrame();
        public static bool ClipPressed => clip.WasPressedThisFrame();
        public static bool NewShipPressed => newShip.WasPressedThisFrame();
        /// <summary>1 for the next, -1 for the previous, 0 for no change.</summary>
        public static int NextGroup => Step(nextGroup, previousGroup, 0f);
        public static int NextItem => Step(nextItem, previousItem, -WheelStep());

        // General
        public static bool PausePressed => pause.WasPressedThisFrame();
        public static bool HelpPressed => help.WasPressedThisFrame();

        static int Step(InputAction next, InputAction previous, float wheel) =>
            next.WasPressedThisFrame() || wheel > 0.01f ? 1 : previous.WasPressedThisFrame() || wheel < -0.01f ? -1 : 0;

        /// <summary>Not more than 20 steps a second, because a touchpad sends some movement every frame.</summary>
        static float WheelStep()
        {
            float turned = wheel.ReadValue<float>();
            if (Mathf.Abs(turned) < 0.01f || Time.unscaledTime < lastWheelStep + 0.05f) return 0f;
            lastWheelStep = Time.unscaledTime;
            return turned;
        }

        /// <summary>
        /// True once per press. Consuming stops the press that sits you down from also standing you up.
        /// </summary>
        public static bool ConsumeInteract()
        {
            if (interactConsumedFrame == Time.frameCount || !interact.WasPressedThisFrame()) return false;
            interactConsumedFrame = Time.frameCount;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            map?.Disable();
            map = new InputActionMap("Game");
            interactConsumedFrame = -1;
            lastWheelStep = 0f;

            Controls.Load();

            move = map.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", Controls.Get(Control.WalkForward).standard).With("Down", Controls.Get(Control.WalkBack).standard)
                .With("Left", Controls.Get(Control.WalkLeft).standard).With("Right", Controls.Get(Control.WalkRight).standard);
            // The first binding is the composite itself
            Controls.Connect(Control.WalkForward, move, 1);
            Controls.Connect(Control.WalkBack, move, 2);
            Controls.Connect(Control.WalkLeft, move, 3);
            Controls.Connect(Control.WalkRight, move, 4);
            move.AddBinding("<Gamepad>/leftStick");

            lookMouse = map.AddAction("Look Mouse", InputActionType.Value, "<Mouse>/delta");
            lookStick = map.AddAction("Look Stick", InputActionType.Value, "<Gamepad>/rightStick");
            sprint = Button(Control.Sprint, "<Gamepad>/leftStickPress");
            jump = Button(Control.Jump, "<Gamepad>/buttonSouth");
            interact = Button(Control.Use, "<Gamepad>/buttonWest");

            steerStick = map.AddAction("Steer", InputActionType.Value, "<Gamepad>/leftStick");
            throttle = Axis("Throttle", Control.ThrottleDown, Control.ThrottleUp, "<Gamepad>/leftTrigger", "<Gamepad>/rightTrigger");
            strafeX = Axis("Strafe X", Control.StrafeLeft, Control.StrafeRight, "<Gamepad>/dpad/left", "<Gamepad>/dpad/right");
            strafeY = Axis("Strafe Y", Control.Down, Control.Up, "<Gamepad>/dpad/down", "<Gamepad>/dpad/up");
            roll = Axis("Roll", Control.RollLeft, Control.RollRight, "<Gamepad>/leftShoulder", "<Gamepad>/rightShoulder");
            boost = Button(Control.Boost, "<Gamepad>/buttonSouth");
            allStop = Button(Control.Stop, "<Gamepad>/buttonEast");
            freeLook = Button(Control.LookAround, "<Gamepad>/leftStickPress");
            view = Button(Control.View, "<Gamepad>/buttonNorth");
            nextTarget = Button(Control.NextTarget, "<Gamepad>/rightStickPress");
            warp = Button(Control.Warp);
            Together(warp, "<Gamepad>/buttonSouth", "<Gamepad>/buttonNorth");
            land = Button(Control.Land);
            Together(land, "<Gamepad>/buttonSouth", "<Gamepad>/buttonEast");

            reel = Button(Control.Reel, "<Gamepad>/buttonNorth");

            build = Button(Control.Build, "<Gamepad>/dpad/up");
            place = Button(Control.Place, "<Gamepad>/rightTrigger");
            cancel = Button(Control.Cancel, "<Gamepad>/buttonEast");
            turn = Button(Control.Turn, "<Gamepad>/rightShoulder");
            paint = Button(Control.Colour, "<Gamepad>/leftShoulder");
            remove = Button(Control.Remove, "<Gamepad>/buttonNorth");
            undo = Button(Control.Undo, "<Gamepad>/dpad/down");
            buildView = Button(Control.BuildView, "<Gamepad>/buttonWest");
            newShip = Button(Control.NewShip);
            Together(newShip, "<Gamepad>/leftShoulder", "<Gamepad>/rightShoulder");
            swap = Button(Control.Swap, "<Gamepad>/leftStickPress");
            pick = Button(Control.Pick);
            clip = Button(Control.Clip);
            wheel = map.AddAction("Wheel", InputActionType.Value, "<Mouse>/scroll/y");
            nextItem = Button(Control.NextItem, "<Gamepad>/dpad/right");
            previousItem = Button(Control.PreviousItem, "<Gamepad>/dpad/left");
            nextGroup = Button(Control.NextGroup, "<Gamepad>/rightStickPress");
            previousGroup = Button(Control.PreviousGroup);

            pause = map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");
            help = Button(Control.Help, "<Gamepad>/select");

            Controls.Apply();
            InputSystem.onDeviceChange -= Controls.OnDeviceChange;
            InputSystem.onDeviceChange += Controls.OnDeviceChange;
        }

        static InputAction Button(Control control, params string[] gamepad)
        {
            InputAction action = map.AddAction(control.ToString(), InputActionType.Button, Controls.Get(control).standard);
            Controls.Connect(control, action, 0);
            foreach (string binding in gamepad) action.AddBinding(binding);
            return action;
        }

        static void Together(InputAction action, string held, string pressed) =>
            action.AddCompositeBinding("OneModifier").With("Modifier", held).With("Binding", pressed);

        static InputAction Axis(string name, Control negative, Control positive, string gamepadNegative, string gamepadPositive)
        {
            InputAction action = map.AddAction(name, InputActionType.Value);
            action.AddCompositeBinding("1DAxis").With("Negative", Controls.Get(negative).standard).With("Positive", Controls.Get(positive).standard);
            Controls.Connect(negative, action, 1); // the first binding is the composite itself
            Controls.Connect(positive, action, 2);
            action.AddCompositeBinding("1DAxis").With("Negative", gamepadNegative).With("Positive", gamepadPositive);
            return action;
        }
    }
}
