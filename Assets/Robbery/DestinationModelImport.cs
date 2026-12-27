#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RobAndRepeat
{
    // Split moving pieces out of the generated level batches at import time.
    // The player never needs a CPU-readable copy of the whole map.
    sealed class DestinationModelImport : AssetPostprocessor
    {
        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/Resources/AlphaLevels/") || !assetPath.EndsWith("/World.fbx")) return;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                    if(materials[i].name=="Swatch_7CCADD") SplitWindows(renderer,i,materials[i]);
            }
            foreach (string node in new[]{"DuffleFlap","CanvasFlap"})
            {
                var flap=root.transform.Find(node);
                if (flap) Rig(flap);
            }
        }

        // A swatch batch can span an entire facade. Weld identical positions
        // for connectivity only, preserving the original normals and UV seams.
        void SplitWindows(MeshRenderer renderer,int slot,Material glass)
        {
            var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;
            var positions=mesh.vertices;
            var triangles=mesh.GetTriangles(slot);
            var groups=new Dictionary<Vector3,int>();
            var parent=new int[positions.Length];
            int Root(int i)
            {
                while(parent[i]!=i) i=parent[i];
                return i;
            }
            foreach(int i in triangles)
            {
                if (!groups.TryGetValue(positions[i],out var previous)) groups[positions[i]]=previous=i;
                parent[i]=previous;
            }
            for (int i=0;i<triangles.Length;i+=3)
            {
                int a=Root(triangles[i]);
                parent[Root(triangles[i+1])]=a;
                parent[Root(triangles[i+2])]=a;
            }
            var islands=new Dictionary<int,List<int>>();
            foreach(int i in triangles)
            {
                int key=Root(i);
                if (!islands.TryGetValue(key,out var part)) islands.Add(key,part=new List<int>());
                part.Add(i);
            }

            var frame=renderer.transform.parent.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
            var retained=new List<int>();
            var normals=mesh.normals;
            var uv=mesh.uv;
            int count=0;
            foreach(var indices in islands.Values)
            {
                var bounds=new Bounds(frame.MultiplyPoint3x4(positions[indices[0]]),Vector3.zero);
                foreach(int i in indices) bounds.Encapsulate(frame.MultiplyPoint3x4(positions[i]));
                var size=bounds.size;
                // Display hoods have their own alarm and break as a unit.
                // Small decorative glass, horizontal rails and cups stay put.
                if (size.y<.35f || Mathf.Max(size.x,size.z)<.24f || renderer.name.StartsWith("Glass"))
                {
                    retained.AddRange(indices);
                    continue;
                }
                var points=indices.ConvertAll(i=>positions[i]);
                var panel=new Mesh {name="Pane"+count};
                panel.SetVertices(points);
                panel.SetNormals(indices.ConvertAll(i=>normals[i]));
                panel.SetUVs(0,indices.ConvertAll(i=>uv[i]));
                for (int i=0;i<indices.Count;i++) indices[i]=i;
                panel.SetTriangles(indices,0);
                context.AddObjectToAsset(renderer.name+"_Window_"+count++,panel);
                var pane=new GameObject(GlassPane.WindowName);
                pane.transform.SetParent(renderer.transform,false);
                pane.AddComponent<MeshFilter>().sharedMesh=panel;
                pane.AddComponent<MeshRenderer>().sharedMaterial=glass;
            }
            if (count>0) mesh.SetTriangles(retained,slot,false);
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
