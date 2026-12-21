using System;
using UnityEngine;

namespace RobAndRepeat
{
    [RequireComponent(typeof(Animator))]
    public sealed class CashierReactions : MonoBehaviour
    {
        Animator actor;
        AudioSource hitGrunt, gasp, suspicion;
        int remaining;
        bool holding, opening, arming, hiding;
        public bool IsPanicked { get; private set; }
        public event Action DrawerOpened, ItemPickedUp, ItemPlaced, ItemReleased, AlarmPressed;
        public Transform CarryPoint { get; private set; }

        void Awake()
        {
            actor = GetComponent<Animator>();
            var head = transform.Find("Torso/Head").gameObject;
            hitGrunt = SpatialSound.Attach(head, "Audio/HitGrunt");
            gasp = SpatialSound.Attach(head, "Audio/NpcGasp");
            suspicion = SpatialSound.Attach(head, "Audio/NpcSuspicion");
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

        public bool CanCompliment => !IsPanicked && !actor.IsInTransition(0) &&
            actor.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle");

        public void Talk()
        {
            if (!CanCompliment) return;
            actor.CrossFadeInFixedTime("Base Layer.Happy", .12f, 0, 0f);
        }

        public void PlaySuspicion()
        {
            if (suspicion.clip && !suspicion.isPlaying) suspicion.Play();
        }

        public void Threaten(bool direct = false)
        {
            if (!IsPanicked) PlayReaction("Gasp", .08f);
            else if (!direct) return;
            suspicion.Stop();
            if (gasp.clip) gasp.Play();
        }

        public void PlayHitGrunt()
        {
            suspicion.Stop();
            if (!hitGrunt.clip) return;
            hitGrunt.Stop();
            hitGrunt.Play();
        }

        public void Attacked() => Threaten();

        public bool InPanic => !actor.IsInTransition(0) &&
            actor.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Panic");

        public void Walk() => PlayReaction("Walk");

        public void Comply(int count)
        {
            if (hiding || count < 1 || remaining > 0) return;
            PlayReaction("OpenRegister");
            opening = true;
            remaining = count;
            actor.SetBool("Finished", false);
        }

        public void Refuse()
        {
            if (!hiding) PlayReaction("Refuse");
        }

        public void PressAlarm()
        {
            if (hiding) return;
            PlayReaction("Alarm");
            arming = true;
        }

        public void TakeCover()
        {
            if (hiding) return;
            hiding = true;
            PlayReaction("TakeCover");
        }

        public void Recover()
        {
            if (!hiding || !actor.GetCurrentAnimatorStateInfo(0).IsName("Hide")) return;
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
            hiding = false;
            IsPanicked = false;
        }
    }
}
