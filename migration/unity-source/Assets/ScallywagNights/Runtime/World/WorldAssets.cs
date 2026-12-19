// References to imported art the runtime needs (filled by the editor setup), kept in Resources so builds include them.
using UnityEngine;

namespace ScallywagNights.World
{
    [CreateAssetMenu(menuName = "Scallywag Nights/World Assets")]
    public class WorldAssets : ScriptableObject
    {
        public GameObject tower;            // Scallywag Tower with the Skydeck (models/cyber/tower.glb)
        public GameObject hoverCar;         // av_body from models/cyber/cars.glb
        public GameObject policeMech, policeDrone, helicopter;
        public Mesh lampPole, lampHead;
        public Material lampPoleMat, lampHeadMat;
        public Material[] carLiveries;      // paint variants for traffic
        public Material policeLivery, glassOpaque, cabLivery, headlight, taillight, hoverGlow;
        public Mesh palm, signalPole, cube;
        public Material palmTrunk, palmFrond, signalRed, signalAmber, signalGreen, signalOff;
        public Material hologram, beam;
        public Material storeGlass, storeFloor, storeCeiling, storeTrim, storePanel;
        public Material[] storeWalls, storeGoods;
        public Material towerGlass, portWall, portRoof, portBlue, containerA, containerB, containerC, concrete, metalDark, neonPink, neonCyan, floorDance;

        static WorldAssets instance;
        public static WorldAssets Instance => instance != null ? instance : (instance = Resources.Load<WorldAssets>("WorldAssets"));
    }
}
