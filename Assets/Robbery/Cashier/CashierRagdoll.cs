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

        public void Fall(Transform actor, CharacterController controller, Vector3 impulse)
        {
            actor.GetComponent<Animator>().enabled = false;
            player = controller;
            var torso = Add(actor.Find("Torso"), null, 28);
            Add(actor.Find("Torso/Head"), torso, 5, 35);
            foreach (var side in new[] { "L", "R" })
            {
                var thigh = Add(actor.Find("Thigh" + side), torso, 8, 55);
                var shin = Add(actor.Find("Shin" + side), thigh, 4, 70, 8);
                Add(actor.Find("Shoe" + side), shin, 1.5f, 25);
                var arm = Add(actor.Find("Torso/Sleeve" + side), torso, 3, 80);
                var forearm = Add(actor.Find("Torso/Forearm" + side), arm, 2, 70, 12);
                Add(actor.Find("Torso/Hand" + side), forearm, 1, 30);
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
