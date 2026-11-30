// The infinity pool: a mosaic basin 26 x 20 m, 1.4 m deep, its east edge a weir that spills into a trough over the
// city; a sun shelf of in-water loungers along the west side, a bench step down to the deep water; underwater light
// lines and moving caustics; animated water. Anyone can walk in and swim (PoolSwim).
using System.Collections.Generic;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Player;
using V = ScallywagNights.World.VenueKit;
using K = ScallywagNights.World.OfficeKit;

namespace ScallywagNights.World
{
    internal sealed partial class SkydeckVenue
    {
        Material water;
        void Pool()
        {
            var p = Group("Infinity pool", Vector3.zero);
            // basin walls (inward faces), floor, the sun shelf and its bench steps
            var ring = V.RoundedRect(PoolX0 - .4f, PoolZ0 - .4f, 39.9f, PoolZ1 + .4f, 1.9f, 6, true, false);
            Sh(p, "Pool walls", V.Prism("pool walls", ring, new List<List<Vector2>> { poolHole }, PoolFloor - .1f, -.005f, false, false, true), V.Mosaic, Vector3.zero, null, null, true);
            var basin = V.RoundedRect(PoolX0, PoolZ0, 38.0f, PoolZ1, 1.5f, 6, true, false);
            Sh(p, "Pool floor", V.Prism("pool floor", basin, null, PoolFloor - .1f, PoolFloor, true, false, false), V.Mosaic, Vector3.zero, null, null, true);
            Bx(p, "Sun shelf", new Vector3((PoolX0 + ShelfX) / 2, (PoolFloor + ShelfY) / 2, (PoolZ0 + PoolZ1) / 2), new Vector3(ShelfX - PoolX0, ShelfY - PoolFloor, PoolZ1 - PoolZ0), V.Mosaic, 0, true);
            Bx(p, "Shelf entry step", new Vector3(PoolX0 + .3f, -.16f, (PoolZ0 + PoolZ1) / 2), new Vector3(.6f, .02f, PoolZ1 - PoolZ0 - 3.2f), V.Mosaic, 0, true);
            float[] stepY = { -.72f, -1.12f };
            for (int i = 0; i < stepY.Length; i++)
                Bx(p, "Bench step", new Vector3(ShelfX + .25f + i * .5f, (PoolFloor + stepY[i]) / 2, (PoolZ0 + PoolZ1) / 2), new Vector3(.5f, stepY[i] - PoolFloor, PoolZ1 - PoolZ0), V.Mosaic, 0, true);
            // the weir on the east edge and the trough beyond it
            Bx(p, "Weir", new Vector3(38.1f, (PoolFloor - .1f + WaterY) / 2, (PoolZ0 + PoolZ1) / 2), new Vector3(.2f, WaterY - PoolFloor + .1f, PoolZ1 - PoolZ0), K.Marble, 0, true);
            Bx(p, "Trough floor", new Vector3(38.85f, -.5f, (PoolZ0 + PoolZ1) / 2), new Vector3(1.3f, .1f, PoolZ1 - PoolZ0), V.Mosaic, 0, true);
            // coping: a thin black-stone lip round the pool with a gold underlight on the deck side
            var cope = V.RoundedRect(PoolX0 - .35f, PoolZ0 - .35f, 39.5f, PoolZ1 + .35f, 1.85f, 6, true, false);
            Sh(p, "Coping", V.Prism("coping", cope, new List<List<Vector2>> { V.RoundedRect(PoolX0, PoolZ0, 39.5f, PoolZ1, 1.5f, 6, true, false) }, -.02f, .015f), K.Marble, Vector3.zero);
            Sh(p, "Underwater light line", K.Tube("pool led", Lift(V.Offset(V.RoundedRect(PoolX0, PoolZ0, 38.0f, PoolZ1, 1.5f, 6, true, false), -.02f), 0), .02f, 6, true), V.Turquoise, new Vector3(0, -.55f, 0), null, null, false, false);
            // water: the pool, the spill sheet over the weir and the trough
            water = V.Water;
            var surface = Sh(p, "Water", V.Prism("water", V.RoundedRect(PoolX0 + .01f, PoolZ0 + .01f, 38.2f, PoolZ1 - .01f, 1.49f, 6, true, false), null, WaterY, WaterY, true, false, false), water, Vector3.zero, null, null, false, false);
            surface.gameObject.AddComponent<VipOffice.Keep>();
            var spill = Sh(p, "Spill sheet", K.Quad(PoolZ1 - PoolZ0, .42f), water, new Vector3(38.21f, -.24f, (PoolZ0 + PoolZ1) / 2), Quaternion.Euler(0, -90, 0), null, false, false);
            spill.gameObject.AddComponent<VipOffice.Keep>();
            var trough = Sh(p, "Trough water", V.Prism("trough water", new List<Vector2> { new(38.2f, PoolZ0), new(39.5f, PoolZ0), new(39.5f, PoolZ1), new(38.2f, PoolZ1) }, null, -.38f, -.38f, true, false, false), water, Vector3.zero, null, null, false, false);
            trough.gameObject.AddComponent<VipOffice.Keep>();
            // loungers set in the shallow water of the shelf, gold drink tables between them
            for (int i = 0; i < 6; i++)
            {
                float z = PoolZ0 + 1.8f + i * 3.15f;
                Lounger(p, "In-water lounger", new Vector3(PoolX0 + 1.75f, ShelfY, z), Quaternion.Euler(0, 90, 0), V.Ivory, true);
                if (i < 5) DrinkTable(p, new Vector3(PoolX0 + 1.75f, ShelfY, z + 1.58f), i);
            }
            // the swimmers' logic
            var swim = root.gameObject.AddComponent<PoolSwim>(); swim.venue = this;
        }
        void DrinkTable(Transform p, Vector3 at, int i)
        {
            Sh(p, "Drink table", K.Turned("gold drum", new[] { new Vector2(0, 0), new Vector2(.2f, 0), new Vector2(.2f, .55f), new Vector2(0, .55f) }, 28), V.Gold, at);
            K.Collider(p, at + Vector3.up * .27f, new Vector3(.4f, .55f, .4f));
            Sh(p, "Candle glass", K.Turned("candle glass", new[] { new Vector2(0, 0), new Vector2(.04f, 0), new Vector2(.04f, .1f), new Vector2(0, .1f) }, 14), K.Crystal, at + Vector3.up * .55f, null, null, false, false);
            Sh(p, "Candle", K.Turned("candle flame", new[] { new Vector2(0, 0), new Vector2(.02f, 0), new Vector2(.022f, .05f), new Vector2(0, .05f) }, 10), V.Candle, at + Vector3.up * .56f, null, null, false, false);
            if (i % 2 == 0) Champagne(p, at + new Vector3(.08f, .55f, .05f));
        }
        static void Champagne(Transform p, Vector3 at)
        {
            Sh(p, "Ice bucket", K.Turned("ice bucket", new[] { new Vector2(0, 0), new Vector2(.08f, 0), new Vector2(.1f, .2f), new Vector2(.105f, .21f), new Vector2(0, .21f) }, 24), K.Bronze, at);
            Sh(p, "Champagne", K.Turned("champagne bottle", new[] { new Vector2(0, 0), new Vector2(.04f, 0), new Vector2(.04f, .2f), new Vector2(.016f, .27f), new Vector2(.016f, .33f), new Vector2(0, .33f) }, 16), K.GreenGlass, at + new Vector3(0, .05f, 0), Quaternion.Euler(14, 0, 0));
            Sh(p, "Foil", K.Turned("champagne foil", new[] { new Vector2(0, .27f), new Vector2(.017f, .27f), new Vector2(.017f, .34f), new Vector2(0, .34f) }, 12), K.Brass, at + new Vector3(0, .05f, 0), Quaternion.Euler(14, 0, 0));
        }

