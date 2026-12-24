using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceGame
{
    /// <summary>All player input in one place. Keyboard + mouse and gamepad.</summary>
    public static class GameInput
    {
        const float MouseSensitivity = 0.08f;   // degrees per pixel
        const float StickLookSpeed = 160f;      // degrees per second

        static InputActionMap map;
        static InputAction move, lookMouse, lookStick, sprint, jump, interact;
        static InputAction steerStick, throttle, strafeX, strafeY, roll, boost, allStop, freeLook, view, nextTarget, warp, land;
        static InputAction reel;
        static InputAction build, place, cancel, turn, paint, remove, undo, buildView, newShip, swap, pick;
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
        public static bool RemovePressed => remove.WasPressedThisFrame();
        public static bool RemoveHeld => remove.IsPressed();
        public static bool UndoPressed => undo.WasPressedThisFrame();
        public static bool BuildViewPressed => buildView.WasPressedThisFrame();
        public static bool SwapPressed => swap.WasPressedThisFrame();
        public static bool PickPressed => pick.WasPressedThisFrame();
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

            move = map.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            lookMouse = map.AddAction("Look Mouse", InputActionType.Value, "<Mouse>/delta");
            lookStick = map.AddAction("Look Stick", InputActionType.Value, "<Gamepad>/rightStick");
            sprint = Button("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            jump = Button("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            interact = Button("Interact", "<Keyboard>/f", "<Gamepad>/buttonWest");

            steerStick = map.AddAction("Steer", InputActionType.Value, "<Gamepad>/leftStick");
            throttle = Axis("Throttle", "<Keyboard>/s", "<Keyboard>/w", "<Gamepad>/leftTrigger", "<Gamepad>/rightTrigger");
            strafeX = Axis("Strafe X", "<Keyboard>/a", "<Keyboard>/d", "<Gamepad>/dpad/left", "<Gamepad>/dpad/right");
            strafeY = Axis("Strafe Y", "<Keyboard>/leftCtrl", "<Keyboard>/space", "<Gamepad>/dpad/down", "<Gamepad>/dpad/up");
            roll = Axis("Roll", "<Keyboard>/q", "<Keyboard>/e", "<Gamepad>/leftShoulder", "<Gamepad>/rightShoulder");
            boost = Button("Boost", "<Keyboard>/leftShift", "<Gamepad>/buttonSouth");
            allStop = Button("All Stop", "<Keyboard>/x", "<Gamepad>/buttonEast");
            freeLook = Button("Free Look", "<Mouse>/rightButton", "<Gamepad>/leftStickPress");
            view = Button("View", "<Keyboard>/v", "<Gamepad>/buttonNorth");
            nextTarget = Button("Next Target", "<Keyboard>/t", "<Gamepad>/rightStickPress");
            warp = Button("Warp", "<Keyboard>/r");
            Together(warp, "<Gamepad>/buttonSouth", "<Gamepad>/buttonNorth");
            land = Button("Land", "<Keyboard>/g");
            Together(land, "<Gamepad>/buttonSouth", "<Gamepad>/buttonEast");

            reel = Button("Reel In", "<Keyboard>/r", "<Gamepad>/buttonNorth");

            build = Button("Build", "<Keyboard>/b", "<Gamepad>/dpad/up");
            place = Button("Place", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            cancel = Button("Cancel", "<Mouse>/rightButton", "<Gamepad>/buttonEast");
            turn = Button("Turn", "<Keyboard>/r", "<Gamepad>/rightShoulder");
            paint = Button("Paint", "<Keyboard>/c", "<Gamepad>/leftShoulder");
            remove = Button("Remove", "<Keyboard>/x", "<Gamepad>/buttonNorth");
            undo = Button("Undo", "<Keyboard>/z", "<Gamepad>/dpad/down");
            buildView = Button("Build View", "<Keyboard>/tab", "<Gamepad>/buttonWest");
            newShip = Button("New Ship", "<Keyboard>/n");
            Together(newShip, "<Gamepad>/leftShoulder", "<Gamepad>/rightShoulder");
            swap = Button("Swap", "<Keyboard>/f", "<Gamepad>/leftStickPress");
            pick = Button("Pick", "<Mouse>/middleButton");
            wheel = map.AddAction("Wheel", InputActionType.Value, "<Mouse>/scroll/y");
            nextItem = Button("Next Item", "<Keyboard>/rightArrow", "<Gamepad>/dpad/right");
            previousItem = Button("Previous Item", "<Keyboard>/leftArrow", "<Gamepad>/dpad/left");
            nextGroup = Button("Next Group", "<Keyboard>/e", "<Gamepad>/rightStickPress");
            previousGroup = Button("Previous Group", "<Keyboard>/q");

            pause = Button("Pause", "<Keyboard>/escape", "<Gamepad>/start");
            help = Button("Help", "<Keyboard>/h", "<Gamepad>/select");

            map.Enable();
        }

        static InputAction Button(string name, params string[] bindings)
        {
            InputAction action = map.AddAction(name, InputActionType.Button);
            foreach (string binding in bindings) action.AddBinding(binding);
            return action;
        }

        static void Together(InputAction action, string held, string pressed) =>
            action.AddCompositeBinding("OneModifier").With("Modifier", held).With("Binding", pressed);

        static InputAction Axis(string name, params string[] negativePositivePairs)
        {
            InputAction action = map.AddAction(name, InputActionType.Value);
            for (int i = 0; i < negativePositivePairs.Length; i += 2)
                action.AddCompositeBinding("1DAxis")
                    .With("Negative", negativePositivePairs[i])
                    .With("Positive", negativePositivePairs[i + 1]);
            return action;
        }
    }
}
