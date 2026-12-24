using UnityEngine;

namespace RobAndRepeat
{
    public sealed class DroppedItem : MonoBehaviour
    {
        [SerializeField] ItemInstance content;
        internal ItemInstance Content => content;
        internal bool ShelfStock;
        public bool IsDuffle => content.IsDuffle;
        public int Cash => content.Cash;
        Rigidbody body;
        Material[] ownedPaints;

        void OnDestroy()
        {
            if (ownedPaints != null)
                foreach (var paint in ownedPaints) Destroy(paint);
        }

        internal static Transform GarageModel(ItemInstance item) => item.IsBag
            ? Resources.Load<GameObject>(item.Bag.model).transform
            : Resources.Load<GameObject>("CornerShop").transform.Find("Bundle0");

        internal static DroppedItem PlaceMissionItem(CharacterController player,ItemInstance item,Transform root,Vector3 position)
        {
            var drop=Spawn(player,item,null,root,null,position,Quaternion.identity);
            drop.body.collisionDetectionMode=CollisionDetectionMode.Discrete;
            drop.body.isKinematic=true;
            drop.enabled=false;
            return drop;
        }

        static Vector3 Size(ItemInstance item) => item.Goods!=null ? Vector3.one*.18f : item.MissionItem ? new Vector3(.27f,.27f,.23f) : item.IsWeapon ? new Vector3(.30f,.06f,.16f) : item.IsAccess ? new Vector3(.08f,.022f,.13f) : item.IsJewelry ? new Vector3(.22f,.07f,.22f) : item.IsMagazine ? new Vector3(.085f,.055f,.19f) :
            item.IsMedicine ? (item.IsShot ? new Vector3(.039f,.15f,.039f) : new Vector3(.09f,.13f,.09f)) :
            item.IsCutters ? new Vector3(.32f,.05f,.22f) : item.IsBullet ? new Vector3(.095f,.045f,.08f) : item.IsLockpick ? new Vector3(.20f,.035f,.21f) : item.IsZipTie ? new Vector3(.105f,.019f,.28f) : item.IsBag ? item.Bag.size : new Vector3(.16f,.069f,.205f);

        internal static bool TryDrop(CharacterController player, ItemInstance content, Transform source, Transform root = null, Collider cashierBody = null)
        {
            return TryRelease(player,content,source,root,cashierBody,
                player.transform.position+Vector3.up*(player.height*.64f),player.transform.rotation);
        }

        internal static bool TryRelease(CharacterController player,ItemInstance content,Transform source,
            Transform root,Collider cashierBody,Vector3 origin,Quaternion facing)
        {
            var size=Size(content);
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
                var cue = ItemSounds.Resolve(content.definitionId, ItemAction.Drop);
                if (cue != Cue.Silent)
                {
                    var sound = SpatialSound.Attach(drop.gameObject, cue);
                    if (sound.clip) sound.Play();
                }
                Physics.SyncTransforms();
                return true;
            }
            return false;
        }

        static void FitPart(Transform model,Vector3 size,Vector3 center)
        {
            model.localRotation=Quaternion.identity;
            var mesh=model.GetComponentInChildren<MeshRenderer>();
            var scale=mesh.localBounds.size;
            model.localScale=new Vector3(size.x/scale.x,size.y/scale.y,size.z/scale.z);
            model.position+=center-mesh.bounds.center;
        }

        static DroppedItem Spawn(CharacterController player, ItemInstance content, Transform source,
            Transform root, Collider cashierBody, Vector3 point, Quaternion rotation)
        {
            bool duffle = content.IsBag;
            if (duffle) source=GarageModel(content);
            var size = Size(content);
            var item = new GameObject(content.IsWeapon ? content.WeaponInfo.Name : content.IsAccess ? content.AccessName : content.IsJewelry ? content.UnitName : content.IsAmmo ? "Dropped "+content.AmmoLabel : content.IsTool ? "Dropped "+content.ToolLabel : duffle ? "Dropped "+content.Bag.title : "Dropped cash");
            item.transform.SetParent(root,false);
            item.transform.SetPositionAndRotation(point,rotation);
            if (content.IsWeapon) source=Resources.Load<GameObject>(content.WeaponInfo.Model).transform;
            if (content.IsAccess) source=Resources.Load<GameObject>(content.AccessModel).transform;
            if (content.IsJewelry) source=Jewelry.Get(content.definitionId).Model.transform;
            if (content.IsTool) source=Resources.Load<GameObject>(content.Goods!=null ? "Merchandise/"+content.definitionId : content.IsCutters ? "ReserveCutters" : content.IsMedicine ? content.MedicineModel : content.IsLockpick?"Lockpicks":"ZipTies").transform;
            if (content.IsAmmo)
                source=Resources.Load<GameObject>("Parts/R19"+(content.IsBullet ? "Casing" :
                    content.Rounds>0 ? "LoadedMagazine" : "EmptyMagazine")).transform;
            var model = Instantiate(source,item.transform,true);
            model.localPosition = Vector3.zero;
            model.rotation = rotation * source.rotation;
            model.gameObject.SetActive(true);
            // The garage uses the imported bundle directly, with its shop-space origin.
            if (content.IsAmmo)
            {
                // Imported weapon parts have different pivots. Fit their local bounds to a floor pickup.
                if (content.IsMagazine) FitPart(model,size,point);
                else
                {
                    // Assemble a small bundle from the pistol's brass and projectile meshes.
                    var tip=Resources.Load<GameObject>("Parts/R19Projectile").transform;
                    int count=Mathf.Min(content.Quantity,3);
                    for (int i=0;i<count;i++)
                    {
                        var center=point+rotation*Vector3.right*((i-(count-1)*.5f)*.03f);
                        var casing=i==0 ? model : Instantiate(source,item.transform,false);
                        FitPart(casing,new Vector3(.027f,.027f,.053f),center-rotation*Vector3.forward*.012f);
                        FitPart(Instantiate(tip,item.transform,false),new Vector3(.023f,.023f,.027f),center+rotation*Vector3.forward*.026f);
                    }
                }
            }
            else if (content.IsWeapon)
            {
                WeaponLoadout.PrepareProp(model);
                var meshes=model.GetComponentsInChildren<MeshRenderer>();
                var bounds=meshes[0].bounds;
                foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
                model.localScale*=.29f/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
                bounds=meshes[0].bounds;
                foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
                model.position+=point-bounds.center;
            }
            else if (content.IsAccess || content.IsTool || content.IsJewelry)
            {
                if (content.IsLockpick || content.IsZipTie) foreach (Transform part in model)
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
            if (!root || duffle || content.IsWeapon || content.IsAccess || content.IsJewelry || content.IsTool || content.IsAmmo) drop.ownedPaints = Store.ApplyPaints(content.IsAmmo ? item.transform : model);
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
            shape.excludeLayers = Physics.IgnoreRaycastLayer;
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
