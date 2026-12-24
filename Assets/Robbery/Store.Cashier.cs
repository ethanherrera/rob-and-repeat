using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        enum Task { Waiting, Threatened, ToRegister, Emptying, Stalling, ReachingAlarm, AfterTransfer, ToCover, Hiding }
        Task task;
        Transform mover;
        BoxCollider pile;
        int placed, collected, heldPileSize;
        float panicTime, pickupTime;
        bool carrying,interrupted,abandoned;
        float hesitation;
        int orderStart;
        internal bool Stalling => task is Task.Stalling or Task.ReachingAlarm;
        Vector3 pickupFrom, releaseFrom;
        float releaseTime;
        Transform sliding;
        Vector3 CounterStart => salesOrigin+sales.Point("cashier");
        Vector3 WorkPoint => CheckoutOffset + new Vector3(1.70f, 0, 1.47f);
        // Against the coolers, leaving the staff-door approach and cross aisle open.
        Vector3 CoverPoint => CheckoutOffset + new Vector3(2.42f, 0, 2.84f);
        Vector3 PileCenter => CheckoutOffset + new Vector3(2.23f, 1.09f, .45f);
        public bool Directed => !Health.Incapacitated && task != Task.Waiting;
        public bool DrawerOpened { get; private set; }
        public int CounterStacks => placed - collected;
        public bool CashAvailable => CounterStacks > 0;
        public bool Ready => pile != null && mover != null && Witnesses[0]!=null;

        void AlarmCashier() => Witnesses[0].Alarm();

        internal void RegisterOpened()
        {
            AlarmCashier();
            EmitSound(SoundEvent.Register,registerBody.bounds.center);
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
            if (!Cashier || Cashier.JewelryWorker) return;
            Cashier.DrawerOpened += OpenTill;
            Cashier.ItemPickedUp += PickUp;
            Cashier.ItemPlaced += Place;
            Cashier.AlarmPressed += SilentAlarm;
        }

        void OnDisable()
        {
            StopDial();
            if (!Cashier || Cashier.JewelryWorker) return;
            Cashier.DrawerOpened -= OpenTill;
            Cashier.ItemPickedUp -= PickUp;
            Cashier.ItemPlaced -= Place;
            Cashier.AlarmPressed -= SilentAlarm;
        }

        void StartRegisterOrder(int taken)
        {
            task = Task.Threatened;
            orderStart=placed=collected=taken;
            interrupted=abandoned=false;
        }

        void SilentAlarm()
        {
            if (Health.Incapacitated || task!=Task.ReachingAlarm) return;
            ReportCrime(Crime.Robbery);
            task=Task.Stalling;
        }

        void ResumeTransfer()
        {
            if (!Stalling) return;
            task=Task.Emptying;
            Witnesses[0].SetHandlingCash(true);
            Cashier.ResumeCash(RegisterStacks-placed);
        }

        void OpenTill() { if (!Health.Incapacitated) DrawerOpened = true; }

        // Indices below collected are in the player's possession or discarded.
        // [collected, placed) is on the counter. Only placed can be in the hand.
        void PickUp()
        {
            if (Health.Incapacitated || task != Task.Emptying || placed >= RegisterStacks) return;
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
            if (placed == RegisterStacks)
            {
                Witnesses[0].SetHandlingCash(false);
                task = Task.AfterTransfer;
            }
            else if (!interrupted && 2*(placed-orderStart)>=RegisterStacks-orderStart &&
                Witnesses[0].Mind.Disposition is Disposition.Deceptive or Disposition.Defiant &&
                Witnesses[0].OrderPressure<.4f && recentShot<=0)
            {
                // Change task only after the bundle is safely on the counter.
                interrupted=true;
                hesitation=0;
                task=Task.Stalling;
                Witnesses[0].SetHandlingCash(false);
                Cashier.Refuse();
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

        Vector3 PileSlot(int i) => PileCenter +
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
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Freeze==true) return;
#endif
            switch (task)
            {
                case Task.Stalling:
                case Task.ReachingAlarm:
                    var clerk=Witnesses[0];
                    if (clerk.OrderPressure>.72f || recentShot>0) { ResumeTransfer(); break; }
                    hesitation+=dt;
                    if (task==Task.Stalling && hesitation>1.4f && hesitation<3 &&
                        clerk.Mind.Disposition==Disposition.Deceptive && Dispatch.Heat==Crime.None &&
                        !clerk.Mind.Watched && Cashier.InPanic)
                    {
                        task=Task.ReachingAlarm;
                        Cashier.PressAlarm();
                    }
                    // If left unattended, abandon the remaining money for manual looting.
                    if (hesitation>6 && !clerk.Mind.ThreatVisible)
                    {
                        abandoned=true;
                        task=Task.ToCover;
                        Cashier.Walk();
                    }
                    break;
                case Task.Threatened:
                case Task.AfterTransfer:
                    if (!Cashier.InPanic) return;
                    panicTime += dt;
                    float delay=task==Task.Threatened ? .38f+.7f*Witnesses[0].Mind.Resistance : .55f;
                    if (panicTime<delay) return;
                    panicTime = 0;
                    task = placed < RegisterStacks ? Task.ToRegister : Task.ToCover;
                    Cashier.Walk();
                    break;
                case Task.ToRegister:
                    if (!WalkTo(WorkPoint, 0, dt)) return;
                    task = Task.Emptying;
                    Witnesses[0].SetHandlingCash(true);
                    Cashier.Comply(RegisterStacks - placed);
                    break;
                case Task.ToCover:
                    if (!WalkTo(CoverPoint, 12, dt)) return;
                    task=abandoned ? Task.Waiting : Task.Hiding;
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
                mover.position += AvoidPlayer(before,Vector3.ClampMagnitude(delta,TravelDistance(1.44f,dt,Health)),Floor(transform.position));
                cashierSteps.Advance(mover, mover.position - before, .6f);
            }
            return arrived;
        }
    }
}
