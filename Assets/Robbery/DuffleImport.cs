#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RobAndRepeat
{
    // The two CompactDuffle exports batch both handles, the fabric and the
    // brass pull into one rigid part. Rig the existing triangles on import so
    // neither whole level needs a CPU-readable mesh in the player.
    sealed class DuffleImport : AssetPostprocessor
    {
        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/Resources/AlphaLevels/") || !assetPath.EndsWith("/World.fbx")) return;
            foreach (string node in new[]{"DuffleFlap","CanvasFlap"})
            {
                var flap=root.transform.Find(node);
                if (flap) Rig(flap);
            }
        }

        void Rig(Transform flap)
        {
            var filter=flap.GetComponent<MeshFilter>();
            var mesh=filter.sharedMesh;
            var vertices=mesh.vertices;
            var normals=mesh.normals;
            var uv=mesh.uv;
            var indices=mesh.triangles;
            var frame=flap.parent.worldToLocalMatrix*flap.localToWorldMatrix;
            var middle=frame.MultiplyPoint3x4(mesh.bounds.center);
            // CompactDuffle's 45 mm brass pull sits 140 mm along the zip.
            bool Brass(int i)
            {
                var p=frame.MultiplyPoint3x4(vertices[i])-middle;
                return Mathf.Abs(p.x-.14f)<.023f && Mathf.Abs(p.z)<.01f;
            }

            Mesh Panel(string name,int side)
            {
                var points=new List<Vector3>();
                var directions=new List<Vector3>();
                var paint=new List<Vector2>();
                var triangles=new List<int>();
                void Corner(int a,int b,float t)
                {
                    points.Add(Vector3.Lerp(vertices[a],vertices[b],t));
                    directions.Add(Vector3.Lerp(normals[a],normals[b],t).normalized);
                    paint.Add(Vector2.Lerp(uv[a],uv[b],t));
                }

                // Clip each painted face along the zip. The brass is one
                // intact piece and stays attached to the first fabric edge.
                float Distance(int i) => side*(frame.MultiplyPoint3x4(vertices[i]).z-middle.z);
                for(int i=0;i<indices.Length;i+=3)
                {
                    bool pull=Brass(indices[i]) && Brass(indices[i+1]) && Brass(indices[i+2]);
                    if ((side==0)!=pull) continue;
                    int first=points.Count;
                    for(int k=0;k<3;k++)
                    {
                        int a=indices[i+k],b=indices[i+(k+1)%3];
                        float start=Distance(a),end=Distance(b);
                        if (start>=0) Corner(a,a,0);
                        if (start*end<0) Corner(a,b,start/(start-end));
                    }
                    for (int n=first+2;n<points.Count;n++)
                    {
                        triangles.Add(first);
                        triangles.Add(n-1);
                        triangles.Add(n);
                    }
                }
                if (triangles.Count==0) throw new System.InvalidOperationException("Missing duffle part "+name);
                var result=new Mesh {name=name};
                result.SetVertices(points);
                result.SetNormals(directions);
                result.SetUVs(0,paint);
                result.SetTriangles(triangles,0);
                result.RecalculateBounds();
                context.AddObjectToAsset("Canvas_"+name,result);
                return result;
            }

            void Add(Transform parent,string name,int side)
            {
                var part=new GameObject(name).transform;
                part.SetParent(parent,false);
                if(parent!=flap)
                {
                    part.localPosition=flap.localPosition;
                    part.localRotation=flap.localRotation;
                    part.localScale=flap.localScale;
                }
                part.gameObject.AddComponent<MeshFilter>().sharedMesh=Panel(name,side);
                part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=flap.GetComponent<MeshRenderer>().sharedMaterial;
            }
            Add(flap.parent,flap.name+"Far",1);
            Add(flap,"Zip pull",0);
            filter.sharedMesh=Panel(flap.name,-1);
        }
    }
}
#endif
