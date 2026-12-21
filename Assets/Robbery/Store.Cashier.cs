using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        enum Task { Waiting, Threatened, ToRegister, Emptying, AfterTransfer, ToCover, Hiding }
        Task task;
        Transform mover;
        BoxCollider pile;
        int placed, collected, heldPileSize;
        float panicTime, pickupTime;
        bool carrying;
        Vector3 pickupFrom, releaseFrom;
        float releaseTime;
        Transform sliding;
        static readonly Vector3 CounterStart = new(2.62f, 0, 1.32f);
        static readonly Vector3 WorkPoint = new(1.70f, 0, 1.47f);
        // Against the coolers, leaving the staff-door approach and cross aisle open.
        static readonly Vector3 CoverPoint = new(2.42f, 0, 2.84f);
        static readonly Vector3 PileCenter = new(2.23f, 1.09f, .45f);
        public bool Directed => !Health.Dead && task != Task.Waiting;
        public bool DrawerOpened { get; private set; }
        public int CounterStacks => placed - collected;
        public bool CashAvailable => CounterStacks > 0;
        public bool Ready => pile != null && mover != null && Witnesses[0]!=null;

        void AlarmCashier() => Witnesses[0].Alarm();

        internal void RegisterOpened()
        {
            AlarmCashier();
            Noise(registerBody.bounds.center,7);
            WitnessEvent(registerBody.bounds.center+Vector3.up*.25f);
        }

        void SetUpCashier()
        {
            mover = new GameObject("Cashier pivot").transform;
            mover.SetParent(root, false);
            mover.position = Cashier.transform.position;
            Cashier.transform.SetParent(mover, true);
            cashierBody.transform.SetParent(mover, true);
            pile = Block("Counter cash",0,0,0,.37f,.07f,.44f);
            pile.isTrigger = true;
            pile.enabled = false;
        }

        void OnEnable()
        {
            ApplySignMaterial();
            if (!Cashier) return;
            Cashier.DrawerOpened += OpenTill;
            Cashier.ItemPickedUp += PickUp;
            Cashier.ItemPlaced += Place;
        }

        void OnDisable()
        {
            StopDial();
            if (!Cashier) return;
            Cashier.DrawerOpened -= OpenTill;
            Cashier.ItemPickedUp -= PickUp;
            Cashier.ItemPlaced -= Place;
        }

        void StartRegisterOrder(int taken)
        {
            task = Task.Threatened;
            placed = collected = taken;
        }

        void OpenTill() { if (!Health.Dead) DrawerOpened = true; }

        // Indices below collected are in the player's possession or discarded.
        // [collected, placed) is on the counter. Only placed can be in the hand.
        void PickUp()
        {
            if (Health.Dead || task != Task.Emptying || placed >= bundles.Length) return;
            pickupFrom = bundles[placed].position;
            pickupTime = Time.time;
            carrying = true;
        }

        void Place()
        {
            if (!carrying) return;
            carrying = false;
            sliding = bundles[placed];
            releaseFrom = Cashier.CarryPoint.position;
            releaseTime = Time.time;
            placed++;
            ArrangeCash();
            if (placed == bundles.Length)
            {
                Witnesses[0].SetHandlingCash(false);
                task = Task.AfterTransfer;
            }
        }

        public void CollectCounterStack()
        {
            if (!CashAvailable) return;
            // Keep the initial aim area until release, even as the stack shrinks.
            heldPileSize = Mathf.Max(heldPileSize, CounterStacks);
            collected++;
            ArrangeCash();
        }

        public void ReleasePile()
        {
            if (heldPileSize == 0) return;
            heldPileSize = 0;
            ArrangeCash();
        }

        void ArrangeCash()
        {
            int count = placed - collected;
            pile.enabled = count > 0;
            if (count == 0) return;
            for (int i = 0; i < count; i++)
                bundles[collected+i].position = PileSlot(i);
            count = Mathf.Max(count, heldPileSize);
            float height = .069f * ((count+3)/4);
            pile.size = new Vector3(count == 1 ? .17f : .36f, height, count <= 2 ? .21f : .43f);
            pile.transform.position = PileCenter + new Vector3(count > 1 ? .09f : 0, height/2, count > 2 ? -.11f : 0);
        }

        static Vector3 PileSlot(int i) => PileCenter +
            new Vector3((i%2)*.18f, .035f + (i/4)*.069f, -(i/2%2)*.22f);

        void FollowHand()
        {
            if (sliding)
            {
                float slide = Mathf.Clamp01((Time.time-releaseTime)/.19f);
                if (CashAvailable)
                    sliding.position = Vector3.Lerp(releaseFrom, PileSlot(placed-collected-1), slide)
                        + Vector3.up * (.045f * Mathf.Sin(Mathf.PI * slide));
                if (slide >= 1 || !CashAvailable) sliding = null;
            }
            if (!carrying) return;
            float t = Mathf.SmoothStep(0, 1, (Time.time-pickupTime)/.13f);
            bundles[placed].position = Vector3.Lerp(pickupFrom, Cashier.CarryPoint.position, t);
        }

        void AdvanceCashier(float dt)
        {
            switch (task)
            {
                case Task.Threatened:
                case Task.AfterTransfer:
                    if (!Cashier.InPanic) return;
                    panicTime += dt;
                    if (panicTime < .55f) return;
                    panicTime = 0;
                    task = placed < bundles.Length ? Task.ToRegister : Task.ToCover;
                    Cashier.Walk();
                    break;
                case Task.ToRegister:
                    if (!WalkTo(WorkPoint, 0, dt)) return;
                    task = Task.Emptying;
                    Witnesses[0].SetHandlingCash(true);
                    Cashier.Comply(bundles.Length - placed);
                    break;
                case Task.ToCover:
                    if (!WalkTo(CoverPoint, 12, dt)) return;
                    task = Task.Hiding;
                    Witnesses[0].TakeCover();
                    break;
            }
        }

        Footsteps cashierSteps;

        bool WalkTo(Vector3 destination, float finalYaw, float dt)
        {
            Vector3 delta = destination - mover.position;
            bool arrived = delta.sqrMagnitude < .0001f;
            // The model faces local -Z. Walk's 1.2 metre stride lasts 20 frames at 24 fps.
            var heading = arrived ? Quaternion.Euler(0, finalYaw, 0) : Quaternion.LookRotation(-delta);
            mover.rotation = Quaternion.RotateTowards(mover.rotation, heading, 540*dt);
            if (Quaternion.Angle(mover.rotation, heading) > 4) return false;
            if (!arrived)
            {
                var before = mover.position;
                mover.position = Vector3.MoveTowards(before, destination, 1.44f*dt);
                cashierSteps.Advance(mover, mover.position - before, .6f);
            }
            return arrived;
        }
    }
}
