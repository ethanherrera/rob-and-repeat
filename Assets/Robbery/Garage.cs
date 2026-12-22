using UnityEngine;

namespace RobAndRepeat
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class Garage : MonoBehaviour
    {
        [SerializeField] Camera eyes;
        [SerializeField] BoxCollider exitDoor;
        [SerializeField] BoxCollider chest;

        [SerializeField] BoxCollider typewriter;
        [SerializeField] BoxCollider carriage;
        [SerializeField] BoxCollider computer;
        internal bool IsComputer(Collider target) => target == computer;
        internal bool IsTypewriter(Collider target) => target == typewriter || target == carriage;
        internal bool IsChest(Collider target) => target == chest;
        internal bool IsExit(Collider target) => target == exitDoor;

        AudioSource typewriterReturn;

        internal void PlaySaveSound()
        {
            if (!typewriterReturn)
            {
                var origin = new GameObject("Typewriter return");
                origin.transform.SetParent(typewriter.transform, false);
                origin.transform.position = (carriage ? carriage : typewriter).bounds.center;
                typewriterReturn = SpatialSound.Attach(origin, Cue.TypewriterReturn);
            }
            if (typewriterReturn.clip) typewriterReturn.Play();
        }

        void OnEnable()
        {
            var room=RoomDefinition.Load("Garage");
            if (!chest)
            {
                var anchor = new GameObject("Hard Co. storage chest");
                anchor.transform.SetPositionAndRotation(room.Point("stash"), Quaternion.Euler(0,-90,0));
                Instantiate(Resources.Load<GameObject>("HardCoStash"),anchor.transform,false);
                chest = anchor.AddComponent<BoxCollider>();
                chest.center = new Vector3(0,.382f,-.02f);
                chest.size = new Vector3(1.46f,.764f,.75f);
            }
            if (!typewriter)
            {
                var desk = new GameObject("Royale writing desk");
                desk.transform.position = room.Point("typewriter");
                Instantiate(Resources.Load<GameObject>("RoyaleDesk"),desk.transform,false);
                BoxCollider Solid(Vector3 center, Vector3 size)
                {
                    var box = desk.AddComponent<BoxCollider>();
                    box.center = center;
                    box.size = size;
                    return box;
                }
                Solid(new Vector3(0,.4f,0),new Vector3(1.75f,.8f,.846f));
                Solid(new Vector3(.6f,1.12f,-.16f),new Vector3(.36f,.64f,.36f));
                typewriter = Solid(new Vector3(0,.934f,.033f),new Vector3(.64f,.26f,.493f));
                // The paper and carriage are also part of the interaction target.
                carriage = Solid(new Vector3(0,1.19f,-.132f),new Vector3(.71f,.255f,.14f));
            }
            if (!computer)
            {
                var desk = Instantiate(Resources.Load<GameObject>("BananaDesk"),
                    room.Point("computer"),Quaternion.Euler(0,-90,0));
                var table = desk.AddComponent<BoxCollider>();
                table.center = new Vector3(0,.39f,0);
                table.size = new Vector3(1.60f,.78f,.78f);
                computer = desk.AddComponent<BoxCollider>();
                computer.center = new Vector3(0,1.09f,-.17f);
                computer.size = new Vector3(.736f,.62f,.24f);
            }
            // Use the same camera controller, HUD and menus as the job.
            if (!eyes.TryGetComponent<Robbery>(out _)) eyes.gameObject.AddComponent<Robbery>();
        }
    }
}
