using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        enum Task { Waiting, Threatened, ToRegister, Emptying, AfterTransfer, ToCorner, Hiding }
        Task task;
        Transform mover;
        BoxCollider pile;
        int placed, collected, heldPileSize;
        float panicTime, pickupTime;
        bool carrying;
        Vector3 pickupFrom, releaseFrom;
        float releaseTime;
        Transform sliding;
        static readonly Vector3 WorkPoint = new(1.70f, 0, 1.47f);
        static readonly Vector3 Corner = new(4.12f, 0, 3.92f);
        static readonly Vector3 PileCenter = new(2.23f, 1.09f, .45f);
        public bool Directed => !Health.Dead && task != Task.Waiting;
        public bool DrawerOpened { get; private set; }
        public int CounterStacks => placed - collected;
        public bool CashAvailable => CounterStacks > 0;
        public bool Ready => pile != null && mover != null;

        ActorVision cashierVision;
        AudioSource playerAlert;
        Transform head, leftEye, rightEye;
        public ActorVision CashierVision => cashierVision ??= new ActorVision();
        public Vector3 AlertAnchor => head.position + Vector3.up * .40f;

        void BindEyes()
        {
            if (head) return;
            head = Cashier.transform.Find("Torso/Head");
            leftEye = head.Find("EyeL");
            rightEye = head.Find("EyeR");
        }

        public void AlarmCashier()
        {
            if (Health.Dead || Cashier.IsPanicked) return;
            Cashier.Threaten();
            CashierVision.Confirm();
        }

        public void ReactToAttack(bool gunshot, Vector3 weaponPosition)
        {
            if (Health.Dead || Cashier.IsPanicked) return;
            BindEyes();
            if (gunshot || CanSeeWeapon(weaponPosition)) Cashier.Attacked();
        }

        public void ObserveWeapon(bool gunVisible, Vector3 gunPosition, float dt)
        {
            if (Health.Dead) return;
            BindEyes();
            var vision = CashierVision;
            if (Cashier.IsPanicked) vision.Confirm();
            bool seen = gunVisible && !vision.Confirmed && CanSeeWeapon(gunPosition);
            bool wasCalm = vision.Suspicion == 0;
            if (vision.Advance(seen, dt)) Cashier.Threaten();
            else if (wasCalm && vision.Suspicion > 0) Cashier.PlaySuspicion();
        }

        bool CanSeeWeapon(Vector3 position)
        {
            Vector3 eyes = (leftEye.position + rightEye.position) * .5f;
            // Use the animated face direction without relying on the FBX's local axes.
            Vector3 forward = Vector3.ProjectOnPlane(eyes - head.position, Vector3.up);
            return ActorVision.CanSee(eyes, forward, position, cashierBody);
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
            if (!playerAlert)
            {
                playerAlert = SpatialSound.Attach(gameObject, "Audio/PlayerAlert");
                playerAlert.spatialBlend = 0f;
            }
            CashierVision.Alerted += playerAlert.Play;
            if (!Cashier) return;
            Cashier.DrawerOpened += OpenTill;
            Cashier.ItemPickedUp += PickUp;
            Cashier.ItemPlaced += Place;
        }

        void OnDisable()
        {
            if (playerAlert) CashierVision.Alerted -= playerAlert.Play;
            if (!Cashier) return;
            Cashier.DrawerOpened -= OpenTill;
            Cashier.ItemPickedUp -= PickUp;
            Cashier.ItemPlaced -= Place;
        }

        public bool IsAimingAtCashier(Ray aim) => !Health.Dead && !Directed && Physics.Raycast(aim, out var hit, 2.5f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider == cashierBody;

        public void Threaten(int taken)
        {
            if (Health.Dead || Directed) return;
            task = Task.Threatened;
            placed = collected = taken;
            Cashier.Threaten(direct: true);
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
            if (placed == bundles.Length) task = Task.AfterTransfer;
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
                    task = placed < bundles.Length ? Task.ToRegister : Task.ToCorner;
                    Cashier.Walk();
                    break;
                case Task.ToRegister:
                    if (!WalkTo(WorkPoint, 0, dt)) return;
                    task = Task.Emptying;
                    Cashier.Comply(bundles.Length - placed);
                    break;
                case Task.ToCorner:
                    if (!WalkTo(Corner, 35, dt)) return;
                    task = Task.Hiding;
                    cashierBody.size = new Vector3(.7f,1.05f,.72f);
                    cashierBody.center = Vector3.down*.445f;
                    Cashier.TakeCover();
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
