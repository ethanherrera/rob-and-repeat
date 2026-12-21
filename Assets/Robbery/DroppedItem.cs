using UnityEngine;

namespace RobAndRepeat
{
    public sealed class DroppedItem : MonoBehaviour
    {
        [SerializeField] ItemInstance content;
        internal ItemInstance Content => content;
        public bool IsDuffle => content.IsDuffle;
        public int Cash => content.Cash;
        Rigidbody body;
        Material[] ownedPaints;

        void OnDestroy()
        {
            if (ownedPaints != null)
                foreach (var paint in ownedPaints) Destroy(paint);
        }

        internal static Transform GarageModel(ItemInstance item) => item.IsDuffle
            ? Resources.Load<GameObject>("CompactDuffle").transform
            : Resources.Load<GameObject>("CornerShop").transform.Find("Bundle0");

        static Vector3 Size(ItemInstance item) => item.IsLockpick ? new Vector3(.20f,.035f,.21f) : item.IsZipTie ? new Vector3(.105f,.019f,.28f) : item.IsDuffle ? new Vector3(.574f,.26f,.30f) : new Vector3(.16f,.069f,.205f);

        internal static bool TryDrop(CharacterController player, ItemInstance content, Transform source, Transform root = null, Collider cashierBody = null)
        {
            var size = Size(content);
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
                var drop = Spawn(player,content,source,root,cashierBody,point,rotation);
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

        static DroppedItem Spawn(CharacterController player, ItemInstance content, Transform source,
            Transform root, Collider cashierBody, Vector3 point, Quaternion rotation)
        {
            bool duffle = content.IsDuffle;
            var size = Size(content);
            var item = new GameObject(content.IsTool ? "Dropped "+content.ToolLabel : duffle ? "Dropped duffle" : "Dropped cash");
            item.transform.SetParent(root,false);
            item.transform.SetPositionAndRotation(point,rotation);
            if (content.IsTool) source=Resources.Load<GameObject>(content.IsLockpick?"Lockpicks":"ZipTies").transform;
            var model = Instantiate(source,item.transform,true);
            model.localPosition = Vector3.zero;
            model.rotation = rotation * source.rotation;
            model.gameObject.SetActive(true);
            // The garage uses the imported bundle directly, with its shop-space origin.
            if (content.IsTool)
            {
                foreach (Transform part in model)
                    part.gameObject.SetActive(content.IsLockpick ? content.Quantity>1 || part.name=="HookPick" : (part.name=="ClosedTie")==(content.Quantity==1));
                var meshes=model.GetComponentsInChildren<MeshRenderer>();
                var bounds=meshes[0].bounds;
                foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
                model.position+=point-bounds.center;
            }
            else if (!duffle && !root)
                model.position += point - model.GetComponent<MeshRenderer>().bounds.center;
            item.AddComponent<BoxCollider>().size = size;
            var drop = item.AddComponent<DroppedItem>();
            if (!root || content.IsTool) drop.ownedPaints = Store.ApplyPaints(model);
            drop.Release(content,player,cashierBody);
            return drop;
        }

        internal static void Restore(CharacterController player, FloorItem saved)
        {
            var drop = Spawn(player,saved.item,GarageModel(saved.item),null,null,saved.position,saved.rotation);
            drop.body.angularVelocity = Vector3.zero;
            // Gravity settles items saved mid-drop after the menu unpauses.
        }

        internal static void CaptureGarage(GameSaveData data)
        {
            data.garageDrops.Clear();
            foreach (var drop in FindObjectsByType<DroppedItem>())
                data.garageDrops.Add(new FloorItem { item = drop.content, position = drop.transform.position,
                    rotation = drop.transform.rotation });
        }

        void Release(ItemInstance item, CharacterController player, Collider cashier)
        {
            content = item;
            var shape = GetComponent<BoxCollider>();
            Physics.IgnoreCollision(shape,player);
            if (cashier) Physics.IgnoreCollision(shape,cashier);
            // Ragdoll limbs use Ignore Raycast. Keep impacts with the actual shop.
            shape.excludeLayers = 1 << Physics.IgnoreRaycastLayer;
            body = gameObject.AddComponent<Rigidbody>();
            body.mass = IsDuffle ? 1.2f : .12f;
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
