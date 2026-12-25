using System;
using UnityEngine;

namespace RobAndRepeat
{
    [RequireComponent(typeof(Animator))]
    public sealed class CashierReactions : MonoBehaviour
    {
        [SerializeField] bool jewelryWorker;
        [SerializeField] bool femaleVoice;
        internal bool JewelryWorker => jewelryWorker;
        Animator actor;
        internal ActorSounds Voice { get; private set; }
        int remaining;
        bool holding, opening, arming, hiding;
        public bool IsPanicked { get; private set; }
        public event Action DrawerOpened, ItemPickedUp, ItemPlaced, ItemReleased, AlarmPressed;
        public Transform CarryPoint { get; private set; }

        void Awake()
        {
            actor = GetComponent<Animator>();
            var head = transform.Find("Torso/Head").gameObject;
            Voice = new ActorSounds(head, femaleVoice);
            CarryPoint = transform.Find("Torso/HandR/CarryPoint");
            if (!CarryPoint)
                foreach (var part in GetComponentsInChildren<Transform>())
                    if (part.name == "CarryPoint") { CarryPoint = part; break; }
        }

        void PlayReaction(string state, float fade = .12f)
        {
            IsPanicked = true;
            remaining = 0;
            opening = arming = false;
            if (holding)
            {
                holding = false;
                ItemReleased?.Invoke();
            }
            actor.CrossFadeInFixedTime("Base Layer." + state, fade, 0, 0f);
        }

        public bool CanCompliment => !IsPanicked && !Recovering && actor.enabled && !actor.IsInTransition(0) &&
            (actor.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle") ||
             shoppingWalk && actor.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Walk"));

        public void Talk()
        {
            if (!CanCompliment) return;
            shoppingWalk=false;
            actor.CrossFadeInFixedTime("Base Layer.Happy", .12f, 0, 0f);
        }

        public void Threaten(bool direct = false, bool replay = false)
        {
            if (!IsPanicked || replay) PlayReaction("Gasp", .08f);
            else if (!direct) return;
            Voice.Gasp();
        }

        public void Attacked() => Threaten();

        public bool InPanic => !actor.IsInTransition(0) &&
            actor.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Panic");

        // The register walk was baked from Panic. Preserve the prefab's neutral
        // facial features for calm walks without overriding head motion or idle blinks.
        (Transform part, Vector3 position, Quaternion rotation, Vector3 scale)[] neutralFace;
        bool shoppingWalk, returningToIdle;

        public void PrepareNeutralWalk()
        {
            var head = transform.Find("Torso/Head");
            var parts = head.GetComponentsInChildren<Transform>(true);
            neutralFace = Array.ConvertAll(parts, part =>
                (part, part.localPosition, part.localRotation, part.localScale));
        }

        void LateUpdate()
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Freeze==true) return;
#endif
            if (!shoppingWalk || IsPanicked || !actor.enabled) return;
            // Walk can be requested after Animator evaluation, while Idle is still current.
            if (returningToIdle && !actor.IsInTransition(0) && actor.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle"))
            {
                shoppingWalk = false;
                return;
            }
            foreach (var feature in neutralFace)
            {
                if (feature.part == neutralFace[0].part) continue;
                feature.part.SetLocalPositionAndRotation(feature.position, feature.rotation);
                feature.part.localScale = feature.scale;
            }
        }

        internal void Settle()
        {
            if (hiding || Recovering || opening || holding || arming) return;
            IsPanicked=false;
            actor.speed=1;
            ShopWalk(false);
        }

        public void ShopWalk(bool moving)
        {
            if (IsPanicked) return;
            shoppingWalk = true;
            returningToIdle = !moving;
            actor.CrossFadeInFixedTime(moving ? "Base Layer.Walk" : "Base Layer.Idle",.15f,0,0f);
        }

        public void SetFleeing(bool running) => actor.speed=running?1.85f:1f;

        internal void EndRetreat() => PlayReaction("Panic");
        public void Walk() => PlayReaction("Walk");

        public void Comply(int count)
        {
            if (jewelryWorker || hiding || count < 1 || remaining > 0) return;
            PlayReaction("OpenRegister");
            opening = true;
            remaining = count;
            actor.SetBool("Finished", false);
        }

        internal void ResumeCash(int count)
        {
            if (count<=0) return;
            PlayReaction("TransferLeft",.06f);
            remaining=count;
            actor.SetBool("Finished",false);
        }

        public void Refuse()
        {
            if (!hiding) PlayReaction("Refuse");
        }

        public void PressAlarm()
        {
            if (jewelryWorker || hiding) return;
            PlayReaction("Alarm");
            arming = true;
        }

        public bool Recovering { get; private set; }

        public void TakeCover()
        {
            if (hiding) return;
            Recovering = false;
            hiding = true;
            PlayReaction("TakeCover");
        }

        public void Recover()
        {
            if (!hiding) return;
            hiding = false;
            Recovering = true;
            PlayReaction("Recover");
        }

        // Animation events carry timing only. The game owns the props and inventory.
        void OnOpen()
        {
            if (!opening) return;
            opening = false;
            DrawerOpened?.Invoke();
        }

        void OnGrab()
        {
            if (holding || remaining == 0) return;
            holding = true;
            ItemPickedUp?.Invoke();
        }

        void OnPlace()
        {
            if (!holding) return;
            holding = false;
            if (--remaining == 0) actor.SetBool("Finished", true);
            ItemPlaced?.Invoke();
        }

        void OnAlarm()
        {
            if (!arming) return;
            arming = false;
            AlarmPressed?.Invoke();
        }

        void OnRecovered()
        {
            // A renewed threat can interrupt the stand-up clip.
            if (!Recovering) return;
            Recovering = false;
            PlayReaction("Panic");
        }
    }
}
