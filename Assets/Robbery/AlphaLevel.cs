#if UNITY_EDITOR || RR_ALPHA_LEVELS
using System;
using UnityEngine;

namespace RobAndRepeat
{
    // The walkthrough never creates a Store, actor population, mission or save slot.
    [Serializable, Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed partial class AlphaLevel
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
            internal BoxCollider Build(Transform parent)
            {
                var node=new GameObject(name ?? "Moving panel");
                node.transform.SetParent(parent,false);
                node.transform.SetPositionAndRotation(center,Quaternion.Euler(pitch,yaw,roll));
                var collider=node.AddComponent<BoxCollider>();
                collider.size=size;
                return collider;
            }
        }
        [Serializable] internal class Point
        {
            public string label, detail;
            public Vector3 at, to;
            public float radius, yaw;
            internal bool Travel => this is not Mechanism && string.IsNullOrEmpty(detail);
            internal bool Replaced { get; set; }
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

        public string[] palette;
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
            if (!json) return null;
            var level=JsonUtility.FromJson<AlphaLevel>(json.text);
            level.actions ??= Array.Empty<Mechanism>();
            foreach (var action in level.actions)
                if (action.inspection>0) level.inspections[action.inspection-1].Replaced=true;
            return level;
        }

        internal Texture2D Atlas { get; private set; }

        internal GameObject Build(GameObject prefab, out Material[] paints)
        {
            var world=UnityEngine.Object.Instantiate(prefab,Vector3.zero,Quaternion.identity);
            paints=Store.ApplyPaints(world.transform);
            if (palette is {Length:>0})
            {
                // The Blender UVs select one original swatch per face. Keep URP lighting,
                // emission and transparent glass without submitting each paint separately.
                const int side=32;
                var texels=new Color32[side*side];
                for (int i=0;i<palette.Length;i++)
                {
                    ColorUtility.TryParseHtmlString("#"+palette[i],out var color);
                    texels[i]=color;
                }
                Atlas=new Texture2D(side,side,TextureFormat.RGBA32,false) {
                    name="Alpha paints", filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };
                Atlas.SetPixels32(texels);
                Atlas.Apply(false,true);
                foreach (var paint in paints)
                {
                    if (paint.renderQueue>=3000) continue;
                    paint.SetTexture("_BaseMap",Atlas);
                    if (paint.IsKeywordEnabled("_EMISSION")) paint.SetTexture("_EmissionMap",Atlas);
                }
            }
            foreach (var box in boxes) box.Build(world.transform);
            foreach (var action in actions) action.Bind(world.transform);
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
            var position=eye.position;
            var forward=eye.forward;
            // Close up, a handle can sit below the field of view even while the
            // crosshair is on the door. Prefer the first visible panel in reach.
            if (Physics.Raycast(position,forward,out var panel,3f,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            {
                foreach (var action in actions)
                    if (panel.distance<=action.radius && action.Door && action.Owns(panel.collider))
                        return action;
            }
            void Check(Point[] points)
            {
                if (points==null) return;
                foreach (var point in points)
                {
                    if (point.Replaced) continue;
                    float range=(point.at-feet-Vector3.up).sqrMagnitude;
                    if (range>point.radius*point.radius) continue;
                    float distance=Mathf.Sqrt(range);
                    var delta=point.at-position;
                    var direction=delta.normalized;
                    float facing=Vector3.Dot(forward,direction);
                    // Angular error stays sensitive close to the reticle. A distance-weighted
                    // dot product let a higher drawer win even when aiming at the lower handle.
                    float weight=-(forward-direction).magnitude-.025f*distance;
                    if (facing<.72f || weight<=score) continue;
                    // Allow a fixture's own face to sit slightly in front of its authored handle.
                    if (Physics.Raycast(position,delta,out var hit,delta.magnitude-.32f,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                        !(point is Mechanism m && m.Owns(hit.collider))) continue;
                    score=weight;
                    best=point;
                }
            }
            Check(links);
            Check(actions);
            Check(inspections);
            return best;
        }
    }
}
#endif
