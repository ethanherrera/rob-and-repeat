using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    // A camera-relative display model. Both meshes share the knife's grip origin.
    public sealed class KnifeView : MonoBehaviour
    {
        [SerializeField] Vector3 gripPosition = new(.19f, -.143f, .32f);
        [SerializeField] Vector3 gripAngles = new(0, 30, -15);
        const float ViewScale = .25f;
        Material[] finishes;
        Transform sleeve;
        enum Motion { Idle, Forehand, Backhand, Stab }
        Motion motion, queued;
        bool nextBackhand;
        float time;
        float Duration => motion == Motion.Stab ? .72f : .46f;
        static readonly Vector3 Wrist = new(.062f, -.015f, .022f);
        static readonly Vector3 SleeveAxis = new(.158f, -.061f, .012f);

        void Awake()
        {
            var palette = new Dictionary<string, Material>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            sleeve = new GameObject("Wrist pivot").transform;
            sleeve.SetParent(transform, false);
            foreach (string model in new[] { "RightGrip", "KitchenKnife" })
            {
                var part = Instantiate(Resources.Load<GameObject>(model), transform, false);
                foreach (var mesh in part.GetComponentsInChildren<MeshRenderer>())
                {
                    if (mesh.name == "Sleeve") mesh.transform.SetParent(sleeve, true);
                    mesh.shadowCastingMode = ShadowCastingMode.Off;
                    mesh.receiveShadows = false;
                    var slots = mesh.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++)
                    {
                        string swatch = slots[i].name;
                        if (!palette.TryGetValue(swatch, out var finish))
                        {
                            ColorUtility.TryParseHtmlString("#" + swatch.Replace("Swatch_", ""), out var color);
                            finish = new Material(shader) { color = color };
                            finish.SetFloat("_Smoothness", model == "KitchenKnife" ? .48f : .13f);
                            finish.EnableKeyword("_EMISSION");
                            finish.SetColor("_EmissionColor", color.linear * .25f);
                            palette.Add(swatch, finish);
                        }
                        slots[i] = finish;
                    }
                    mesh.sharedMaterials = slots;
                }
            }
            finishes = new Material[palette.Count];
            palette.Values.CopyTo(finishes, 0);
            // Compress depth uniformly to stay inside the player collider near walls.
            transform.localScale = Vector3.one * ViewScale;
            LateUpdate();
        }

        public void Attack(bool stab)
        {
            Motion next = stab ? Motion.Stab : nextBackhand ? Motion.Backhand : Motion.Forehand;
            if (motion == Motion.Idle) Begin(next);
            else if (Duration - time <= .14f) queued = next;
        }

        void Begin(Motion next)
        {
            motion = next;
            time = 0;
            queued = Motion.Idle;
            if (next == Motion.Forehand || next == Motion.Backhand)
                nextBackhand = next == Motion.Forehand;
        }

        void LateUpdate()
        {
            if (motion != Motion.Idle)
            {
                time += Time.deltaTime;
                if (time >= Duration) Begin(queued);
            }
            Vector3 position = gripPosition, angles = gripAngles;
            switch (motion)
            {
                case Motion.Forehand:
                    Strike(ref position, ref angles, new(.27f,-.06f,.30f), new(-22,66,-24),
                        new(-.13f,-.12f,.39f), new(-36,16,6), .10f,.24f);
                    break;
                case Motion.Backhand:
                    Strike(ref position, ref angles, new(-.08f,-.115f,.345f), new(18,42,5),
                        new(.22f,-.025f,.38f), new(14,142,-20), .15f,.29f);
                    break;
                case Motion.Stab:
                    Strike(ref position, ref angles, new(.21f,-.12f,.24f), new(-8,66,-9),
                        new(.103f,-.067f,.55f), new(-18,62,-16), .16f,.30f);
                    break;
            }
            var rotation = Quaternion.Euler(angles);
            transform.SetLocalPositionAndRotation(position * ViewScale, rotation);
            // Keep the arm connected to a point below the right edge as the wrist turns.
            var elbow = new Vector3(.34f,-.32f,.04f);
            var axis = Quaternion.Inverse(rotation) * (elbow - position) - Wrist;
            var bend = Quaternion.FromToRotation(SleeveAxis, axis);
            sleeve.SetLocalPositionAndRotation(Wrist - bend * Wrist, bend);
        }

        void Strike(ref Vector3 position, ref Vector3 angles, Vector3 windup, Vector3 windupAngles,
            Vector3 reach, Vector3 reachAngles, float start, float end)
        {
            if (time < start)
            {
                float t = Mathf.SmoothStep(0, 1, time / start);
                position = Vector3.Lerp(position, windup, t);
                angles = Vector3.Lerp(angles, windupAngles, t);
            }
            else if (time < end)
            {
                float t = Mathf.SmoothStep(0, 1, (time - start) / (end - start));
                position = Vector3.Lerp(windup, reach, t);
                // Bow the wrist path outward across the screen.
                if (motion != Motion.Stab) position += new Vector3(0,.065f,.10f) * (4 * t * (1 - t));
                angles = Vector3.Lerp(windupAngles, reachAngles, t);
            }
            else
            {
                float t = Mathf.SmoothStep(0, 1, (time - end) / (Duration - end));
                position = Vector3.Lerp(reach, position, t);
                angles = Vector3.Lerp(reachAngles, angles, t);
            }
        }

        void OnDestroy()
        {
            if (finishes == null) return;
            foreach (var finish in finishes) Destroy(finish);
        }
    }
}
