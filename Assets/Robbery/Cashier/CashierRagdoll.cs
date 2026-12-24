using UnityEngine;

namespace RobAndRepeat
{
    // The FBX animates limbs as siblings and scales them per pose. Simulate a
    // separate, unscaled skeleton so physics never inherits an animated scale.
    public sealed class CashierRagdoll : MonoBehaviour
    {
        [System.Serializable]
        struct Link
        {
            public Transform visual;
            public Rigidbody body;
            public Collider shape;
        }

        Link[] links = new Link[14];
        int count;
        CharacterController player;

        // Both hitscan and the physics joints use the same animated meshes.
        internal static Transform[] CivilianLimbs(Transform actor)
        {
            var limbs=new Transform[12];
            for (int i=0;i<12;i+=6)
            {
                string side=i==0 ? "L" : "R";
                limbs[i]=actor.Find("Thigh"+side);
                limbs[i+1]=actor.Find("Shin"+side);
                limbs[i+2]=actor.Find("Shoe"+side);
                limbs[i+3]=actor.Find("Torso/Sleeve"+side);
                limbs[i+4]=actor.Find("Torso/Forearm"+side);
                limbs[i+5]=actor.Find("Torso/Hand"+side);
            }
            return limbs;
        }

        internal void Fall(Store.Witness witness, CharacterController controller, Vector3 impulse)
        {
            witness.Actor.GetComponent<Animator>().enabled=false;
            player=controller;
            var torso=Add(witness.Head.parent,null,28);
            Add(witness.Head,torso,5,35);
            var limbs=witness.Limbs;
            for (int i=0;i<limbs.Length;i+=6)
            {
                var thigh=Add(limbs[i],torso,8,55);
                var shin=Add(limbs[i+1],thigh,4,70,8);
                Add(limbs[i+2],shin,1.5f,25);
                var arm=Add(limbs[i+3],torso,3,80);
                var forearm=Add(limbs[i+4],arm,2,70,12);
                Add(limbs[i+5],forearm,1,30);
            }
            torso.AddForce(impulse, ForceMode.VelocityChange);
        }

        internal void FallOfficer(Store.Officer officer,CharacterController controller,Vector3 impulse)
        {
            player=controller;
            var torso=Add(officer.Torso,null,28);
            Add(officer.Head.GetChild(0),torso,5,35);
            for(int i=0;i<officer.Limbs.Length;i+=2)
            {
                var upper=Add(officer.Limbs[i],torso,6,70);
                Add(officer.Limbs[i+1],upper,4,75,12);
            }
            torso.AddForce(impulse,ForceMode.VelocityChange);
        }

        Rigidbody Add(Transform part, Rigidbody parent, float mass, float swing = 0, float twist = 30)
        {
            var node = new GameObject(part.name + " physics");
            node.layer = LayerMask.NameToLayer("Ignore Raycast");
            node.transform.SetParent(transform, false);
            node.transform.SetPositionAndRotation(part.position, part.rotation);
            var renderer = part.GetComponent<MeshRenderer>();
            var shape = node.AddComponent<BoxCollider>();
            // A chain lost while animated must not collide again when the actor falls.
            shape.enabled=renderer.enabled;
            var bounds = renderer.localBounds;
            shape.center = node.transform.InverseTransformPoint(part.TransformPoint(bounds.center));
            var size = Vector3.Scale(bounds.size, part.lossyScale);
            shape.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * .91f;

            var body = node.AddComponent<Rigidbody>();
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.solverIterations = 14;
            body.maxDepenetrationVelocity = 2;
            body.angularDamping = 1.5f;
            Physics.IgnoreCollision(shape, player);
            // Overlap at the rig's seams is intentional, especially in the hiding pose.
            for (int i = 0; i < count; i++) Physics.IgnoreCollision(shape, links[i].shape);
            links[count++] = new Link { visual = part, body = body, shape = shape };
            if (parent)
            {
                var joint = node.AddComponent<CharacterJoint>();
                joint.connectedBody = parent;
                joint.anchor = Vector3.zero;
                joint.axis = Vector3.forward;
                joint.swingAxis = Vector3.right;
                joint.lowTwistLimit = new SoftJointLimit { limit = -twist };
                joint.highTwistLimit = new SoftJointLimit { limit = twist };
                joint.swing1Limit = new SoftJointLimit { limit = swing };
                joint.swing2Limit = new SoftJointLimit { limit = Mathf.Min(swing, twist) };
                joint.enableProjection = true;
                joint.projectionDistance = .04f;
            }
            return body;
        }

        static int Chain(HitZone zone) => zone switch
        {
            HitZone.LeftLeg => 0, HitZone.LeftArm => 1,
            HitZone.RightLeg => 2, _ => 3
        };

        static Vector3 Kick(Vector3 direction,Vector3 outward)
            => direction*2.4f+outward*3.2f+Vector3.up*1.9f;

