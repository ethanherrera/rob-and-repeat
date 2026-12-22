using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    internal enum BulletSurface { Stone, Metal, Wood, Glass }

    // A bounded, single-draw mesh. Marks follow the collider without adding physics objects.
    internal sealed class BulletImpacts : MonoBehaviour
    {
        struct Mark
        {
            public Transform target;
            public Vector3 point, normal;
            public float time, angle;
            public BulletSurface surface;
        }

        const int Capacity=48;
        readonly Mark[] marks=new Mark[Capacity];
        readonly List<Vector3> vertices=new(8192);
        readonly List<Color32> colors=new(8192);
        readonly List<int> triangles=new(8192);
        int next;
        float animateUntil;
        bool dynamicLastFrame;
        readonly Matrix4x4[] anchors=new Matrix4x4[Capacity];
        Mesh mesh;
        Material material;
        GameObject batch;

        internal static BulletSurface Classify(string name) => name switch
        {
            "Window" or "Coolers" => BulletSurface.Glass,
            "Counter" or "StaffDoor collision" or "Desk" or "SafeStand" or "Royale writing desk"
                or "BananaDesk(Clone)" => BulletSurface.Wood,
            "Shutter" or "Shelves" or "Till base" or "Till body" or "Keypad" or "Display" or "Drawer front"
                or "Cash tray" or "Parking lamp" or "Street lamp" or "Door collision" or "Safe back"
                or "Safe side" or "Safe panel" or "StockRack" or "Radiator" or "FilingCabinet"
                or "Hard Co. storage chest" => BulletSurface.Metal,
            _ => BulletSurface.Stone
        };

        internal static void Hit(GameObject owner,RaycastHit hit,BulletSurface? surface=null)
        {
            var col=hit.collider;
            if (!col || col is CharacterController || col.name.EndsWith(" boundary") || col.TryGetComponent<DroppedItem>(out _)) return;
            if (!owner.TryGetComponent<BulletImpacts>(out var fx)) fx=owner.AddComponent<BulletImpacts>();
            var t=col.transform;
            // First-person props and the camera move with the viewer, never paint them.
            if (owner.TryGetComponent<Camera>(out _) && t.IsChildOf(owner.transform)) return;
            var kind=surface ?? Classify(col.name);
            fx.animateUntil=Time.time+.32f;
            fx.marks[fx.next]=new Mark {
                target=t, point=t.InverseTransformPoint(hit.point), normal=t.InverseTransformDirection(hit.normal),
                time=Time.time, angle=fx.next*2.39996f, surface=kind
            };
            fx.next=(fx.next+1)%Capacity;
            SpatialSound.PlayAt(CombatSounds.Surface(kind),hit.point);
        }

        void Awake()
        {
            batch=new GameObject("Bullet marks");
            mesh=new Mesh { name="Surface impacts" };
            mesh.MarkDynamic();
            batch.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=batch.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            // White default atlas gives depth-tested, unlit vertex colors.
            material=new Material(Resources.Load<Shader>("WorldText"));
            renderer.sharedMaterial=material;
        }

        void OnDestroy()
        {
            if (batch) Destroy(batch);
            if (mesh) Destroy(mesh);
            if (material) Destroy(material);
        }

        void Triangle(Vector3 a,Vector3 b,Vector3 c,Color32 color)
        {
            int i=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
            triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
        }

        void LateUpdate()
        {
            // Resting marks need no new geometry unless their drawer or door moves.
            bool animate=Time.time<animateUntil;
            bool rebuild=animate || dynamicLastFrame;
            dynamicLastFrame=animate;
            for (int i=0;i<marks.Length;i++)
            {
                var target=marks[i].target;
                var pose=target && target.gameObject.activeInHierarchy ? target.localToWorldMatrix : Matrix4x4.zero;
                if (anchors[i]==pose) continue;
                anchors[i]=pose;
                rebuild=true;
            }
            if (!rebuild) return;
            vertices.Clear(); colors.Clear(); triangles.Clear();
            foreach (var m in marks)
            {
                if (!m.target || !m.target.gameObject.activeInHierarchy) continue;
                var n=m.target.TransformDirection(m.normal);
                var p=m.target.TransformPoint(m.point)+n*.003f;
                var x=Vector3.Cross(Mathf.Abs(n.y)>.95f ? Vector3.right : Vector3.up,n).normalized;
                var y=Vector3.Cross(n,x);
                float age=Time.time-m.time;
                bool glass=m.surface==BulletSurface.Glass;
                bool metal=m.surface==BulletSurface.Metal;
                bool wood=m.surface==BulletSurface.Wood;
                Color32 edge=glass ? new Color32(199,241,251,235) : metal ? new Color32(218,220,208,255) :
                    wood ? new Color32(229,166,95,255) : new Color32(222,207,183,255);
                Color32 core=new(8,7,6,255);
                float life=Mathf.Clamp01(1f-age/.32f);
                for (int i=0;i<12;i++)
                {
                    const float step=Mathf.PI/6;
                    float a=m.angle+i*step;
                    var d=x*Mathf.Cos(a)+y*Mathf.Sin(a);
                    var e=x*Mathf.Cos(a+step)+y*Mathf.Sin(a+step);
                    float r=.062f+.014f*Mathf.Sin(i*5+m.angle);
                    var inner=d*.035f;
                    var nextInner=e*.035f;
                    var outer=d*r;
                    if (wood) outer+=x*Vector3.Dot(x,outer)*.65f;
                    Triangle(p,p+inner,p+nextInner,core);
                    Triangle(p+inner,p+outer,p+nextInner,edge);
                    var tangent=Vector3.Cross(n,d);
                    if (glass && i%2==0)
                    {
                        var bend=outer*1.7f+tangent*.022f;
                        Triangle(p+inner,p+bend,p+inner+tangent*.013f,edge);
                        Triangle(p+bend,p+outer*3.6f,p+bend+tangent*.009f,edge);
                    }
                    if (life<=0) continue;
                    float speed=1.65f+.85f*Mathf.Sin(a*5);
                    var center=p+(d*speed+n*.68f)*age+Vector3.down*(4f*age*age);
                    var side=tangent*((metal ? .016f : .029f)*life);
                    var tip=d*((metal ? .16f : wood ? .105f : .055f)*life);
                    Triangle(center-side,center+tip,center+side,metal ? new Color32(255,164,24,255) : edge);
                    if (metal)
                        Triangle(center-side*.55f,center+tip*.65f,center+side*.55f,new Color32(255,246,175,255));
                }
            }
            mesh.Clear();
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles,0);
        }
    }
}
