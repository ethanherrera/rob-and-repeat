using UnityEngine;

namespace RobAndRepeat
{
    internal sealed partial class MissionBend
    {
        internal const int Capacity=8;
        internal const float MobilizeSeconds=3, ResponseWindow=12;
        internal const float SpawnClearance=32;
        // All shops hear the same world-space shot, even across a site handoff.
        internal void BroadcastShot(Vector3 point,float radius)
        {
            foreach(var shop in shops) if (shop) shop.HearCityShot(point,radius);
        }

        void SendFootResponse()
        {
            spawnDelay=MobilizeSeconds;
            arrivalDelay=ResponseWindow;
        }
        internal readonly CityPursuit Pursuit=new();
        internal readonly PoliceDispatch Dispatch=new();
        internal readonly ArrestMeter Arrest=new(Capacity+1);
        internal readonly PlayerStatus Status=new();
        internal readonly Store.Officer[] Roster=new Store.Officer[Capacity];
        internal CityRoutes Routes { get; private set; }
        internal int PotentialLoot => BankValue+shops[0].PotentialLoot+shops[1].PotentialLoot+shops[2].PotentialLoot;
        internal Vector3 Address(Store shop) => sites[System.Array.IndexOf(shops,shop)].localPosition;
        internal void StopAlarms() { if(bankAlarm) bankAlarm.Stop(); foreach(var shop in shops) shop.StopAlarm(); }
        internal void EndIncident(Crime peak)
        {
            foreach(var shop in shops) if (shop) shop.EndCityIncident(peak);
            arrivalDelay=spawnDelay=0;
            tracking=false;
            search.Reset();
            motion=default;
            lastApproach=default;
            Pursuit.Reset();
            ClearSites();
        }

        internal static int Strength(Crime level)=>level switch
        {
            Crime.Robbery=>2, Crime.Assault=>3, Crime.Killing=>4,
            Crime.Manhunt=>6, Crime.Lockdown=>Capacity, _=>0
        };

        internal Vector3 Lead { get; private set; }
        Vector3 motion,lastApproach;
        bool tracking;
        float arrivalDelay,spawnDelay;
        readonly DistrictSearch search=new();
        readonly System.Random approaches=new();
        readonly Vector3[] previousViews=new Vector3[6];
        float sampleIn;
        int sample;
        internal bool Responding => arrivalDelay>0;
        internal void Report(Vector3 location,bool first)
        {
            RecordSite(location);
            if (first) SendFootResponse();
            if (tracking) return;
            // If every responder is several blocks away, keep the nearest officer
            // travelling and free one unseen support slot for a local response.
            // Nearby units stay on foot through the whole incident.
            if (!first && (Lead-location).sqrMagnitude>44*44)
            {
                Store.Officer nearest=null,support=null;
                float closest=float.PositiveInfinity,farthest=-1;
                foreach(var cop in Roster)
                {
                    if (!cop.Ready || cop.Withdrawing) continue;
                    var p=CityPoint(cop.Pivot.position);
                    float distance=(p-location).sqrMagnitude;
                    if (distance<44*44) { support=null; break; }
                    if (distance<closest)
                    {
                        nearest=cop;
                        closest=distance;
                    }
                    // Keep the first officer on a tie. Only replace a hidden unit.
                    if (distance>=farthest && !cop.SeesPlayer && CanRetire(p))
                    {
                        support=cop;
                        farthest=distance;
                    }
                }
                if (support!=null && support!=nearest)
                {
                    support.EndPursuit();
                    SendFootResponse();
                }
            }
            Lead=Flat(location);
            Perimeter=Interior(Lead);
            motion=default;
            search.Reset();
            Dispatch.BreakSilence();
        }

        static Vector3 Flat(Vector3 p)=>new(p.x,0,p.z);
        internal void Noise(Vector3 world)
        {
            if (tracking) return;
            Lead=Flat(CityPoint(world));
            Perimeter=Interior(Lead);
            search.Reset();
            motion=default;
        }

        internal void Observe(bool sees,float dt)
        {
            if (sees)
            {
                var fix=Flat(CityPoint(transform.position));
                motion=tracking && dt>0 ? Vector3.Lerp(motion,Vector3.ClampMagnitude((fix-Lead)/dt,PlayerMotion.SprintSpeed*PlayerMotion.FreeRoamMultiplier),1-Mathf.Exp(-9*dt)) : default;
                Lead=fix;
                Perimeter=Interior(Lead);
                RecordSite(fix);
                arrivalDelay=0;
                search.Reset();
            }
            else
            {
                arrivalDelay=Mathf.Max(0,arrivalDelay-dt);
                if (Perimeter<0) search.Advance(this,dt,motion);
            }
            tracking=sees;
        }

        internal Vector3 Goal(int slot,int rank,Vector3 position)
        {
            // Test plausible branches from the last sighting, never from the hidden player.
            if (tracking)
            {
                if (rank==0) return Lead;
                var heading=motion.sqrMagnitude>.5f ? motion.normalized : (Lead-position).normalized;
                var shoulder=Vector3.Cross(heading,Vector3.up)*(rank%2==0 ? 1 : -1);
                var intercept=Lead+Vector3.ClampMagnitude(motion*1.35f,6)+shoulder*(1+rank*.45f);
                if (Routes.Clear(Lead,intercept) && Vector3.Distance(position,intercept)<Vector3.Distance(position,Lead)+3) return intercept;
                return Lead;
            }
            return search.Assign(slot,rank,position);
        }

