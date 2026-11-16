using System;
using System.Collections;
using UnityEngine;
using ScallywagNights.Game;
using ScallywagNights.Player;
using ScallywagNights.World;

namespace ScallywagNights.Underwater
{
    internal sealed class SeaDwellerCityManager : MonoBehaviour
    {
        internal static SeaDwellerCityManager Instance { get; private set; }
        internal static bool Away => Instance && Instance.site != null;
        internal static bool ControlsSwimming(PlayerController player) =>
            Away && Instance.ContainsPlayer(player);

        internal static SeaSettlement CurrentSite => Away ? Instance.site : null;
        internal static Vector2? SurfaceAirlock => Instance ? ShoreAnchor : null;

        static readonly Vector2 ShoreAnchor = new(3425,700);
        static readonly Vector3 PocketReturn = new(0,1,-33);
        SeaSettlement site;
        GameObject city, access;
        SeaCityLife life;
        SouthBeach drownedDistrict;
        ConcordSecurityGate security;
        PlayerController swimmer;
        Vector3 shore, arrivalRecovery;
        float shoreYaw, nextAdmission;
        bool transferring;
        string prompt;

        void Awake() => Instance=this;

        void Update()
        {
            var game=GameBootstrap.Instance;
            if(!game || !game.Player || !game.City || Story.MainMenu.Open) return;
            var player=game.Player;
            if(transferring) return;
            if(site!=null && !ContainsPlayer(player))
            {
                Retire();
                return;
            }
            if(site==null) DiscoverAccess(player,game.City);
            if (drownedDistrict) drownedDistrict.Focus(player.transform.position);
            if(player.Frozen || player.InputLocked || Cursor.lockState!=CursorLockMode.Locked)
            {
                Offer(null);
                return;
            }
            var p=player.transform.position;
            if(site==null)
            {
                if(access && (shore-p).sqrMagnitude<4.5f*4.5f)
                {
                    Offer("E / Y · Dive through the Rivermouth airlock");
                    if(GameInput.Interact.WasPressedThisFrame())
                    {
                        shoreYaw=player.Yaw;
                        StartCoroutine(Travel(player,SeaSettlement.Chart[0]));
                    }
                }
                else Offer(null);
                return;
            }

            if (site.IsSouthBeach)
            {
                var dock = SouthBeach.Dock(site);
                bool near = (p - dock).sqrMagnitude < 4.5f * 4.5f;
                var service = !near && life ? life.Interact(p,GameInput.Interact.WasPressedThisFrame()) : null;
                Offer(near ? "E / Y · Board submarine to Rivermouth" : service);
                if (near && GameInput.Interact.WasPressedThisFrame())
                    StartCoroutine(Travel(player, SeaSettlement.Chart[0]));
                return;
            }

            // All routes have named stations and explicit controlled deep-water transfers.
            for(int i=0;i<SeaSettlement.Chart.Length;i++)
            {
                var berth=site.Berth(i);
                if((p-berth).sqrMagnitude>2.15f*2.15f) continue;
                var destination=SeaSettlement.Chart[i];
                Offer(destination==site ? "E / Y · Return to the Miami waterfront" : "E / Y · Board submarine to "+destination.Name);
                if(GameInput.Interact.WasPressedThisFrame()) StartCoroutine(Travel(player,destination==site?null:destination,berth));
                return;
            }
            bool pressed=GameInput.Interact.WasPressedThisFrame();
            var checkpoint=security ? security.Interact(p,pressed) : null;
            Offer(checkpoint ?? (life ? life.Interact(p,pressed) : null));
        }

        void DiscoverAccess(PlayerController player,CityStreamer streamer)
        {
            Vector3 target=new(ShoreAnchor.x,0,ShoreAnchor.y);
            if(access || Time.unscaledTime<nextAdmission ||
                (target-player.transform.position).sqrMagnitude>350*350 || !streamer.HasGroundNear(target)) return;
            nextAdmission=Time.unscaledTime+2;
            // Keep the console on a supported bayfront parcel, away from existing walls,
            // routes, and the flood-gate controller. An unsupported parcel stays closed.
            if(!Physics.Raycast(target+Vector3.up*2,Vector3.down,out var hit,3.5f,
                PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore) ||
                !hit.collider.name.StartsWith("Land ",StringComparison.Ordinal) ||
                hit.normal.y<.93f) return;
            shore=hit.point+Vector3.up*.12f;
            if(Physics.CheckCapsule(shore+Vector3.up*.36f,shore+Vector3.up*1.4f,.33f,
                PlayerCamera.WorldMask,QueryTriggerInteraction.Ignore)) return;
            access=new GameObject("Rivermouth waterfront airlock");
            access.transform.SetParent(transform,false);
            access.transform.position=shore;
            var art=WorldAssets.Instance;
            Prop(access.transform,new Vector3(0,.24f,1.5f),new Vector3(3,.5f,1.4f),art.metalDark);
            for(int i=-1;i<=1;i+=2)
            {
                Prop(access.transform,new Vector3(i*1.3f,1.35f,1.7f),new Vector3(.28f,2.7f,.28f),art.metalDark);
                Prop(access.transform,new Vector3(i*1.3f,1.73f,1.53f),new Vector3(.17f,1.65f,.12f),art.neonCyan);
            }
            Prop(access.transform,new Vector3(0,2.55f,1.7f),new Vector3(2.7f,.23f,.25f),art.neonCyan);
        }

