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
            Transform mount,pull;
            Vector3 pullStart;
            int foldSide;
            internal BoxCollider Solid { get; private set; }
            internal Renderer Surface { get; private set; }

            internal void Bind(Transform world, bool passage,int fold=0)
            {
                var mesh=world.Find(node);
                if (!mesh) throw new InvalidOperationException("Missing moving part "+node);
                Surface=mesh.GetComponent<Renderer>();
                mount=new GameObject(node+" hinge").transform;
                mount.SetParent(world,false);
                mount.position=pivot;
                if (box==null || box.size==Vector3.zero)
                {
                    if (passage) throw new InvalidOperationException("Missing door collision "+node);
                    var bounds=Surface.bounds;
                    box=new Box {center=bounds.center,size=Vector3.Max(bounds.size,Vector3.one*.012f)};
                }
                foldSide=fold;
                if (foldSide!=0)
                {
                    // Each flexible half gathers at its own outer seam.
                    pivot=box.center+new Vector3(0,-box.size.y,foldSide*box.size.z)*.5f;
                    mount.position=pivot;
                    pull=mesh.Find("Zip pull");
                    if (pull) pullStart=pull.localPosition;
                }
                mesh.SetParent(mount,true);
                Solid=box.Build(mount);
            }

            internal void Pose(float fraction)
            {
                if (foldSide==0)
                {
                    mount.SetPositionAndRotation(pivot+slide*fraction,Quaternion.Euler(turn*fraction));
                    return;
                }
                float unzip=Mathf.Clamp01(fraction/.65f);
                float gather=Mathf.SmoothStep(0,1,(fraction-.24f)/.76f);
                if (pull) pull.localPosition=pullStart+pull.parent.InverseTransformVector(Vector3.left*(.32f*unzip));
                mount.localScale=new Vector3(1,1-.52f*gather,1-.78f*gather);
                mount.localRotation=Quaternion.Euler(14*foldSide*gather,0,0);
            }

            // Ignore only the visitor and this leaf. The actual moving solid
            // stays available to sight, weapon, handle and world queries.
            CharacterController passing;

            internal void Pass(CharacterController body)
            {
                if (!body.enabled || passing) return;
                Physics.IgnoreCollision(Solid,body,true);
                passing=body;
            }

            internal void Restore()
            {
                if (passing && passing.enabled) Physics.IgnoreCollision(Solid,passing,false);
                passing=null;
            }

            internal bool RestoreWhenClear()
            {
                if (!passing) return true;
                if (Overlaps(passing,Solid.transform.position,Solid.transform.rotation,passing.radius+.01f))
                    return false;
                Restore();
                return true;
            }

            internal bool OccupiesDoorway(CharacterController body) =>
                Overlaps(body,box.center,Quaternion.Euler(box.pitch,box.yaw,box.roll),body.radius-body.skinWidth);

            internal bool OccupiesDoorway(BoxCollider body) =>
                Physics.ComputePenetration(Solid,box.center,Quaternion.Euler(box.pitch,box.yaw,box.roll),
                    body,body.transform.position,body.transform.rotation,out _,out _);

            bool Overlaps(CharacterController body,Vector3 center,Quaternion rotation,float radius)
            {
                var inv=Quaternion.Inverse(rotation);
                var extent=body.height*.5f-body.radius;
                var foot=inv*(body.transform.TransformPoint(body.center)-Vector3.up*extent-center);
                var bounds=new Bounds(Vector3.zero,box.size+Vector3.one*(2*radius));
                return bounds.Contains(foot) ||
                    bounds.IntersectRay(new Ray(foot,inv*Vector3.up),out float hit) && hit<=2*extent;
            }
        }

        [Serializable] internal sealed class Mechanism : Point
        {
            public string kind;
            public int inspection;
            public bool startOpen,autoClose,register;
            public Part[] parts;
            internal bool Door => kind=="door";
            internal Store.Officer[] Responders { private get; set; }
            internal bool Open => open;
            internal bool Moving => progress!=(open ? 1f : 0f);
            internal string Prompt => open ? closePrompt : openPrompt;
            internal AudioSource Sound => sound;
            const float CloseDelay=2f;
            bool open,timedClose,passing;
            float progress,clearSeconds;
            Bounds threshold;
            AudioSource sound;
            Transform root;
            string openPrompt,closePrompt;

            internal void Bind(Transform world)
            {
                root=world;
                if (parts.Length==1 && world.Find(parts[0].node+"/Zip pull"))
                {
                    parts=new[]{parts[0],new Part { node=parts[0].node+"Far" }};
                    parts[0].Bind(world,false,-1);
                    parts[1].Bind(world,false,1);
                }
                else foreach (var part in parts) part.Bind(world,Door);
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
                clearSeconds=0;
                timedClose=passing=false;
                foreach (var part in parts)
                {
                    part.Restore();
                    part.Pose(progress);
                }
            }

            internal bool Owns(Collider collider)
            {
                foreach (var part in parts) if (part.Solid==collider) return true;
                return false;
            }

            bool InDoorway(CharacterController body)
            {
                if (!Door) return false;
                foreach (var part in parts)
                {
                    if (part.OccupiesDoorway(body)) return true;
                    if (Responders==null) continue;
                    foreach (var cop in Responders)
                        if (cop.Ready && part.OccupiesDoorway(cop.Body)) return true;
                }
                return false;
            }

            internal Renderer Cover => parts[0].Surface;

            internal void BreakCover()
            {
                // A smashed display has no remaining lid to animate or reclose.
                open=true;
                progress=1;
                parts[0].Solid.enabled=false;
                Cover.gameObject.SetActive(false);
            }

            internal bool Toggle(CharacterController body)
            {
                if (Moving || open && InDoorway(body)) return false;
                clearSeconds=0;
                timedClose=false;
                foreach (var part in parts) part.Pass(body);
                passing=true;
                if (!sound)
                {
                    var source=new GameObject(label);
                    source.transform.SetParent(root,false);
                    source.transform.position=at;
                    sound=SpatialSound.Attach(source,Door ? Cue.OfficeDoorOpen :
                        register ? Cue.RegisterOpen : Cue.OpenContainer);
                }
                Store.SetDoor(ref open,!open,sound);
                return true;
            }

            bool AtThreshold(CharacterController body)
            {
                if (threshold.Contains(body.transform.TransformPoint(body.center))) return true;
                if (Responders!=null)
                    foreach (var cop in Responders)
                        if (cop.Ready && threshold.Contains(cop.Pivot.TransformPoint(cop.Body.center))) return true;
                return false;
            }

            void CheckThreshold(float seconds,CharacterController body)
            {
                if (!timedClose && (!open || Moving)) return;
                if (AtThreshold(body))
                {
                    clearSeconds=0;
                    // Powered doors reverse as soon as the threshold is occupied.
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
                bool moved=Moving;
                if (moved)
                {
                    // A closing door must never leave someone inside its final solid.
                    if (!open && InDoorway(body))
                    {
                        timedClose=false;
                        Store.SetDoor(ref open,true,sound);
                    }
                    progress=Mathf.MoveTowards(progress,open ? 1 : 0,seconds/(Door ? .46f : .32f));
                    float t=Mathf.SmoothStep(0,1,progress);
                    foreach (var part in parts) part.Pose(t);
                }
                if (!Moving && passing)
                {
                    timedClose=passing=false;
                    foreach (var part in parts) passing |= !part.RestoreWhenClear();
                }
                return moved;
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
