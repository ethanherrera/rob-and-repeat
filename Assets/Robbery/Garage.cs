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
        BoxCollider cabinet;
        GameObject[] trophies;
        Material[] finishes;
        internal bool IsCabinet(Collider target)=>target==cabinet;

        internal void SyncCollection(MissionCareer progress)
        {
            if(!cabinet)
            {
                var shelf=new GameObject("Trophy wall");
                shelf.transform.SetPositionAndRotation(new Vector3(2.8f,0,-1.47f),Quaternion.Euler(0,90,0));
                Instantiate(Resources.Load<GameObject>("TrophyCabinet"),shelf.transform,false);
                cabinet=shelf.AddComponent<BoxCollider>();
                cabinet.size=new Vector3(2.16f,1.5f,.51f);
                cabinet.center=new Vector3(0,1.49f,0);
                trophies=new GameObject[Robbery.Trophies.Length];
                for(int i=0;i<trophies.Length;i++)
                {
                    var obj=Instantiate(Resources.Load<GameObject>(Robbery.TrophyModels[i]),shelf.transform,false);
                    obj.transform.localPosition=new Vector3(i==3?0:(i-1)*.64f,i==3?.889f:1.54f,0);
                    trophies[i]=obj;
                }
                finishes=Store.ApplyPaints(shelf.transform);
            }
            for(int i=0;i<trophies.Length;i++) trophies[i].SetActive(progress.displayed.Contains(Robbery.Trophies[i]));
        }

        void OnDestroy()
        {
            if(finishes!=null) foreach(var paint in finishes) if(paint) Destroy(paint);
            if(cabinet) Destroy(cabinet.gameObject);
        }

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
            SyncCollection(GameSession.Current.progress);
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
