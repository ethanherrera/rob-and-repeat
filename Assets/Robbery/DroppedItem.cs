using UnityEngine;

namespace RobAndRepeat
{
    public sealed class DroppedItem : MonoBehaviour
    {
        public bool IsDuffle { get; private set; }
        public int Cash { get; private set; }
        Rigidbody body;

        public void Release(bool duffle, int cash, CharacterController player, Collider cashier)
        {
            IsDuffle = duffle;
            Cash = cash;
            var shape = GetComponent<BoxCollider>();
            Physics.IgnoreCollision(shape,player);
            Physics.IgnoreCollision(shape,cashier);
            // Ragdoll limbs use Ignore Raycast. Keep impacts with the actual shop.
            shape.excludeLayers = 1 << Physics.IgnoreRaycastLayer;
            body = gameObject.AddComponent<Rigidbody>();
            body.mass = duffle ? 1.2f : .12f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.angularVelocity = transform.TransformDirection(new Vector3(2.4f,1.1f,.7f));
        }

        void FixedUpdate()
        {
            if (!body.IsSleeping()) return;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.isKinematic = true;
            enabled = false;
        }
    }
}
