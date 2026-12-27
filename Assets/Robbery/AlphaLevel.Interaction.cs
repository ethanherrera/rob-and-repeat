#if UNITY_EDITOR || RR_ALPHA_LEVELS
using System;
using UnityEngine;

namespace RobAndRepeat
{
    internal sealed partial class AlphaLevel
    {
#pragma warning disable CS0649
        // Mesh coordinates and collision boxes both describe the closed pose, in world metres.
        [Serializable] internal sealed class Part
        {
            public string node;
            public Vector3 pivot, turn, slide;
            public Box box;
            Transform mount;
            internal BoxCollider Solid { get; private set; }

            internal void Bind(Transform world, bool passage)
            {
                var mesh=world.Find(node);
                if (!mesh) throw new InvalidOperationException("Missing moving part "+node);
                mount=new GameObject(node+" hinge").transform;
                mount.SetParent(world,false);
                mount.position=pivot;
                mesh.SetParent(mount,true);
                if (box==null || box.size==Vector3.zero)
                {
                    if (passage) throw new InvalidOperationException("Missing door collision "+node);
                    var bounds=mesh.GetComponent<Renderer>().bounds;
                    box=new Box {center=bounds.center,size=Vector3.Max(bounds.size,Vector3.one*.012f)};
                }
                Solid=box.Build(mount);
            }

            internal void Pose(float fraction)
            {
                mount.SetPositionAndRotation(pivot+slide*fraction,Quaternion.Euler(turn*fraction));
            }

            // Test the travel of each leaf before committing. Use the current capsule, including
            // crouch, rather than the camera or an exclusion zone across the whole doorway.
            internal bool Blocked(float from,float to,CharacterController body)
            {
                var center=body.transform.TransformPoint(body.center);
                float r=body.radius-body.skinWidth;
                var half=Vector3.up*(body.height*.5f-body.radius);
                var local=Quaternion.Euler(box.pitch,box.yaw,box.roll);
                var expanded=new Bounds(Vector3.zero,box.size+Vector3.one*(2*r));
                int samples=1+Mathf.CeilToInt(Mathf.Abs(to-from)*(slide.magnitude*12+turn.magnitude/5));
                for (int i=0;i<=samples;i++)
                {
                    float t=Mathf.Lerp(from,to,(float)i/samples);
                    var rotation=Quaternion.Euler(turn*t);
                    var at=pivot+slide*t+rotation*(box.center-pivot);
                    var inv=Quaternion.Inverse(rotation*local);
                    var foot=inv*(center-half-at);
                    if (expanded.Contains(foot) ||
                        expanded.IntersectRay(new Ray(foot,inv*Vector3.up),out float hit) && hit<=half.y*2)
                        return true;
                }
                return false;
            }
        }

        [Serializable] internal sealed class Mechanism : Point
        {
            public string kind;
            public int inspection;
            public bool startOpen,autoClose;
            public Part[] parts;
            internal bool Door => kind=="door";
            internal bool Open => open;
            internal bool Moving => progress!=(open ? 1f : 0f);
            internal string Prompt => open ? closePrompt : openPrompt;
            internal bool NeedsSpace => Time.unscaledTime<blockedUntil;
            internal AudioSource Sound => sound;
            const float CloseDelay=2f;
            bool open,timedClose;
            float progress,blockedUntil,clearSeconds;
            Bounds threshold;
            AudioSource sound;
            Transform root;
            string openPrompt,closePrompt;

            internal void Bind(Transform world)
            {
                root=world;
                foreach (var part in parts) part.Bind(world,Door);
                if (autoClose)
                {
                    // Cache the closed opening before startOpen moves the leaves.
                    threshold=parts[0].Solid.bounds;
                    foreach (var part in parts) threshold.Encapsulate(part.Solid.bounds);
                    threshold.Expand(new Vector3(1.5f,0,1.5f));
                }
                openPrompt="Open "+label;
                closePrompt="Close "+label;
                Reset(startOpen);
            }

            internal void Reset(bool opened)
            {
                if (sound) sound.Stop();
                open=opened;
                progress=open ? 1 : 0;
                blockedUntil=clearSeconds=0;
                timedClose=false;
                foreach (var part in parts) part.Pose(progress);
            }

            internal bool Owns(Collider collider)
            {
                foreach (var part in parts) if (part.Solid==collider) return true;
                return false;
            }

            internal bool Toggle(CharacterController body)
            {
                if (Moving) return false;
                foreach (var part in parts)
                    if (part.Blocked(progress,open ? 0 : 1,body))
                    {
                        blockedUntil=Time.unscaledTime+1;
                        return false;
                    }
                blockedUntil=clearSeconds=0;
                timedClose=false;
                if (!sound)
                {
                    var source=new GameObject(label);
                    source.transform.SetParent(root,false);
                    source.transform.position=at;
                    sound=SpatialSound.Attach(source,Door ? Cue.OfficeDoorOpen :
                        kind=="drawer" ? Cue.RegisterOpen : Cue.OpenContainer);
                }
                Store.SetDoor(ref open,!open,sound);
                return true;
            }

            void CheckThreshold(float seconds,CharacterController body)
            {
                if (!timedClose && (!open || Moving)) return;
                if (threshold.Contains(body.transform.TransformPoint(body.center)))
                {
                    clearSeconds=0;
                    // Turn back before contact. An explicit manual close still uses
                    // the ordinary panel sweep, so it works from arm's length.
                    if (timedClose)
                    {
                        timedClose=false;
                        Store.SetDoor(ref open,true,sound);
                    }
                    return;
                }
                if (timedClose) return;
                clearSeconds+=seconds;
                if (clearSeconds<CloseDelay) return;
                clearSeconds=0;
                timedClose=Toggle(body);
            }

            internal bool Advance(float seconds,CharacterController body)
            {
                if (autoClose) CheckThreshold(seconds,body);
                if (!Moving) return false;
                float next=Mathf.MoveTowards(progress,open ? 1 : 0,seconds/(Door ? .46f : .32f));
                float t=Mathf.SmoothStep(0,1,next);
                foreach (var part in parts)
                    if (part.Blocked(Mathf.SmoothStep(0,1,progress),t,body))
                    {
                        // A visitor stepped into the sweep. Reopen on contact while
                        // closing, or pause an opening panel until the way is clear.
                        open=true;
                        timedClose=false;
                        blockedUntil=Time.unscaledTime+1;
                        if (sound) sound.Stop();
                        return false;
                    }
                progress=next;
                if (!Moving) timedClose=false;
                foreach (var part in parts) part.Pose(t);
                return true;
            }
        }

        public Mechanism[] actions;
#pragma warning restore CS0649

        internal void ResetMechanisms()
        {
            foreach (var action in actions) action.Reset(action.startOpen);
            Physics.SyncTransforms();
        }

        internal void Advance(float dt, CharacterController body)
        {
            bool moved=false;
            foreach (var action in actions) moved |= action.Advance(dt,body);
            if (moved) Physics.SyncTransforms();
        }
    }
}
#endif
