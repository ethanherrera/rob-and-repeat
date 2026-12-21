using UnityEngine;

namespace RobAndRepeat
{
    [RequireComponent(typeof(Animator))]
    public sealed class CashierReactions : MonoBehaviour
    {
        static readonly int Happy = Animator.StringToHash("Base Layer.Happy");
        static readonly int Gasp = Animator.StringToHash("Base Layer.Gasp");
        Animator actor;
        public bool IsPanicked { get; private set; }

        void Awake() => actor = GetComponent<Animator>();

        public bool CanCompliment => !IsPanicked && !actor.IsInTransition(0) &&
            actor.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle");

        public void Talk()
        {
            if (!CanCompliment) return;
            actor.CrossFadeInFixedTime(Happy, .12f, 0, 0f);
        }

        public void Threaten()
        {
            if (IsPanicked) return;
            IsPanicked = true;
            actor.CrossFadeInFixedTime(Gasp, .08f, 0, 0f);
        }

        public void Attacked() => Threaten();
    }
}
