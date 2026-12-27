using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RobAndRepeat
{
    // Attach to the solid base only. Vision and bullets still use physical geometry.
    // OnEnable and OnDisable own membership, including when a scene unloads.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class CoverSurface : MonoBehaviour
    {
        static readonly List<CoverSurface> active = new();
        internal static IReadOnlyList<CoverSurface> Active => active;
        BoxCollider solid;

        internal static void Register(BoxCollider collider,bool cover)
        {
            if (cover && !collider.TryGetComponent<CoverSurface>(out _))
                collider.gameObject.AddComponent<CoverSurface>();
        }

        // Destination layouts export solid furniture and walls as boxes.
        // Exclude trim, thin posts, floors and ramps. Height relative to the
        // player's feet is still checked at runtime, including upper decks.
        internal static void RegisterSolid(BoxCollider collider)
        {
            var size=collider.size;
            Register(collider,size.y>=.55f && size.y<=1.65f && Mathf.Max(size.x,size.z)>=.55f &&
                Vector3.Dot(collider.transform.up,Vector3.up)>.999f);
        }

        // Project onto the nearest solid face, leaving room for the patrol body.
        internal bool TryApproach(Scene scene,Vector3 from,out Vector3 point)
        {
            point=default;
            if (!solid || !solid.enabled || solid.isTrigger || gameObject.scene!=scene) return false;
            var b=solid.bounds;
            if (b.max.y<1.04f || b.max.y>1.4f || b.SqrDistance(from)>16) return false;
            var face=solid.ClosestPoint(new Vector3(from.x,b.center.y,from.z));
            face.y=0;
            point=face+(from-face).normalized*.43f;
            return true;
        }

        void OnEnable()
        {
            solid = GetComponent<BoxCollider>();
            active.Add(this);
        }

        void OnDisable() => active.Remove(this);

        internal static float CrouchHeight(Scene scene, Vector3 feet, float normal, float current)
        {
            float best = normal;
            foreach (var surface in active)
            {
                var box = surface.solid;
                if (!box || !box.enabled || box.isTrigger || box.gameObject.scene != scene) continue;
                var bounds = box.bounds;
                float top = bounds.max.y;
                if (top - feet.y < .55f || feet.y < bounds.min.y - .15f) continue;
                // Leave clearance for downward shots and the controller's 28 cm radius.
                float height = Mathf.Clamp(top - .23f, .60f, normal);
                if (height >= best) continue;
                float reach = current <= height + .001f ? .70f : .58f;
                var sample = new Vector3(feet.x, bounds.center.y, feet.z);
                if (bounds.SqrDistance(sample) <= reach * reach &&
                    (box.ClosestPoint(sample) - sample).sqrMagnitude <= reach * reach)
                    best = height;
            }
            return best;
        }
    }
}
