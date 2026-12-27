#if UNITY_EDITOR || RR_ALPHA_LEVELS
using System;
using UnityEngine;

namespace RobAndRepeat
{
    // A static walkthrough never creates a Store, actor population, mission or save slot.
    [Serializable, Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class AlphaLevel
    {
        internal readonly struct Map
        {
            internal readonly string id, label, title, route;
            internal Map(string id, string label, string title, string route)
            {
                this.id=id; this.label=label; this.title=title; this.route=route;
            }

            internal T Asset<T>(string file) where T : UnityEngine.Object
            {
#if UNITY_EDITOR
                return UnityEditor.AssetDatabase.LoadAssetAtPath<T>("Assets/AlphaLevels/"+id+"/"+file);
#else
                return Resources.Load<T>("AlphaLevels/"+id+"/"+System.IO.Path.GetFileNameWithoutExtension(file));
#endif
            }
        }

        internal static readonly Map[] Maps =
        {
            new("airport","Airport","KITEFIN CAY","Walk the apron and board both private jets."),
            new("hotel","Hotel","MARAVELLE","Take the lift or stairs from the lobby to the rooftop pool."),
            new("train","Train","COPPERLARK","Walk through six cars or cross the five carriage roofs."),
            new("ship","Container ship","SUNDOG","Cross the gangway at Pier 07 and climb the cargo stacks."),
            new("museum","Museum","VESPER ON THE QUAY","Follow the clock into the galleries and explore the back rooms.")
        };

        // Serialized by the Blender scripts in ArtSource/AlphaLevels.
#pragma warning disable CS0649
        [Serializable] internal sealed class Box
        {
            public string name;
            public Vector3 center, size;
            public float pitch, yaw, roll;
        }
        [Serializable] internal sealed class Point
        {
            public string label, detail;
            public Vector3 at, to;
            public float radius, yaw;
            internal bool Travel => string.IsNullOrEmpty(detail);
        }
        [Serializable] internal sealed class View
        {
            public string name;
            public Vector3 at;
            public float yaw, pitch;
        }
        [Serializable] internal sealed class Walk
        {
            public string name;
            public Vector3[] points;
        }

        public Vector3 spawn;
        public float yaw;
        public Box[] boxes;
        public Point[] links, inspections;
        public View[] views;
        public Walk[] walks;
#pragma warning restore CS0649

        internal static AlphaLevel Read(Map map)
        {
            var json=map.Asset<TextAsset>("Layout.json");
            return json ? JsonUtility.FromJson<AlphaLevel>(json.text) : null;
        }

        internal GameObject Build(GameObject prefab, out Material[] paints)
        {
            var world=UnityEngine.Object.Instantiate(prefab,Vector3.zero,Quaternion.identity);
            paints=Store.ApplyPaints(world.transform);
            foreach (var box in boxes)
            {
                var node=new GameObject(box.name);
                node.transform.SetParent(world.transform,false);
                node.transform.SetPositionAndRotation(box.center,Quaternion.Euler(box.pitch,box.yaw,box.roll));
                node.AddComponent<BoxCollider>().size=box.size;
            }
            var sun=new GameObject("Afternoon sun").AddComponent<Light>();
            sun.transform.SetParent(world.transform,false);
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(48,-36,0);
            sun.color=new Color(1,.924f,.81f);
            sun.intensity=1.25f;
            sun.shadows=LightShadows.Soft;
            sun.shadowBias=.04f;
            sun.shadowNormalBias=.22f;
            sun.shadowStrength=.82f;
            Physics.SyncTransforms();
            return world;
        }

        internal Point Focus(Vector3 feet, Transform eye)
        {
            Point best=null;
            float score=float.NegativeInfinity;
            void Check(Point[] points)
            {
                if (points==null) return;
                foreach (var point in points)
                {
                    float distance=(point.at-feet-Vector3.up).magnitude;
                    if (distance>point.radius) continue;
                    var delta=point.at-eye.position;
                    float facing=Vector3.Dot(eye.forward,delta.normalized);
                    float weight=facing-.12f*distance;
                    if (facing<.34f || weight<=score) continue;
                    // Allow a fixture's own face to sit slightly in front of its authored handle.
                    if (Physics.Raycast(eye.position,delta,delta.magnitude-.32f,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                    score=weight;
                    best=point;
                }
            }
            Check(links);
            Check(inspections);
            return best;
        }
    }
}
#endif