        bool Hidden(Vector3 p)
        {
            var offset=p-Flat(CityPoint(transform.position));
            if (offset.sqrMagnitude<(VenueRoot ? 7*7 : 20*20)) return false;
            var direction=offset.normalized;
            bool inView=Vector3.Dot(direction,Flat(streets.InverseTransformDirection(transform.forward)).normalized)>.15f;
            foreach(var view in previousViews) inView|=Vector3.Dot(direction,view)>.15f;
            // Turning around must not reveal a new unit just behind the player.
            if (!inView && offset.sqrMagnitude>=30*30) return true;
            // A report can be across town in front of the camera. A solid building
            // must hide the entire arrival, not just the centre of the actor.
            var target=WorldPoint(Routes.Supported(p));
            var shoulder=Vector3.Cross(Vector3.up,(target-transform.position).normalized)*.48f;
            for(int side=-1;side<=1;side++)
                for(int h=0;h<3;h++)
                {
                    var point=target+shoulder*side+Vector3.up*(.1f+.93f*h);
                    if (!Physics.Linecast(transform.position,point,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                        || hit.distance>offset.magnitude-2 || hit.collider.attachedRigidbody) return false;
                }
            return true;
        }

        bool Street(Vector3 p)
        {
            if (VenueRoot) return Routes.Exterior(p);
            if (InBank(p) || (p-Parking).sqrMagnitude<100 || (p-Garden).sqrMagnitude<100) return false;
            foreach(var site in sites)
            {
                var local=Quaternion.Inverse(site.localRotation)*(p-site.localPosition);
                if (Mathf.Abs(local.x)<10 && local.z>-7 && local.z<13) return false;
            }
            return true;
        }

        internal void Reinforce(float dt)
        {
            sampleIn-=dt;
            if (sampleIn<=0)
            {
                sampleIn=.15f;
                previousViews[sample++%previousViews.Length]=Flat(streets.InverseTransformDirection(transform.forward)).normalized;
            }
            int target=Strength(Dispatch.Heat);
            int count=0,slot=-1;
            foreach(var cop in Roster) if (cop.Ready && !cop.Withdrawing) count++;
            for(int i=0;i<Roster.Length;i++)
            {
                var cop=Roster[i];
                if (cop.Ready && cop.Withdrawing && count<target)
                {
                    cop.Withdrawing=false;
                    cop.EquipPistol(PoliceDispatch.UsesFirearms(Dispatch.Heat));
                    count++;
                }
                if (!cop.Ready && slot<0) slot=i;
            }
            for(int i=Roster.Length-1;count>target && i>=0;i--)
            {
                var cop=Roster[i];
                if (!cop.Ready || cop.Withdrawing || cop.SeesPlayer) continue;
                cop.StandDown();
                cop.Withdrawing=true;
                count--;
            }
            if (count>=target || slot<0 || (spawnDelay-=dt)>0) return;
            spawnDelay=.25f;
            Routes.Focus(StreetLead);
            Vector3 best=default;
            float score=float.NegativeInfinity;
            // A 32 m arrival exclusion covers the entire hotel. Keep visibility
            // and separation tests, sampling the connected entrance level instead.
            float clearance=VenueRoot ? 7 : SpawnClearance;
            for(int i=0;i<80;i++)
            {
                // An upstairs report or a closed entrance can isolate the lead.
                // Stage outside and retry the walk as doors move.
                if (i==40 && VenueRoot && float.IsNegativeInfinity(score)) Routes.Focus(venueApproach);
                // A long exposed platform may have no hidden approach in
                // the first 36 walking metres. Expand the search as in town.
                float far=VenueRoot ? (i<40 ? 36 : 75) : (i<50 ? 55 : 75);
                if (!Routes.Candidate(approaches,VenueRoot ? 8 : 40,far,out var p) || !Street(p) ||
                    (p-StreetLead).sqrMagnitude<clearance*clearance ||
                    (p-CityPoint(transform.position)).sqrMagnitude<clearance*clearance || !Hidden(p)) continue;
                bool occupied=false;
                foreach(var cop in Roster)
                    if (cop.Ready && (CityPoint(cop.Pivot.position)-p).sqrMagnitude<16) occupied=true;
                if (occupied) continue;
                // Partners approach from the same sector. Later pairs can reinforce
                // a different street, but avoid dropping directly into the observed getaway.
                var approach=(p-Lead).normalized;
                float alignment=Vector3.Dot(lastApproach,approach);
                float value=(count%2==1 ? alignment : -.4f*alignment)-Mathf.Abs((p-StreetLead).magnitude-44)*.055f;
                if (motion.sqrMagnitude>1) value-=Mathf.Max(0,Vector3.Dot(motion.normalized,approach))*2;
                // Vary close calls only after every safety check has passed.
                value+=(float)approaches.NextDouble()*.25f;
                if (value<=score) continue;
                best=p;
                score=value;
            }
            if (float.IsNegativeInfinity(score)) return;
            lastApproach=(best-Lead).normalized;
            Active.SpawnCity(slot,WorldPoint(Routes.Supported(best)),WorldPoint(Lead));
            spawnDelay=count==0 ? .65f : count%2==1 ? 3.5f : 1.2f;
        }

        internal bool CanRetire(Vector3 p)=>Hidden(p) && (p-CityPoint(transform.position)).sqrMagnitude>(VenueRoot ? 8*8 : 30*30);
    }
}
