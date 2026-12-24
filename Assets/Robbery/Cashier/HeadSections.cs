using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    // Split the actual variant (including hair and headwear) only on a Full-gore pistol kill.
    internal sealed class HeadSections : MonoBehaviour
    {
        readonly Mesh[] pieces=new Mesh[3];
        Material interior;
        internal Mesh Retained => pieces[2];

        void OnDestroy()
        {
            foreach (var mesh in pieces) if (mesh) Destroy(mesh);
            if (interior) Destroy(interior);
        }

        internal void Break(Transform head,Vector3 direction,Collider player,Transform owner)
        {
            var filter=head.GetComponent<MeshFilter>();
            var source=filter.sharedMesh;
            var face=head.GetComponent<MeshRenderer>();
            var colors=new List<Material>(face.sharedMaterials);
            interior=new Material(colors[0]) { color=new Color(.31f,.006f,.012f) };
            colors.Add(interior);
            var center=source.bounds.center;
            var up=head.InverseTransformDirection(Vector3.up);
            var side=head.InverseTransformDirection(Vector3.Cross(Vector3.up,direction));
            if (side.sqrMagnitude<.01f) side=head.InverseTransformDirection(owner.right);
            side.Normalize();
            var crown=new Plane(up+side*.18f,center+up*source.bounds.extents.magnitude*.05f);
            var cheek=new Plane(side-up*.2f,center);
            int Region(Vector3 p) => crown.GetSide(p) ? 0 : cheek.GetSide(p) ? 1 : 2;
            var verts=source.vertices;
            var surfaces=new int[source.subMeshCount][];
            for (int m=0;m<surfaces.Length;m++) surfaces[m]=source.GetTriangles(m);
            var children=head.GetComponentsInChildren<MeshRenderer>(true);
            var loose=new Transform[2];
            for (int i=0;i<3;i++)
            {
                var cut=pieces[i]=Slice(verts,surfaces,crown,cheek,i,center);
                if (i==2)
                {
                    filter.sharedMesh=cut;
                    face.SetSharedMaterials(colors);
                    continue;
                }
                var obj=new GameObject(i==0 ? "Crown" : "Side fragment");
                loose[i]=obj.transform;
                obj.layer=LayerMask.NameToLayer("Ignore Raycast");
                obj.transform.SetPositionAndRotation(head.position,head.rotation);
                obj.transform.localScale=head.lossyScale;
                obj.transform.SetParent(owner,true);
                obj.AddComponent<MeshFilter>().sharedMesh=cut;
                obj.AddComponent<MeshRenderer>().SetSharedMaterials(colors);
                var box=obj.AddComponent<BoxCollider>();
                box.center=cut.bounds.center;
                box.size=cut.bounds.size*.75f;
                var body=obj.AddComponent<Rigidbody>();
                body.mass=i==0 ? 1.3f : .8f;
                body.interpolation=RigidbodyInterpolation.Interpolate;
                if (player) Physics.IgnoreCollision(box,player);
                foreach (var other in owner.GetComponentsInChildren<Collider>())
                    if (other!=box && other.enabled && other.gameObject.activeInHierarchy)
                        Physics.IgnoreCollision(box,other);
                var outward=head.TransformDirection(side);
                body.linearVelocity=direction*2.5f+(i==0 ? Vector3.up*1.9f-outward*.8f : outward*2.2f+Vector3.up*.6f);
                body.angularVelocity=outward*(i==0 ? 6 : -5)+direction*3;
                Destroy(obj,12);
            }
            // Keep the original hierarchy alive for face animation and audio references.
            foreach (var child in children)
            {
                if (child==face || !child.enabled) continue;
                int index=Region(head.InverseTransformPoint(child.bounds.center));
                if (index==2) continue;
                var detail=new GameObject(child.name);
                detail.transform.SetPositionAndRotation(child.transform.position,child.transform.rotation);
                detail.transform.localScale=child.transform.lossyScale;
                detail.transform.SetParent(loose[index],true);
                detail.AddComponent<MeshFilter>().sharedMesh=child.GetComponent<MeshFilter>().sharedMesh;
                detail.AddComponent<MeshRenderer>().sharedMaterials=child.sharedMaterials;
                child.enabled=false;
            }
        }

        // Clip each material's triangles against the same oblique planes. Fan the cut
        // edges into a dark interior, leaving the source mesh and other actors untouched.
        static Mesh Slice(Vector3[] vertices,int[][] surfaces,Plane crown,Plane cheek,int piece,Vector3 center)
        {
            var points=new List<Vector3>();
            var indices=new List<int>[surfaces.Length+1];
            for (int i=0;i<indices.Length;i++) indices[i]=new List<int>();
            var polygon=new Vector3[6];
            var output=new Vector3[6];
            void Triangle(int slot,Vector3 a,Vector3 b,Vector3 c)
            {
                var list=indices[slot];
                list.Add(points.Count);points.Add(a);
                list.Add(points.Count);points.Add(b);
                list.Add(points.Count);points.Add(c);
            }
            int Clip(int count,Plane plane,bool positive)
            {
                int n=0;
                for(int k=0;k<count;k++)
                {
                    var a=polygon[k];var b=polygon[(k+1)%count];
                    float x=plane.GetDistanceToPoint(a),y=plane.GetDistanceToPoint(b);
                    if ((x>=0)==positive) output[n++]=a;
                    if ((x>=0)!=(y>=0)) output[n++]=Vector3.LerpUnclamped(a,b,x/(x-y));
                }
                (polygon,output)=(output,polygon);
                return n;
            }
            for(int m=0;m<surfaces.Length;m++)
            {
                var tris=surfaces[m];
                for(int t=0;t<tris.Length;t+=3)
                {
                    for(int k=0;k<3;k++) polygon[k]=vertices[tris[t+k]];
                    int n=Clip(3,crown,piece==0);
                    if (piece!=0) n=Clip(n,cheek,piece==1);
                    if (n<3) continue;
                    for(int k=2;k<n;k++) Triangle(m,polygon[0],polygon[k-1],polygon[k]);
                    for(int k=0;k<n;k++)
                    {
                        var a=polygon[k];var b=polygon[(k+1)%n];
                        bool On(Plane plane) => Mathf.Abs(plane.GetDistanceToPoint(a))<.00001f &&
                            Mathf.Abs(plane.GetDistanceToPoint(b))<.00001f;
                        if (On(crown) || piece!=0 && On(cheek))
                            Triangle(surfaces.Length,b,a,center);
                    }
                }
            }
            var mesh=new Mesh { name="Head section",subMeshCount=indices.Length };
            mesh.SetVertices(points);
            for(int i=0;i<indices.Length;i++) mesh.SetTriangles(indices[i],i,false);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