        // inside the pool's deep water (x, z) and below the surface
        internal bool InPool(Vector3 world, out float depth)
        {
            var l = root.InverseTransformPoint(world); depth = WaterY - l.y;
            return l.x > PoolX0 + .2f && l.x < 38f && l.z > PoolZ0 + .2f && l.z < PoolZ1 - .2f && l.y < WaterY && l.y > PoolFloor - .5f;
        }
        internal float WaterLevel => root.position.y + WaterY;

        void AnimateWater()
        {
            if (!water) return; float t = Time.time;
            water.SetTextureOffset("_BaseColorMap", new Vector2(t * .021f + Mathf.Sin(t * .23f) * .05f, t * .013f));
            var mosaic = V.Mosaic; mosaic.SetTextureOffset("_EmissiveColorMap", new Vector2(Mathf.Sin(t * .11f) * .3f + t * .015f, Mathf.Cos(t * .09f) * .3f));
        }
    }

    // Swimming in the Skydeck pool: in deep water the player slows to a swim, the body lies level at the surface and
    // strokes (SwimPose); standing still they tread water upright, chest-deep. Out of the water everything returns.
    [DefaultExecutionOrder(150)]
    internal sealed class PoolSwim : MonoBehaviour
    {
        internal SkydeckVenue venue;
        PlayerController swimmer; Characters.SwimPose pose; float level, lie;
        void LateUpdate()
        {
            var gb = GameBootstrap.Instance; var pc = gb ? gb.Player : null;
            bool swimming = pc && venue && !pc.Flying && !pc.Frozen && venue.InPool(pc.transform.position, out float depth) && depth > .85f && !SeatInteraction.IsSeated(pc);
            if (swimming && swimmer != pc) Begin(pc);
            if (!swimming && swimmer) End();
            if (!swimmer || !swimmer.animator) return;
            venue.InPool(swimmer.transform.position, out float d);
            var cc = swimmer.GetComponent<CharacterController>(); var v = cc ? cc.velocity : Vector3.zero; v.y = 0;
            float moving = Mathf.Clamp01(v.magnitude / 1.2f);
            lie = Mathf.MoveTowards(lie, moving, Time.deltaTime * 1.6f);
            // upright and chest deep when treading; level at the surface when swimming
            float tread = d - 1.28f, stroke = d - .22f;
            level = Mathf.Lerp(tread, stroke, lie);
            var mt = swimmer.animator.transform;
            mt.localPosition = new Vector3(0, level, 0);
            mt.localRotation = Quaternion.Euler(Mathf.Lerp(0, 78, lie), 0, 0);
            if (pose) pose.enabled = lie > .2f;
        }
        void Begin(PlayerController pc)
        {
            if (swimmer) End();
            swimmer = pc; pc.Swimming = true; lie = 0;
            pose = pc.animator ? pc.animator.gameObject.AddComponent<Characters.SwimPose>() : null;
            GameState.ShowBanner("Swimming", 1.2f);
        }
        void End()
        {
            if (swimmer)
            {
                swimmer.Swimming = false;
                if (swimmer.animator) { swimmer.animator.transform.localPosition = Vector3.zero; swimmer.animator.transform.localRotation = Quaternion.identity; swimmer.animator.speed = 1; }
            }
            if (pose) Destroy(pose);
            swimmer = null; pose = null;
        }
        void OnDisable() => End();
    }
}
