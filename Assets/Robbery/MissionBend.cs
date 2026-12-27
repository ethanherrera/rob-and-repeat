using UnityEngine;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    // The district plan stays fixed. Each shop simulates in its authored coordinate frame.
    internal sealed partial class MissionBend : MonoBehaviour
    {
        internal static readonly Vector3 Offset = new(-46,0,67.2f);
        internal static readonly Vector3 BankEntrance = Offset+new Vector3(88,0,-85.5f);
        internal static readonly Vector3 Parking = Offset+new Vector3(51.6f,0,-116);
        internal static readonly Vector3 Garden = Offset+new Vector3(208.6f,0,-26.3f);

        [System.Serializable]
        struct Solid
        {
            public float x,y,z,w,d,h,yaw;
            public bool cover;
        }

        [System.Serializable]
        sealed class Layout
        {
            public Solid[] solids;
        }

        Material[] paints;
        Transform streets;
        readonly Store[] shops=new Store[3];
        readonly Transform[] sites=new Transform[3];
        int current;
        internal GameSession.Job Building { get; private set; }
        internal Store Active => shops[current];
        internal Vector3 CityPoint(Vector3 world) => streets.InverseTransformPoint(world);
        internal Vector3 WorldPoint(Vector3 city) => streets.TransformPoint(city);
        internal float Heading(float yaw) => yaw-streets.eulerAngles.y;

        // Smaller destinations share the city response and its coordinates but
        // don't instantiate San Rosario scenery, shops, bank or street portals.
        internal Transform VenueRoot { get; private set; }
        Vector3 venueApproach;
        internal Store OpenVenue(Transform world,Vector3 approach)
        {
            VenueRoot=streets=world;
            venueApproach=Flat(approach);
            Physics.SyncTransforms();
            Routes=new CityRoutes(world);
            return shops[0]=gameObject.AddComponent<Store>();
        }

        internal Store BuildShops()
        {
            void Add(int index,GameSession.Job job,Vector3 entrance,float heading)
            {
                Building=job;
                var pose=sites[index]=new GameObject(job+" site").transform;
                pose.SetParent(streets,false);
                pose.localRotation=Quaternion.Euler(0,heading,0);
                pose.localPosition=entrance+pose.localRotation*Vector3.forward*4.8f;
                var shop=shops[index]=gameObject.AddComponent<Store>();
                shop.AttachSite(pose);
            }
            Add(0,GameSession.Job.Corner,Vector3.back*4.8f,0);
            Add(1,GameSession.Job.Market,Offset+new Vector3(164.5f,0,-56.6f),180);
            var angle=Quaternion.Euler(0,-.374f*Mathf.Rad2Deg,0);
            Add(2,GameSession.Job.Royale,Offset+new Vector3(76.9f,0,-79.1f)+
                angle*new Vector3(46.2f,0,7.8f),-.374f*Mathf.Rad2Deg);
            Physics.SyncTransforms();
            ResistanceDirector.Cast(shops[1],shops[2],new System.Random(System.Guid.NewGuid().GetHashCode()));
            Routes=new CityRoutes(streets,shops,barrier);
            shops[0].BuildBankRoster();
            BuildPerimeters();
            return Active;
        }

        // Rebase well outside the doorway. Keep every room instantiated, including dropped
        // items and opened doors. A 21 m radius leaves a gap between activation zones.
        internal bool Approach(CharacterController body,ref float yaw)
        {
            var city=CityPoint(body.transform.position);
            var local=city-BankEntrance;
            bool bank=Mathf.Abs(local.x)<14 && local.z<5 && local.z> -31;
            shops[0].EnterBank(bank);
            for (int i=0;i<sites.Length;i++)
            {
                if (i==current || (bank ? i!=0 : (city-sites[i].localPosition).sqrMagnitude>21*21)) continue;
                Active.StopDial();
                Active.StopTaser();
                var bearing=Heading(yaw);
                current=i;
                var rotation=Quaternion.Inverse(sites[i].localRotation);
                body.enabled=false;
                streets.SetPositionAndRotation(rotation * -sites[i].localPosition,rotation);
                yaw=bearing+streets.eulerAngles.y;
                body.transform.SetPositionAndRotation(WorldPoint(city),Quaternion.Euler(0,yaw,0));
                body.enabled=true;
                Physics.SyncTransforms();
                return true;
            }
            return false;
        }

        internal void TickOtherAlarms(float dt)
        {
            foreach (var shop in shops)
                if (shop!=Active) shop.AdvanceRemote(dt);
        }

        internal Vector3 Spawn { get; private set; }
        internal Vector3 Extraction { get; private set; }
        internal string ExitName => Extraction==Parking ? "Parking exit" : "Garden path exit";

        internal bool AtExit(Vector3 position) => JobTravel.AtExit(position,Extraction);

        void Awake()
        {
            if (GameSession.MapIndex>=0) return;
            streets=new GameObject("San Rosario").transform;
            // Keep the lighting direction fixed relative to the streets as the shop frame changes.
            foreach (var light in FindObjectsByType<Light>())
                if (light.type==LightType.Directional) light.transform.SetParent(streets,true);
            var site=Instantiate(Resources.Load<GameObject>("MissionBend"),streets,false);
            site.transform.position=Offset;
            (Spawn,Extraction)=JobTravel.AssignEnds(Parking,Garden,Random.Range(0,2));
            site.transform.Find(Spawn==Parking ? "Parking Exit" : "Garden Exit").gameObject.SetActive(false);
            paints=Store.ApplyPaints(site.transform);
            BuildBank(site.transform);
            var layout=JsonUtility.FromJson<Layout>(Resources.Load<TextAsset>("MissionBendCollision").text);
            foreach (var part in layout.solids)
            {
                var collider=new GameObject("District solid").AddComponent<BoxCollider>();
                collider.transform.SetParent(site.transform,false);
                collider.transform.SetPositionAndRotation(Offset+new Vector3(part.x,part.y,part.z),Quaternion.Euler(0,part.yaw,0));
                collider.size=new Vector3(part.w,part.h,part.d);
                if (part.cover) collider.gameObject.AddComponent<CoverSurface>();
            }
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.73f,.74f,.79f);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=48;
            RenderSettings.fogEndDistance=182;
            RenderSettings.fogColor=new Color32(193,202,211,255);
        }

        RenderTexture radar;
        internal RenderTexture Radar(Texture2D plan,Vector2 center,float span)
        {
            if (!radar) radar=new RenderTexture(256,256,0) { name="San Rosario compass" };
            var size=new Vector2(span/340,span/260);
            var previous=RenderTexture.active;
            Graphics.Blit(plan,radar,size,center-size*.5f);
            RenderTexture.active=previous;
            return radar;
        }

        void OnDestroy()
        {
            if (sealInk) Destroy(sealInk);
            if (radar) Destroy(radar);
            if (paints!=null) foreach (var paint in paints) Destroy(paint);
        }
    }
}
