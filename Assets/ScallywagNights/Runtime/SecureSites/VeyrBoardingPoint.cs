using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Player;
using ScallywagNights.World;

namespace ScallywagNights.SecureSites
{
    // Authored at the beam landing point of an existing ship. The assigned exterior
    // must resolve before the locator can grant access.
    public sealed class VeyrBoardingPoint : MonoBehaviour
    {
        [SerializeField] VeyrShip ship;
        [SerializeField] GameObject shipExterior;
        [SerializeField] GameObject activeBeam;
        [SerializeField, Range(1, 7)] float radius=3.2f;
        internal VeyrShip Ship => ship;
        internal bool Available => isActiveAndEnabled && shipExterior && shipExterior.activeInHierarchy &&
            (uint)ship < SecureSiteManager.ShipNames.Length;
        internal float AdmissionRadiusSquared => radius*radius;
        string prompt;
        internal static int ActiveLocators { get; private set; }
        void OnEnable() { if (shipExterior) ActiveLocators++; }


        void Update()
        {
            var game=GameBootstrap.Instance;
            var manager=SecureSiteManager.Instance;
            var player=game ? game.Player : null;
            bool close=Available && manager && player &&
                !SecureSiteManager.Inside && !player.Frozen && !player.InputLocked &&
                Cursor.lockState==CursorLockMode.Locked &&
                (player.transform.position-transform.position).sqrMagnitude<=AdmissionRadiusSquared;
            if (prompt!=null && GameState.Prompt==prompt) GameState.Prompt="";
            prompt=null;
            if (!close) return;
            bool clear=VeyrAuthorization.Allows(player.GetComponent<Actor>());
            prompt=clear ? $"E / Y · Transport to {SecureSiteManager.ShipNames[(int)ship]}" :
                "Veyr barrier · Signature not authorized";
            if (string.IsNullOrEmpty(GameState.Prompt)) GameState.Prompt=prompt;
            if (clear && GameInput.Interact.WasPressedThisFrame()) manager.TryBeam(this,player);
        }

        internal void SetBeam(bool active)
        {
            if (activeBeam) activeBeam.SetActive(active);
        }

        void OnDisable()
        {
            if (shipExterior) ActiveLocators=Mathf.Max(0,ActiveLocators-1);
            if (prompt!=null && GameState.Prompt==prompt) GameState.Prompt="";
        }
    }
}
