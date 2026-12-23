using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal const float MeleeReach = 1.85f;
        RaycastHit[] obstacles = new RaycastHit[16];
        MaterialPropertyBlock hitTint;
        public ActorHealth Health => Witnesses[0].Health;

        // Only scenery occludes HUD markers. Check beyond crossing actors for walls.
        internal bool MarkerSight(Vector3 origin,Vector3 target)
        {
            var delta=target-origin;
            int count=Physics.RaycastNonAlloc(origin,delta,obstacles,delta.magnitude,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if (count==obstacles.Length) return false;
            for (int i=0;i<count;i++)
            {
                var body=obstacles[i].collider;
                if (BodyOwner(body)==null && OfficerAt(body)==null) return false;
            }
            return true;
        }

        Officer OfficerAt(Collider body)
        {
            foreach(var officer in Responders) if (officer.Body==body) return officer;
            return null;
        }

        internal float FirstSurface(Ray aim, StrikeKind kind, out bool hitSurface, out Officer hitOfficer, out RaycastHit contact, ICombatant shooter=null)
        {
            contact=default;
            hitOfficer=null;
            hitSurface = false;
            bool bullet = kind == StrikeKind.Bullet;
            float limit = bullet ? Mathf.Infinity : MeleeReach;
            // A full NonAlloc result is unordered and can omit the nearest surface.
            // Retry with room to spare, then reuse the buffer for subsequent shots.
            int count;
            while ((count = Physics.RaycastNonAlloc(aim, obstacles, limit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) == obstacles.Length)
                System.Array.Resize(ref obstacles, obstacles.Length * 2);

            for (int i = 0; i < count; i++)
            {
                var hit = obstacles[i];
                // The actor's movement box is replaced by its animated parts below.
                // Drawer and patrol hit boxes also stop a shot.
                if (hit.collider is CharacterController || shooter!=null && hit.collider==shooter.HitBox) continue;
                if (BodyOwner(hit.collider)!=null) continue;
                if (hit.distance>limit) continue;
                var officer=OfficerAt(hit.collider);
                if (officer!=null && bullet && shooter==null) continue;
                if (officer==null && hit.collider.isTrigger && hit.collider != drawerFront && hit.collider != cashTray) continue;
                contact=hit;
                hitOfficer=officer;
                hitSurface = true;
                limit = Mathf.Min(limit, hit.distance);
            }
            return limit;
        }

        void SurfaceImpact(RaycastHit hit) =>
            BulletImpacts.Hit(gameObject,hit,CityShop && city.ClearPane(hit) ? BulletSurface.Glass : null);

        public bool Strike(Ray aim, StrikeKind kind, out bool hitSurface)
        {
            if (kind==StrikeKind.Bash) { hitSurface=false; return false; }
            // Emit before damage so even a fatal first hit alerts the partner.
            if (kind==StrikeKind.Bullet) ReactToAttack(true,aim.origin);
            // Resolve one center-ray impact synchronously. ProjectileFX is visual only.
            float distance = FirstSurface(aim, kind, out hitSurface, out Officer hitOfficer,out var contact);
            bool melee = kind != StrikeKind.Bullet;
            Transform closest = null;
            Witness victim = null;
            foreach (var candidate in Witnesses)
            {
                if (candidate.Gone || candidate.Health.Incapacitated && !melee) continue;
                if (NearestPart(candidate.Parts, aim, ref distance, out var part))
                {
                    victim = candidate;
                    closest = part;
                }
            }
            if (!melee)
            {
                // Movement boxes are wider than the limbs and cannot tell an arm from a chest.
                foreach (var officer in Responders)
                {
                    if (officer.Health.Incapacitated || !officer.Pivot.gameObject.activeInHierarchy ||
                        !NearestPart(officer.Parts,aim,ref distance,out var part)) continue;
                    hitOfficer=officer;
                    victim=null;
                    closest=part;
                    hitSurface=true;
                }
                IncomingShot(aim,distance,hitOfficer,!closest && hitSurface);
            }
            // Ragdoll colliders ignore raycasts. Test visible officer parts just like fallen witnesses.
            bool fallenOfficer = false;
            if (melee)
                foreach (var officer in Responders)
                    if (officer.Health.Incapacitated && officer.Pivot.gameObject.activeInHierarchy &&
                        NearestPart(officer.Parts, aim, ref distance, out _)) fallenOfficer = true;
            if (fallenOfficer)
            {
                SpatialSound.PlayAt(CombatSounds.Impact(kind, Contact.Flesh), aim.GetPoint(distance));
                return true;
            }
            if (victim==null)
            {
                if (hitOfficer==null)
                {
                    if (hitSurface && BreakGlass(contact,aim.direction)) return false;
                    if (hitSurface && !melee) SurfaceImpact(contact);
                    else if (hitSurface) SpatialSound.PlayAt(CombatSounds.Impact(kind, Contact.Solid), aim.GetPoint(distance));
                    return false;
                }
                return HitOfficer(hitOfficer,aim,kind,distance,closest);
            }
            return HitWitness(victim,aim,kind,distance,closest);
        }

        internal bool RearTarget(RaycastHit hit,Vector3 eyes)
        {
            if (!hit.collider) return false;
            var w=BodyOwner(hit.collider);
            // A surrendered, sheltering or tied witness can still be panicked.
            // Use the same reach as looting when aiming down from standing height.
            if (w!=null) return !w.Gone && !w.BeingTied && !w.Health.Incapacitated &&
                (w.Down ? hit.distance<=2f : hit.distance<=1.45f && !w.Call.Panicked && !w.Vision.Confirmed) &&
                ActorHealth.FromBehind(-w.Pivot.forward,eyes-w.Pivot.position);
            var cop=OfficerAt(hit.collider);
            return cop!=null && cop.Ready && hit.distance<=1.45f && !cop.Vision.Confirmed &&
                (cop==Security || !Dispatch.Pursued) && ActorHealth.FromBehind(cop.Pivot.forward,eyes-cop.Pivot.position);
        }

        internal bool Bash(Ray ray,Collider intended)
        {
            if (!intended || !Physics.Raycast(ray,out var hit,2f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide) ||
                hit.collider!=intended || !RearTarget(hit,ray.origin)) return false;
            var w=BodyOwner(intended);
            return w!=null ? HitWitness(w,ray,StrikeKind.Bash,hit.distance,null) :
                HitOfficer(OfficerAt(intended),ray,StrikeKind.Bash,hit.distance,null);
        }

        static bool IsLimb(Transform part,Transform[] limbs)
        {
            if (!part) return false;
            foreach (var bone in limbs)
                if (part.IsChildOf(bone)) return true;
            return false;
        }

        bool HitOfficer(Officer hitOfficer,Ray aim,StrikeKind kind,float distance,Transform closest)
        {
            if (kind!=StrikeKind.Bash)
            {
                if (hitOfficer==Security) AlertSecurity(transform.position,Crime.Assault);
                else if (CityShop)
                {
                    CityReport(Crime.Killing,city.CityPoint(aim.origin));
                    city.OfficerAttacked(aim.origin);
                }
                else ReportCrime(Crime.Killing);
            }
            Dispatch.BreakSilence();
            var pivot=hitOfficer.Pivot;
            bool behind=ActorHealth.FromBehind(pivot.forward,aim.origin-pivot.position);
            bool limb=IsLimb(closest,hitOfficer.Limbs);
            bool alive=!hitOfficer.Health.Dead;
            bool head=closest && closest.IsChildOf(hitOfficer.Head);
            hitOfficer.Health.Hit(kind,behind,head,limb);
            if(alive&&hitOfficer.Health.Dead) RaidFacts.Active?.Kill(this,kind,head,hitOfficer==Security?"Guard":"Officer");
            CombatSounds.Hit(hitOfficer.Voice, kind, aim.GetPoint(distance), hitOfficer.Health.Dead);
            FlashParts(hitOfficer.Parts);
            hitOfficer.Flash=.12f;
            if (hitOfficer.Health.Incapacitated)
            {
                if (hitOfficer!=Security && hitOfficer.Health.Dead) Dispatch.OfficerDown();
                if (hitOfficer==Security && Taser.Owner==SecuritySlot) CancelAim();
                hitOfficer.Body.enabled=false;
                var ragdoll=pivot.gameObject.AddComponent<CashierRagdoll>();
                if (hitOfficer.Inventory!=null) hitOfficer.Inventory.Body=ragdoll;
                ragdoll.FallOfficer(hitOfficer,
                    GetComponentInParent<CharacterController>(),aim.direction*1.6f);
                var evidence=Dispatch.Incidents.Add(new Evidence(pivot,hitOfficer.Health.Injury,null,ragdoll));
                if (hitOfficer==Security || kind==StrikeKind.Bash)
                    WitnessEvent(ragdoll.Center,hitOfficer.Health.Injury,hitOfficer.Body,evidence);
                else Dispatch.Incidents.Record(evidence,ragdoll.Center);
            }
            return true;
        }

        bool HitWitness(Witness victim,Ray aim,StrikeKind kind,float distance,Transform closest)
        {
            // The ragdoll still drives the visible parts. Contact is audio-only after death.
            if (victim.Health.Incapacitated)
            {
                SpatialSound.PlayAt(CombatSounds.Impact(kind, Contact.Flesh), aim.GetPoint(distance));
                return true;
            }
            var skull = victim.Head;
            bool rear = ActorHealth.FromBehind(-victim.Pivot.forward, aim.origin - victim.Pivot.position);
            bool limb=IsLimb(closest,victim.Limbs);
            bool head=closest && closest.IsChildOf(skull);
            victim.Health.Hit(kind,rear,head,limb);
            if(victim.Health.Dead) RaidFacts.Active?.Kill(this,kind,head,"Civilian");
            victim.InterruptFight();
            victim.ReturnLoot();
            CombatSounds.Hit(victim.Actor.Voice, kind, aim.GetPoint(distance), victim.Health.Dead);
            if (!victim.Health.Incapacitated) WitnessEvent(victim.Head.position,Crime.Assault,victim.Body);
            FlashParts(victim.Parts);
            victim.Flash=.12f;
            if (!victim.Health.Incapacitated)
            {
                // Taking damage is itself a stimulus, even outside the sight cone.
                victim.Call.NewOffense(Crime.Assault,Dispatch.Heat);
                victim.Alarm(Crime.Assault);
                return true;
            }
            if (victim.Actor==Cashier)
            {
                if (carrying) bundles[placed].position = pickupFrom;
                carrying = false;
            }
            victim.Located=false;
            victim.Body.enabled = false;
            var ragdoll = victim.Pivot.gameObject.AddComponent<CashierRagdoll>();
            var controller = transform.GetComponentInParent<CharacterController>();
            victim.Inventory.Body=ragdoll;
            ragdoll.Fall(victim, controller, aim.direction * 1.6f);
            WitnessEvent(victim.Head.position,victim.Health.Injury,victim.Body,RegisterBody(victim));
            return true;
        }

        static bool NearestPart(MeshRenderer[] parts, Ray aim, ref float distance, out Transform closest)
        {
            closest = null;
            foreach (var part in parts)
            {
                if (!part.gameObject.activeInHierarchy || !part.enabled || !part.bounds.IntersectRay(aim)) continue;
                var inverse = part.transform.worldToLocalMatrix;
                var local = new Ray(inverse.MultiplyPoint3x4(aim.origin), inverse.MultiplyVector(aim.direction));
                if (!part.localBounds.IntersectRay(local, out float entry)) continue;
                float depth = Vector3.Distance(aim.origin, part.transform.TransformPoint(local.GetPoint(entry)));
                if (depth >= distance) continue;
                closest = part.transform;
                distance = depth;
            }
            return closest != null;
        }

        void FlashParts(MeshRenderer[] parts)
        {
            hitTint ??= new MaterialPropertyBlock();
            hitTint.SetColor("_BaseColor", new Color(1, .055f, .035f));
            hitTint.SetColor("_EmissionColor", new Color(.62f, .012f, .006f));
            foreach (var part in parts) part.SetPropertyBlock(hitTint);
        }

        void UpdateFlash()
        {
            foreach (var officer in Responders)
            {
                if (officer.Flash<=0) continue;
                officer.Flash-=Time.deltaTime;
                if (officer.Flash<=0)
                    foreach (var part in officer.Parts) part.SetPropertyBlock(null);
            }
            foreach (var victim in Witnesses)
            {
                if (victim.Flash<=0) continue;
                victim.Flash-=Time.deltaTime;
                if (victim.Flash<=0)
                    foreach (var part in victim.Parts) part.SetPropertyBlock(null);
            }
        }
    }
}
