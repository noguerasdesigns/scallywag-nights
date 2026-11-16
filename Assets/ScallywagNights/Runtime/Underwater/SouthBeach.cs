using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ScallywagNights.World;

namespace ScallywagNights.Underwater
{
    internal sealed class SouthBeach : MonoBehaviour
    {
        [System.Serializable]
        internal sealed class ChartData
        {
            public string attribution;
            public float[] bounds, shoreline, arrival;
            public float cellSize;
            public CellInfo[] cells;
            public RoadData[] roads;
            public Landmark[] landmarks;
        }

        static ChartData data;
        static string Folder => Path.Combine(Application.streamingAssetsPath, "SouthBeach");
        internal static ChartData Data => data ??= JsonUtility.FromJson<ChartData>(
            File.ReadAllText(Path.Combine(Folder, "district.json")));

        readonly List<Material> owned = new();
        GeographicDistrict district;
        Texture2D patina;
        internal bool Ready { get; private set; }
        internal int Loaded => district ? district.Loaded : 0;

        internal static Vector3 Dock(SeaSettlement site) =>
            site.Floor + new Vector3(Data.arrival[0], .7f, Data.arrival[1]);

        internal IEnumerator Build(SeaSettlement site)
        {
            var chart = Data;
            var art = WorldAssets.Instance;
            var palette = new Material[10];
            patina = MakePatina();
            palette[0] = Tint("Biscayne and Atlantic seabed", new(.023f,.09f,.15f));
            palette[2] = Tint("Submerged sand and limestone", new(.045f,.16f,.20f));
            palette[3] = Tint("Ocean Drive and street pavement", new(.065f,.25f,.29f));
            palette[4] = Tint("Flooded sidewalks", new(.13f,.35f,.33f));
            palette[6] = Tint("Waterlogged Art Deco masonry", new(.16f,.31f,.32f));
            palette[7] = Tint("South Beach rooftops", new(.18f,.31f,.35f));
            palette[8] = Tint("Faded Art Deco cornices", new(.32f,.59f,.53f));
            palette[9] = Tint("Submerged parks and beach", new(.10f,.25f,.20f));
            district = gameObject.AddComponent<GeographicDistrict>();
            foreach (int kind in new[] { 0, 2, 3, 6, 7 })
            {
                palette[kind].SetTexture("_UnlitColorMap",patina);
                palette[kind].SetTextureScale("_UnlitColorMap", Vector2.one * (kind == 6 ? .34f : .75f));
            }
            district.Configure(chart.cells,Path.Combine(Folder,"cells"),chart.cellSize,palette,false);
            district.Focus(Dock(site));
            float until = Time.unscaledTime + 14f;
            while (!district.HasCell(Dock(site)) && Time.unscaledTime < until) yield return null;
            Physics.SyncTransforms();
            Ready = Physics.Raycast(Dock(site) + Vector3.up * 2, Vector3.down, 4f,
                Player.PlayerCamera.WorldMask, QueryTriggerInteraction.Ignore);
            if (!Ready) yield break;
            var dock = new GameObject("Ocean Drive submarine beacon").transform;
            dock.SetParent(transform, true);
            dock.position = Dock(site);
            for (int side = -1; side <= 1; side += 2)
                SkydeckDestinations.Box(dock,"Transit light",new(side * 1.5f,1.4f,0),new(.2f,3f,.2f),art.neonCyan,art,false);
            SkydeckDestinations.Box(dock,"Transit light",new(0,2.9f,0),new(3.15f,.18f,.3f),art.neonCyan,art,false);
        }

        internal bool Supports(Vector3 at) => district && district.HasCell(at);

        internal void Focus(Vector3 player) { if (district) district.Focus(player); }

        Material Tint(string name, Color color)
        {
            var material = new Material(WorldAssets.Instance.neonCyan) { name = name };
            material.SetColor("_UnlitColor",color);
            owned.Add(material);
            return material;
        }

        static Texture2D MakePatina()
        {
            const int size=96;
            var map=new Texture2D(size,size,TextureFormat.RGBA32,true)
                { name="South Beach salt and silt", wrapMode=TextureWrapMode.Repeat, filterMode=FilterMode.Trilinear };
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=x*Mathf.PI*2f/size, v=y*Mathf.PI*2f/size;
                float silt=Mathf.Sin(2*u+Mathf.Sin(3*v)*1.7f)*Mathf.Sin(2*v-u);
                float grain=Mathf.Sin(27*u+19*v)*Mathf.Sin(38*u-31*v);
                byte tone=(byte)Mathf.RoundToInt(192+silt*36+grain*16);
                pixels[y*size+x]=new Color32(tone,tone,tone,255);
            }
            map.SetPixels32(pixels);
            map.Apply(true,true);
            return map;
        }

        void OnDestroy()
        {
            foreach (var material in owned) Destroy(material);
            if(patina) Destroy(patina);
        }
    }
}
