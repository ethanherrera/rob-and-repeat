using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    // Impacts use the level's local space, including during district rebases.
    // No dependence on a particular job, its witnesses or its dispatcher.
    internal interface IImpactWorld
    {
        Transform EffectsRoot { get; }
        Transform View { get; }
        CharacterController Player { get; }
        bool ActorCollider(Collider body);
        float FloorLift(Vector3 point);
    }

    // Presentation only.
    internal sealed class BloodEffects : MonoBehaviour
    {
        struct Drop { internal Vector3 point,velocity; internal float life,radius,stainRadius; }
        struct Stain { internal Vector3 point,normal; internal float radius,born; }
        struct Source { internal CashierRagdoll body; internal Vector3 previous; internal float start,next; internal bool pooled,full; }
        readonly Drop[] drops=new Drop[96];
        readonly Stain[] stains=new Stain[256];
        readonly Source[] sources=new Source[16];
        readonly RaycastHit[] hits=new RaycastHit[16];
        readonly List<Vector3> vertices=new(5200);
        readonly List<Color32> colors=new(5200);
        readonly List<int> indices=new(14400);
        int cursor,mark,source;
        float animateUntil;
        IImpactWorld world;
        Mesh mesh;
        Material material;

        void Awake()
        {
            var batch=new GameObject("Blood stains");
            batch.transform.SetParent(transform,false);
            mesh=new Mesh { name="Blood" };
            mesh.MarkDynamic();
            batch.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=batch.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            material=new Material(Resources.Load<Shader>("WorldText"));
            renderer.sharedMaterial=material;
        }

        void OnDestroy() { Destroy(mesh); Destroy(material); }

        internal void Spill(IImpactWorld owner,Vector3 point,Vector3 direction,CashierRagdoll body)
        {
            world=owner;
            bool burst=body && body.BurstOrigin.HasValue;
            var origin=transform.InverseTransformPoint(burst ? body.BurstOrigin.Value : point);
            var forward=transform.InverseTransformDirection(direction);
            // Snapshot the setting so changing it mid-flight cannot resize an earlier hit.
            bool full=DisplaySettings.Gore==2;
            int count=full ? (burst ? 44 : body ? 36 : 24) : (burst ? 30 : body ? 26 : 15);
            for (int i=0;i<count;i++)
            {
                float a=cursor*2.39996f;
                float y=2f*(i+.5f)/count-1;
                float r=Mathf.Sqrt(1-y*y);
                var radial=new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
                drops[cursor]=new Drop { point=origin,life=1.3f,
                    radius=(burst ? .012f+.004f*(i%5) : .019f)*(full ? 1.6f : 1f),
                    stainRadius=(.024f+.012f*(cursor%4))*(full ? 1.55f : 1f),
                    velocity=burst ? radial*(2.2f+i%7*.54f)+forward*2.6f+Vector3.up*1.2f :
                        forward*(.25f+(i%9)*.37f)+new Vector3(Mathf.Cos(a),.55f+.9f*Mathf.Sin(3*a),Mathf.Sin(a))*1.15f };
                cursor=(cursor+1)%drops.Length;
            }
            if (body)
            {
                sources[source]=new Source {body=body,start=Time.time,next=Time.time+.7f,full=full};
                source=(source+1)%sources.Length;
            }
            enabled=true;
        }

        bool Surface(Vector3 from,Vector3 delta,float radius,bool pooling=false)
        {
            float range=delta.magnitude;
            int count=Physics.RaycastNonAlloc(transform.TransformPoint(from),transform.TransformDirection(delta),
                hits,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            int best=-1;
            for (int i=0;i<count;i++)
            {
                var h=hits[i];
                if (h.distance>range || h.rigidbody || h.collider is CharacterController ||
                    world.ActorCollider(h.collider)) continue;
                best=i;
                range=h.distance;
            }
            if (best<0) return false;
            var hit=hits[best];
            if (pooling && hit.normal.y<.8f) radius=.06f;
            // Floor colliders are below the visible tiles and rugs.
            float lift=hit.normal.y>.95f ? world.FloorLift(hit.point) : .004f;
            stains[mark]=new Stain {point=transform.InverseTransformPoint(hit.point+hit.normal*lift),
                normal=transform.InverseTransformDirection(hit.normal),radius=radius,born=Time.time};
            mark=(mark+1)%stains.Length;
            animateUntil=Time.time+6;
            return true;
        }

        void LateUpdate()
        {
            if (Time.deltaTime<=0) return;
            bool moving=false;
            vertices.Clear(); colors.Clear(); indices.Clear();
            for (int i=0;i<drops.Length;i++)
            {
                ref var d=ref drops[i];
                if (d.life<=0) continue;
                d.life-=Time.deltaTime;
                d.velocity+=Vector3.down*(9.81f*Time.deltaTime);
                var step=d.velocity*Time.deltaTime;
                if (Surface(d.point,step,d.stainRadius)) { d.life=0; continue; }
                d.point+=step;
                moving=true;
                Disc(d.point,-transform.InverseTransformDirection(world.View.forward),d.radius,i,0);
            }
            for (int i=0;i<sources.Length;i++)
            {
                ref var s=ref sources[i];
                if (!s.body) continue;
                if (Time.time-s.start>9) { s=default; continue; }
                moving=true;
                if (Time.time<s.next) continue;
                var p=transform.InverseTransformPoint(s.body.Center);
                bool first=!s.pooled;
                s.next=Time.time+.25f;
                if (!first && (s.previous-p).sqrMagnitude<.04f) continue;
                float radius=first ? (s.full ? .49f : .38f) : (s.full ? .1f : .085f);
                if (Surface(p+Vector3.up*.08f,Vector3.down*1.1f,radius,pooling:true))
                {
                    s.pooled=true;
                    s.previous=p;
                }
            }
            for (int i=0;i<stains.Length;i++)
            {
                ref var s=ref stains[i];
                if (s.radius<=0) continue;
                float age=Time.time-s.born;
                float spread=Mathf.SmoothStep(.48f,1,age/(s.radius>.1f ? 2.4f : .12f));
                Disc(s.point,s.normal,s.radius*spread,i,age);
            }
            mesh.Clear();
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            enabled=moving || Time.time<animateUntil;
        }

        void Disc(Vector3 p,Vector3 normal,float radius,int seed,float age)
        {
            var u=Vector3.Cross(normal,Mathf.Abs(normal.y)>.9f ? Vector3.right : Vector3.up).normalized;
            var v=Vector3.Cross(normal,u);
            int start=vertices.Count;
            int count=radius>.06f ? 16 : 7;
            byte red=(byte)Mathf.Lerp(174,94,age/6);
            vertices.Add(p); colors.Add(new Color32(red,10,18,241));
            for (int i=0;i<count;i++)
            {
                float a=i*2*Mathf.PI/count;
                var edge=u*Mathf.Cos(a)+v*Mathf.Sin(a)*.83f;
                vertices.Add(p+edge*(radius*(1+.12f*Mathf.Sin(seed+3*a)+.08f*Mathf.Cos(5*a))));
                colors.Add(new Color32((byte)(red*.74f),5,12,208));
                indices.Add(start); indices.Add(start+i+1); indices.Add(start+(i+1)%count+1);
            }
        }
    }
}
