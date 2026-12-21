using UnityEngine;

namespace RobAndRepeat
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class Garage : MonoBehaviour
    {
        [SerializeField] Camera eyes;
        [SerializeField] BoxCollider exitDoor;
        [SerializeField] BoxCollider chest;

        internal bool IsChest(Collider target) => target == chest;
        internal bool IsExit(Collider target) => target == exitDoor;

        void OnEnable()
        {
            if (!chest)
            {
                var anchor = new GameObject("Hard Co. storage chest");
                anchor.transform.SetPositionAndRotation(new Vector3(-2.72f,0,.61f), Quaternion.Euler(0,-90,0));
                Instantiate(Resources.Load<GameObject>("HardCoStash"),anchor.transform,false);
                chest = anchor.AddComponent<BoxCollider>();
                chest.center = new Vector3(0,.382f,-.02f);
                chest.size = new Vector3(1.46f,.764f,.75f);
            }
            // Use the same camera controller, HUD and menus as the job.
            if (!eyes.TryGetComponent<Robbery>(out _)) eyes.gameObject.AddComponent<Robbery>();
        }
    }
}
