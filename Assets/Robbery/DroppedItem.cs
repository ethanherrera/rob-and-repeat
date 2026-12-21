using UnityEngine;

namespace RobAndRepeat
{
    public sealed class DroppedItem : MonoBehaviour
    {
        public bool IsDuffle { get; private set; }
        public int Cash { get; private set; }
        Rigidbody body;
        Material[] ownedPaints;

        void OnDestroy()
        {
            if (ownedPaints != null)
                foreach (var paint in ownedPaints) Destroy(paint);
        }

        internal static bool TryDrop(CharacterController player, bool duffle, int cash, Transform source, Transform root = null, Collider cashierBody = null)
        {
            var size = duffle ? new Vector3(.574f,.26f,.30f) : new Vector3(.16f,.069f,.205f);
            var origin = player.transform.position + Vector3.up * (player.height * .64f);
            var facing = player.transform.rotation;
            // Prefer the space in front. Check the full path before trying a side or rear drop.
            for (int i = 0; i < 8; i++)
            {
                var rotation = facing * Quaternion.Euler(0,45 * (i%2 == 0 ? -i/2 : (i+1)/2),0);
                var direction = rotation * Vector3.forward;
                var point = origin + direction * .76f;
                if (Physics.Raycast(origin,direction,.76f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    || Physics.CheckBox(point,size*.51f,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    continue;
                var item = new GameObject(duffle ? "Dropped duffle" : "Dropped cash");
                item.transform.SetParent(root,false);
                item.transform.SetPositionAndRotation(point,rotation);
                var model = Instantiate(source,item.transform,true);
                model.localPosition = Vector3.zero;
                model.rotation = rotation * source.rotation;
                model.gameObject.SetActive(true);
                // The garage uses the imported bundle directly, with its shop-space origin.
                if (!duffle && !root)
                    model.position += point - model.GetComponent<MeshRenderer>().bounds.center;
                item.AddComponent<BoxCollider>().size = size;
                var drop = item.AddComponent<DroppedItem>();
                if (!root) drop.ownedPaints = Store.ApplyPaints(model);
                drop.Release(duffle,cash,player,cashierBody);
                if (drop.IsDuffle)
                {
                    var zip = SpatialSound.Attach(drop.gameObject, "Audio/DuffleFull");
                    if (zip.clip) zip.Play();
                }
                Physics.SyncTransforms();
                return true;
            }
            return false;
        }

        public void Release(bool duffle, int cash, CharacterController player, Collider cashier)
        {
            IsDuffle = duffle;
            Cash = cash;
            var shape = GetComponent<BoxCollider>();
            Physics.IgnoreCollision(shape,player);
            if (cashier) Physics.IgnoreCollision(shape,cashier);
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
