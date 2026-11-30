// Keys follow the original game: X fly, B phone, P or Esc pause, 1 / 3 first / third person, Q draw or holster,
// 2 and 4-9 guns, R reload, J punch, K kick, G use, T leave a ride, O VIP office (Shift+O Skydeck), M map.
// All player input through the Input System: keyboard + mouse and gamepad, rebindable at runtime.
// Bindings are saved to PlayerPrefs ("bindings") as JSON overrides, so the Settings menu can change them.
using UnityEngine;
using UnityEngine.InputSystem;

namespace ScallywagNights.Player
{
    public static class GameInput
    {
        public static InputActionAsset Asset { get; private set; }
        public static InputAction Move, Look, Jump, Sprint, Crouch, Fire, Aim, Reload, Interact, NextWeapon, PrevWeapon, ToggleView, Phone, Map, Pause, Fly, Descend, Vehicle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Asset = null; }

        public static void Ensure()
        {
            if (Asset != null) return;
            Asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var m = Asset.AddActionMap("Player");
            Move = m.AddAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Move.AddBinding("<Gamepad>/leftStick");
            Look = m.AddAction("Look", InputActionType.Value);
            Look.AddBinding("<Mouse>/delta");
            Look.AddBinding("<Gamepad>/rightStick").WithProcessor("scaleVector2(x=12,y=9)");
            Jump = m.AddAction("Jump", InputActionType.Button, "<Keyboard>/space"); Jump.AddBinding("<Gamepad>/buttonSouth");
            Sprint = m.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift"); Sprint.AddBinding("<Gamepad>/leftStickPress");
            Crouch = m.AddAction("Crouch", InputActionType.Button, "<Keyboard>/c"); Crouch.AddBinding("<Gamepad>/buttonEast");
            Fire = m.AddAction("Fire", InputActionType.Button, "<Mouse>/leftButton"); Fire.AddBinding("<Gamepad>/rightTrigger");
            Aim = m.AddAction("Aim", InputActionType.Button, "<Mouse>/rightButton"); Aim.AddBinding("<Gamepad>/leftTrigger");
            Reload = m.AddAction("Reload", InputActionType.Button, "<Keyboard>/r"); Reload.AddBinding("<Gamepad>/buttonWest");
            Interact = m.AddAction("Interact", InputActionType.Button, "<Keyboard>/g"); Interact.AddBinding("<Keyboard>/e"); Interact.AddBinding("<Gamepad>/buttonNorth");
            NextWeapon = m.AddAction("NextWeapon", InputActionType.Button, "<Keyboard>/rightBracket"); NextWeapon.AddBinding("<Gamepad>/rightShoulder");
            PrevWeapon = m.AddAction("PrevWeapon", InputActionType.Button, "<Keyboard>/leftBracket");
            PrevWeapon.AddBinding("<Gamepad>/leftShoulder");
            ToggleView = m.AddAction("ToggleView", InputActionType.Button, "<Keyboard>/v"); ToggleView.AddBinding("<Gamepad>/rightStickPress");
            Phone = m.AddAction("Phone", InputActionType.Button, "<Keyboard>/b"); Phone.AddBinding("<Gamepad>/dpad/up");
            Map = m.AddAction("Map", InputActionType.Button, "<Keyboard>/m"); Map.AddBinding("<Gamepad>/select");
            Pause = m.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape"); Pause.AddBinding("<Keyboard>/p"); Pause.AddBinding("<Gamepad>/start");
            Fly = m.AddAction("Fly", InputActionType.Button, "<Keyboard>/x");
            Fly.AddBinding("<Gamepad>/dpad/down");
            Vehicle = m.AddAction("Vehicle", InputActionType.Button, "<Keyboard>/f");
            Vehicle.AddBinding("<Gamepad>/dpad/right");
            Descend = m.AddAction("Descend", InputActionType.Button, "<Keyboard>/leftCtrl"); Descend.AddBinding("<Keyboard>/c");
            var saved = PlayerPrefs.GetString("bindings", "");
            if (!string.IsNullOrEmpty(saved)) Asset.LoadBindingOverridesFromJson(saved);
            Asset.Enable();
        }

        public static Vector2 ReadLookDelta(float deltaTime)
        {
            var delta = Look.ReadValue<Vector2>();
            // Mouse delta is already per frame. Stick deflection represents a rate.
            return Look.activeControl?.device is Gamepad ? delta * (deltaTime * 60f) : delta;
        }

        public static void SaveBindings() { PlayerPrefs.SetString("bindings", Asset.SaveBindingOverridesAsJson()); PlayerPrefs.Save(); }
    }
}