        static void Prop(Transform parent,Vector3 at,Vector3 size,Material material)
        {
            var item=new GameObject("Airlock marker").transform;
            item.SetParent(parent,false);
            item.localPosition=at;
            item.localScale=size;
            item.gameObject.AddComponent<MeshFilter>().sharedMesh=WorldAssets.Instance.cube;
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        }

        bool ContainsPlayer(PlayerController player)
        {
            return player==swimmer && (transferring || player.transform.position.x > 12000 && player.transform.position.y < -12);
        }

        internal Vector3 Confine(Vector3 point)
        {
            var horizontal=Vector3.ProjectOnPlane(point-site.Floor,Vector3.up);
            if (site.IsSouthBeach)
            {
                var b = SouthBeach.Data.bounds;
                horizontal.x = Mathf.Clamp(horizontal.x,b[0]+1,b[2]-1);
                horizontal.z = Mathf.Clamp(horizontal.z,b[1]+1,b[3]-1);
                return site.Floor + horizontal + Vector3.up * Mathf.Clamp(point.y-site.Floor.y,-1.65f,site.Depth-6f);
            }
            horizontal.x=Mathf.Clamp(horizontal.x,-site.Radius*1.06f,site.Radius*1.06f);
            horizontal.z=Mathf.Clamp(horizontal.z,-site.Radius*1.06f,site.Radius*1.06f);
            return site.Floor+horizontal+Vector3.up*Mathf.Clamp(point.y-site.Floor.y,.04f,Mathf.Min(150,site.Depth-20));
        }

        internal static Vector3 SavePosition(Vector3 normal) => Away && normal.x>12000 ? Instance.shore : normal;

        IEnumerator Travel(PlayerController player,SeaSettlement destination,Vector3? berth=null)
        {
            transferring=true;
            swimmer=player;
            player.Frozen=true;
            Offer(null);
            if(life && berth.HasValue) yield return life.Depart(player,berth.Value);
            if(!player) { Retire(); transferring=false; yield break; }
            if(destination==null)
            {
                GameState.ShowBanner("Returning to the waterfront",2f);
                // Stream the surface while the player is still safely held at depth.
                var staging=new GameObject("Waterfront streaming focus").transform;
                staging.position=shore;
                var streamer=GameBootstrap.Instance.City;
                streamer.focus=staging;
                float until=Time.unscaledTime+8;
                while(!streamer.HasGroundNear(shore) && Time.unscaledTime<until) yield return null;
                if(!streamer.HasGroundNear(shore))
                {
                    streamer.focus=player.transform;
                    Destroy(staging.gameObject);
                    transferring=false;
                    player.Frozen=false;
                    GameState.ShowBanner("Waterfront unloading · try again",3f);
                    yield break;
                }
                player.Teleport(shore,shoreYaw);
                streamer.focus=player.transform;
                Destroy(staging.gameObject);
                Retire();
                player.Frozen=false;
                transferring=false;
                yield break;
            }

            GameState.ShowBanner("Pressure transfer · "+destination.Name,3f);
            var incoming = new GameObject("SeaDweller · " + destination.Name);
            incoming.transform.SetParent(transform,false);
            incoming.transform.position=destination.Floor;
            var south = destination.IsSouthBeach ? incoming.AddComponent<SouthBeach>() : null;
            if (south)
            {
                yield return south.Build(destination);
                if (!south.Ready)
                {
                    Destroy(incoming);
                    transferring = false;
                    if (player) player.Frozen = false;
                    GameState.ShowBanner("South Beach docking route unavailable", 4f);
                    yield break;
                }
            }
            if(city)
            {
                city.SetActive(false);
                Destroy(city);
            }
            city=incoming;
            site=destination;
            drownedDistrict=south;
            life=null;
            security=null;
            if (!south)
            {
                var builder=city.AddComponent<SeaCityBuilder>();
                yield return builder.Build(site);
                security=builder.Security;
            }
            Physics.SyncTransforms();
            if(!player) { Retire(); transferring=false; yield break; }
            arrivalRecovery=site.Arrival;
            var environment=city.AddComponent<SeaEnvironment>();
            environment.Setup(site,player.transform);
            life=city.AddComponent<SeaCityLife>();
            if (south) life.SetupHistoric(site,south);
            else life.Setup(site);
            player.Teleport(arrivalRecovery,0);
            player.Frozen=false;
            transferring=false;
            GameState.ShowBanner(site.Name+" · "+site.Region+" · "+site.Depth+" m",5);
        }

        void Offer(string next)
        {
            if(prompt!=null && GameState.Prompt==prompt) GameState.Prompt="";
            prompt=next;
            if(next!=null && string.IsNullOrEmpty(GameState.Prompt)) GameState.Prompt=next;
        }

        void Retire()
        {
            if(city)
            {
                city.SetActive(false);
                Destroy(city);
            }
            city=null;
            site=null;
            life=null;
            drownedDistrict=null;
            security=null;
            swimmer=null;
            Offer(null);
        }

        void OnDestroy() { if(Instance==this) Instance=null; }

        // Editor bridge diagnostics are read only. Gameplay still uses the airlock and berth actions.
        public static string Status()
        {
            if(!Instance) return "SeaDweller runtime unavailable";
            var m=Instance;
            return m.site==null
                ? $"Surface, Rivermouth access admitted={m.access != null}, console={m.shore}"
                : $"{m.site.Name}, depth={m.site.Depth}, loading={m.transferring}, meshes={m.city.GetComponentsInChildren<MeshFilter>().Length}, population={m.life?.Population}, vessels={m.life?.Vessels}";
        }
    }
}