        // Copy only visible geometry. Leave animated bones, audio and equipment on the actor.
        internal static void ReleaseLimb(Transform root,Transform[] limbs,HitZone zone,
            Vector3 direction,Collider owner,CharacterController player)
        {
            int length=limbs.Length/4;
            int start=Chain(zone)*length;
            var first=limbs[start];
            if (!first.GetComponent<MeshRenderer>().enabled) return;
            var other=limbs[(Chain(zone)^2)*length];
            var outward=Vector3.ProjectOnPlane(first.position-other.position,Vector3.up).normalized;
            var piece=new GameObject("Loose "+zone);
            piece.transform.SetParent(root,false);
            piece.transform.position=first.position;
            var body=piece.AddComponent<Rigidbody>();
            body.mass=5;
            body.interpolation=RigidbodyInterpolation.Interpolate;
            for (int i=start;i<start+length;i++)
            {
                var part=limbs[i];
                var source=part.GetComponent<MeshRenderer>();
                var copy=new GameObject(part.name);
                copy.layer=LayerMask.NameToLayer("Ignore Raycast");
                copy.transform.SetPositionAndRotation(part.position,part.rotation);
                copy.transform.localScale=part.lossyScale;
                copy.transform.SetParent(piece.transform,true);
                copy.AddComponent<MeshFilter>().sharedMesh=part.GetComponent<MeshFilter>().sharedMesh;
                copy.AddComponent<MeshRenderer>().sharedMaterials=source.sharedMaterials;
                var shape=copy.AddComponent<BoxCollider>();
                shape.center=source.localBounds.center;
                shape.size=source.localBounds.size*.91f;
                Physics.IgnoreCollision(shape,owner);
                Physics.IgnoreCollision(shape,player);
                source.enabled=false;
            }
            body.linearVelocity=Kick(direction,outward);
            body.angularVelocity=Vector3.Cross(outward,Vector3.up)*6;
            Destroy(piece,20);
        }

        internal Vector3? BurstOrigin { get; private set; }
        internal Rigidbody Detached { get; private set; }

        internal void Separate(HitZone zone,Vector3 direction,StrikeKind kind)
        {
            if (BurstOrigin.HasValue || zone==HitZone.Torso) return;
            if (zone==HitZone.Head)
            {
                var head=links[1];
                if (kind==StrikeKind.Bullet)
                {
                    BurstOrigin=head.shape.bounds.center;
                    var sections=gameObject.AddComponent<HeadSections>();
                    sections.Break(head.visual,direction,player,transform);
                    // Keep the surviving section attached to the existing neck joint.
                    var box=(BoxCollider)head.shape;
                    box.size*=.65f;
                }
                else
                {
                    Detached=head.body;
                    Destroy(Detached.GetComponent<CharacterJoint>());
                    var side=Vector3.Cross(Vector3.up,direction).normalized;
                    Detached.AddForce(direction*1.6f+side*2.3f+Vector3.up*1.5f,ForceMode.VelocityChange);
                    Detached.AddTorque(Vector3.Cross(side,Vector3.up)*5+direction*3,ForceMode.VelocityChange);
                }
                return;
            }
            int chain=(count-2)/4;
            int index=2+Chain(zone)*chain;
            if (!links[index].shape.enabled || links[index].body==Detached) return;
            // Detach only at the root. Elbows, knees and hands keep their joints.
            Detached=links[index].body;
            Destroy(Detached.GetComponent<CharacterJoint>());
            // Push the entire chain away from its opposite side so it clears the falling torso.
            int opposite=index<2+2*chain ? index+2*chain : index-2*chain;
            var outward=Vector3.ProjectOnPlane(Detached.worldCenterOfMass-
                links[opposite].body.worldCenterOfMass,Vector3.up).normalized;
            var impulse=Kick(direction,outward);
            for (int i=index;i<index+chain;i++)
                links[i].body.AddForce(impulse,ForceMode.VelocityChange);
            Detached.AddTorque(Vector3.Cross(outward,Vector3.up)*6,ForceMode.VelocityChange);
        }

        internal Vector3 Center => links[0].body.worldCenterOfMass;

        internal bool Pull(Transform carrier)
        {
            var target=carrier.position+carrier.forward*.95f+Vector3.up*.38f;
            var delta=target-Center;
            if (delta.sqrMagnitude>2.4f*2.4f ||
                Physics.Linecast(carrier.position+Vector3.up*.75f,Center,out var hit,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.collider!=player) return false;

            // A damped pull lets the skeleton collide with furniture and stay behind if blocked.
            var chest=links[0].body;
            chest.AddForce(Vector3.ClampMagnitude(delta*145f-chest.linearVelocity*22f,65f),ForceMode.Acceleration);
            return true;
        }

        void LateUpdate()
        {
            // Parent before child, so the torso cannot drag limbs away from their joints.
            for (int i = 0; i < count; i++)
            {
                var link = links[i];
                var pose = link.body.transform;
                link.visual.SetPositionAndRotation(pose.position, pose.rotation);
            }
        }
    }
}
