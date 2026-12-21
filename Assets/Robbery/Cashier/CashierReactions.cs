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

        public void Talk()
        {
            if (IsPanicked || actor.IsInTransition(0) ||
                actor.GetCurrentAnimatorStateInfo(0).fullPathHash == Happy) return;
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
