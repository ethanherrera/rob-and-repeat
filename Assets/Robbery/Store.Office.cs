using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        public enum OfficeTarget { None, OpenDoor, CloseDoor, OpenSafe, CloseSafe, Cash, PickDoor, PickSafe }
        LockPuzzle doorLock, safeLock;
        internal LockPuzzle Puzzle(OfficeTarget target) => target==OfficeTarget.PickSafe ? safeLock : doorLock;
        BoxCollider staffDoor, safeDoor, safeCash;
        Transform[] safeBundles;
        int safeRemaining;
        bool staffOpen, safeOpen;
        AudioSource staffDoorSound, safeDoorSound;
        public bool SafeEmpty => safeRemaining == 0;

        void BuildOffice()
        {
            doorLock=LockPuzzle.Roll();
            safeLock=LockPuzzle.Roll();
            var room = Instantiate(Resources.Load<GameObject>("BackOffice"), root, false).transform;
            room.position = new Vector3(4.08f,0,4.9f);
            var safe = Instantiate(Resources.Load<GameObject>("SafeSmall"), room, false).transform;
            safe.position = new Vector3(5.1f,.45f,7.98f);
            foreach (string part in new[]{"LeftWall","RightWall","BackWall","Desk","SwivelChair",
                "FilingCabinet","StockRack","Radiator","WallShelves","CCTVMonitor","WindowBlinds","SafeStand"})
                room.Find(part).gameObject.AddComponent<BoxCollider>();

            Block("Office ceiling",4.08f,3.35f,6.7f,3.8f,.1f,3.6f);
            Block("Back left",-.705f,1.65f,4.85f,8.59f,3.3f,.1f);
            Block("Back right",5.275f,1.65f,4.85f,1.41f,3.3f,.1f);
            Block("Lintel",4.08f,2.77f,4.85f,1,1.06f,.1f);
            staffDoor = Hinged(room.Find("StaffDoor"),4.08f,1.13f,4.86f,.976f,2.22f,.08f);
            staffDoorSound = SpatialSound.Attach(staffDoor.gameObject, "Audio/OfficeDoorOpen");
            safeDoor = Hinged(safe.Find("Door"),5.12f,.764f,7.69f,.60f,.512f,.133f);
            safeDoorSound = SpatialSound.Attach(safeDoor.gameObject, "Audio/SafeDoorOpen");
            Block("Safe back",5.1f,.764f,8.212f,.62f,.572f,.066f);
            foreach (int side in new[]{-1,1})
            {
                Block("Safe side",5.1f+side*.28f,.764f,7.96f,.06f,.572f,.49f);
                Block("Safe panel",5.1f,.764f+side*.253f,7.96f,.62f,.066f,.49f);
            }
            safeCash = Block("Safe cash",5.1f,.685f,7.91f,.37f,.276f,.22f);
            safeCash.isTrigger = true;
            var lamp = new GameObject("Office light").AddComponent<Light>();
            lamp.transform.SetParent(room,false);
            lamp.transform.position = new Vector3(4.08f,2.9f,6.65f);
            lamp.type = LightType.Point;
            lamp.range = 5;
            lamp.intensity = 5;
        }

        void FillSafe()
        {
            safeBundles = new Transform[bundles.Length];
            safeRemaining = safeBundles.Length;
            for (int i=0; i<safeRemaining; i++)
            {
                var stack = Instantiate(bundles[i], root, true);
                stack.position = new Vector3(5.1f + (i%2 == 0 ? -.095f : .095f),.582f+.069f*(i/2),7.91f);
                safeBundles[i] = stack;
            }
        }

        BoxCollider Hinged(Transform hinge,float x,float y,float z,float w,float h,float d)
        {
            var box = Block(hinge.name+" collision",x,y,z,w,h,d);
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

        public OfficeTarget UpdateOffice(Ray ray, bool pressed, float dt, CharacterController player)
        {
            Swing(staffDoor,staffOpen ? -90 : 0,dt,player);
            Swing(safeDoor,safeOpen ? -105 : 0,dt,player);
            if (!Physics.Raycast(ray,out var hit,2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
                return OfficeTarget.None;
            if (hit.collider == staffDoor)
            {
                if (!doorLock.Solved) return OfficeTarget.PickDoor;
                if (pressed)
                {
                    Noise(staffDoor.bounds.center,6);
                    staffOpen = !staffOpen;
                    if (staffDoorSound.clip) staffDoorSound.Play();
                    if (staffOpen)
                    {
                        AlarmCashier();
                        WitnessEvent(staffDoor.bounds.center);
                    }
                }
                return staffOpen ? OfficeTarget.CloseDoor : OfficeTarget.OpenDoor;
            }
            if (hit.collider == safeDoor)
            {
                if (!safeLock.Solved) return OfficeTarget.PickSafe;
                if (pressed)
                {
                    Noise(safeDoor.bounds.center,5);
                    safeOpen = !safeOpen;
                    if (safeDoorSound.clip)
                    {
                        safeDoorSound.Stop();
                        safeDoorSound.PlayOneShot(safeDoorSound.clip, .75f);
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
