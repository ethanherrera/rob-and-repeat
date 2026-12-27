using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        public enum OfficeTarget { None, OpenDoor, CloseDoor, OpenSafe, CloseSafe, Cash, PickDoor, PickSafe, Jewelry, Glass, GlassPanel }
        LockPuzzle doorLock, safeLock;
        internal LockPuzzle Puzzle(OfficeTarget target) => target==OfficeTarget.PickSafe ? safeLock : focusedDoorLock ?? doorLock;
        BoxCollider staffDoor, safeDoor, safeCash;
        Transform[] safeBundles;
        int safeRemaining;
        bool staffOpen, safeOpen;
        AudioSource staffDoorSound, safeDoorSound;
        public bool SafeEmpty => safeRemaining == 0;

        internal static void SetDoor(ref bool state, bool open, AudioSource sound)
        {
            if (state == open) return;
            state = open;
            if (!sound.clip) return;
            sound.Stop();
            sound.Play();
        }

        BoxCollider OfficeBlock(string name,float x,float y,float z,float w,float h,float d) =>
            Block(name,x+OfficeOffset.x,y,z+OfficeOffset.z,w,h,d);

        void BuildOffice()
        {
            doorLock=LockPuzzle.Roll();
            safeLock=LockPuzzle.Roll();
            var room = PlaceRoom(officeRoom,officeOrigin,restricted:true);
            if (Royale) BuildGlassPanel(room);
            var safe = Instantiate(Resources.Load<GameObject>("SafeSmall"), room, false).transform;
            safe.position = officeOrigin+officeRoom.Point("SafeSmall");
            staffDoor = Royale ? Leaf(room,"OFFICELeaf",6.1f,7.2f,.98f) : Hinged(room.Find("StaffDoor"),4.08f,1.13f,4.86f,.976f,2.22f,.08f);
            staffDoorSound = SpatialSound.Attach(staffDoor.gameObject, Cue.OfficeDoorOpen);
            safeDoor = Hinged(safe.Find("Door"),5.12f,.764f,7.69f,.60f,.512f,.133f);
            if (Royale)
            {
                var reader=Instantiate(Resources.Load<GameObject>("SafeReader"),safeDoor.transform);
                reader.transform.localPosition=new Vector3(.162f,.04f,-.078f);
                reader.transform.localRotation=Quaternion.Euler(90,0,0);
            }
            safeDoorSound = SpatialSound.Attach(safeDoor.gameObject, Cue.SafeDoorOpen);
            OfficeBlock("Safe back",5.1f,.764f,8.212f,.62f,.572f,.066f);
            foreach (int side in new[]{-1,1})
            {
                OfficeBlock("Safe side",5.1f+side*.28f,.764f,7.96f,.06f,.572f,.49f);
                OfficeBlock("Safe panel",5.1f,.764f+side*.253f,7.96f,.62f,.066f,.49f);
            }
            safeCash = OfficeBlock("Safe cash",5.1f,.685f,7.91f,.37f,.276f,.22f);
            safeCash.isTrigger = true;
            var lamp = new GameObject("Office light").AddComponent<Light>();
            lamp.transform.SetParent(room,false);
            lamp.transform.position = OfficeOffset + new Vector3(4.08f,2.9f,6.65f);
            lamp.type = LightType.Point;
            lamp.range = 5;
            lamp.intensity = 5;
        }

        void FillSafe()
        {
            safeBundles = new Transform[Budget.safe.count];
            safeRemaining = safeBundles.Length;
            for (int i=0; i<safeRemaining; i++)
            {
                var stack = Instantiate(bundles[i], root, true);
                stack.position = OfficeOffset + new Vector3(5.1f + (i%2 == 0 ? -.095f : .095f),.582f+.069f*(i/2),7.91f);
                safeBundles[i] = stack;
            }
        }

        BoxCollider Hinged(Transform hinge,float x,float y,float z,float w,float h,float d)
        {
            var box = OfficeBlock(hinge.name+" collision",x,y,z,w,h,d);
            // Preserve the imported mesh axis conversion underneath a world-up pivot.
            var pivot = new GameObject(hinge.name+" pivot").transform;
            pivot.SetParent(root,false);
            pivot.position = hinge.position;
            hinge.SetParent(pivot,true);
            box.transform.SetParent(pivot,true);
            return box;
        }

        // Test each small swing step so neither door can push the player through a wall.
        static void Swing(BoxCollider door, float angle, float dt, CharacterController player)
        {
            var hinge = door.transform.parent;
            var target = Quaternion.Euler(0,angle,0);
            if (hinge.rotation == target) return;
            var before = hinge.rotation;
            hinge.rotation = Quaternion.RotateTowards(before,target,Mathf.Min(10,dt*210));
            if (Physics.ComputePenetration(door,door.transform.position,door.transform.rotation,
                player,player.transform.position,player.transform.rotation,out _,out _))
                hinge.rotation = before;
            Physics.SyncTransforms();
        }

        internal string RequiredAccess(OfficeTarget target) => !Royale ? null : target switch
        {
            OfficeTarget.PickDoor => ItemDefinition.StaffKey,
            OfficeTarget.PickSafe => ItemDefinition.StaffCard,
            _ => null
        };

        internal bool StaffPassage { get; private set; }
        bool TryAccess(LockPuzzle puzzle,OfficeTarget target,Backpack pack,Vector3 at)
        {
            string id=RequiredAccess(target);
            if (id==null || pack==null || pack.SmallestStack(id)<0) return false;
            puzzle.UnlockWithCredential();
            SpatialSound.PlayAt(ItemSounds.Resolve(id,ItemAction.Use),at);
            return true;
        }

        // All staff thresholds face the sales floor (-Z) in the building frame.
        // Use the fixed hinge plane even when the leaf has swung away from it.
        bool NeedsDoorKey(BoxCollider door,bool open,LockPuzzle puzzle,Ray ray,bool pressed,Backpack pack)
        {
            if (open || puzzle==null || puzzle.Solved || ray.origin.z>door.transform.parent.position.z)
                return false;
            return !pressed || !TryAccess(puzzle,OfficeTarget.PickDoor,pack,door.bounds.center);
        }

        public OfficeTarget UpdateOffice(Ray ray, bool pressed, float dt, CharacterController player,
            bool dangerPressed=false, Backpack pack=null, bool fromLockpick=false)
        {
            TargetTray=null;
            StaffPassage=false;
            if (Royale) CloseStaffPassages();
            focusedDoorLock=null;
            foreach (var leaf in doors) Swing(leaf.Box,leaf.Open ? leaf.Angle : 0,dt,player);
            Swing(staffDoor,staffOpen ? -90 : 0,dt,player);
            Swing(safeDoor,safeOpen ? -105 : 0,dt,player);
            if (!Physics.Raycast(ray,out var hit,2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
                return OfficeTarget.None;
            if (Royale)
            {
                if (hit.collider==glassPanel && !glassDisabled)
                {
                    var raid=RaidFacts.Active;
                    if(pressed && raid!=null && !raid.inspected)
                    {
                        raid.inspected=true;
                        SpatialSound.PlayAt(Cue.ElectronicPart,hit.point);
                        return OfficeTarget.GlassPanel;
                    }
                    if(!dangerPressed && !(pressed && pack!=null && pack.UseTool(pack.SmallestStack("bypass"))))
                        return OfficeTarget.GlassPanel;
                    if(raid!=null) { raid.inspected=true;raid.disabled=true; }
                    if(!dangerPressed) bypassSeconds=60;
                    glassDisabled=true;
                    foreach (var device in glassDevices)
                    {
                        device.Find("Armed").GetComponent<Renderer>().enabled=false;
                        device.Find("Disarmed").GetComponent<Renderer>().enabled=true;
                    }
                    SpatialSound.PlayAt(Cue.SecurityBypass,hit.point);
                    return OfficeTarget.None;
                }
                if (panes.ContainsKey(hit.collider))
                {
                    if (dangerPressed) BreakGlass(hit,ray.direction);
                    return OfficeTarget.Glass;
                }
                var interaction=ShowroomTarget(hit.collider,pressed,pack,ray,fromLockpick);
                if (interaction!=OfficeTarget.None) return interaction;
            }
            if (hit.collider == staffDoor)
            {
                StaffPassage=true;
                if (NeedsDoorKey(staffDoor,staffOpen,doorLock,ray,pressed,pack)) return OfficeTarget.PickDoor;
                if (pressed)
                {
                    if (!fromLockpick) EmitSound(SoundEvent.Door,staffDoor.bounds.center);
                    SetDoor(ref staffOpen, !staffOpen, staffDoorSound);
                    if (staffOpen)
                    {
                        if (!fromLockpick) AlarmCashier();
                        WitnessEvent(staffDoor.bounds.center);
                    }
                }
                return staffOpen ? OfficeTarget.CloseDoor : OfficeTarget.OpenDoor;
            }
            if (hit.collider == safeDoor)
            {
                if (!safeLock.Solved && !(pressed && TryAccess(safeLock,OfficeTarget.PickSafe,pack,hit.point))) return OfficeTarget.PickSafe;
                if (pressed)
                {
                    if (!fromLockpick) EmitSound(SoundEvent.Safe,safeDoor.bounds.center);
                    SetDoor(ref safeOpen, !safeOpen, safeDoorSound);
                    if (safeOpen)
                    {
                        var raid=RaidFacts.Active;
                        raid?.OpenSafe(this);
                        if(raid?.Special(this) is string id)
                        {
                            var item=ItemInstance.Create(id);
                            DroppedItem.PlaceMissionItem(player,item,root,safeCash.bounds.center+Vector3.up*.51f);
                            raid.Issue(item);
                        }
                        TriggerAlarm(safeDoor.bounds.center);
                    }
                }
                return safeOpen ? OfficeTarget.CloseSafe : OfficeTarget.OpenSafe;
            }
            if (hit.collider == safeCash && safeOpen && safeDoor.transform.parent.rotation == Quaternion.Euler(0,-105,0))
                return OfficeTarget.Cash;
            return OfficeTarget.None;
        }

        public void TakeSafeStack() => safeBundles[--safeRemaining].gameObject.SetActive(false);
    }
}
