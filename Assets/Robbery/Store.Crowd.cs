using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        ActorProfiles.Crowd crowd;
        float nextEscape,recentShot;
        internal sealed partial class Witness
        {
            float refusedFor,complianceAge,pressure,secondThoughts,duckCooldown;
            internal void Gunfire(Vector3 origin)
            {
                if (Activity==WitnessActivity.Surrendered) Call.Reinforce(4);
                if (Fleeing) RenewFlight();
                CancelHelp();
                if (!Call.Calling || duckCooldown>0 || (origin-Pivot.position).sqrMagnitude>25) return;
                // Startle once per burst. Keep the report pending and put the phone away.
                duckCooldown=5;
                Call.Interrupt();
                if (handset) handset.gameObject.SetActive(false);
                planned=false;
                alarmAge=0;
                Mind.Reset();
                TakeCover(true);
            }
            bool refused,returning;
            internal bool Refusing => refusedFor>0;
            internal float OrderPressure => pressure;

            internal bool Resist(Store shop,WeaponType weapon)
            {
                if (refused || PerformingOrder || Fleeing || Restrained || Actor.Recovering ||
                    Activity!=WitnessActivity.None || Mind.Disposition!=Disposition.Defiant ||
                    shop.recentShot>0 || Health.Remaining<ActorHealth.Maximum ||
                    Call.Known>=Crime.Assault || pressure>.3f) return false;
                float distance=Vector3.Distance(Head.position,shop.transform.position);
                // Defiant civilians can refuse a knife once even at arm's length.
                if (weapon!=WeaponType.Knife && (distance<1.65f || Mind.Resistance<.58f)) return false;
                StopRetreat();
                Alarm();
                refused=true;
                refusedFor=1.2f;
                replayingGasp=false;
                Call.Interrupt();
                if (handset) handset.gameObject.SetActive(false);
                Actor.Refuse();
                return true;
            }

            internal void ObservePressure(Store shop,bool armed,float dt)
            {
                if (!Call.Panicked || Restrained) return;
                duckCooldown=Mathf.Max(0,duckCooldown-dt);
                retryExit=Mathf.Max(0,retryExit-dt);
                refusedFor=Mathf.Max(0,refusedFor-dt);
                bool close=Mind.ThreatVisible && (Mind.LastDanger-Pivot.position).sqrMagnitude<14;
                bool aimed=armed && Mind.Watched;
                float target=shop.recentShot>0 ? 1 : aimed ? (close ? 1 : .85f) :
                    close && armed ? .57f : Mind.Watched ? .3f : 0;
                pressure=Mathf.MoveTowards(pressure,target,dt*(target>pressure ? 3 : .48f));
                if (Refusing && shop.recentShot>0)
                {
                    refusedFor=0;
                    Actor.EndRetreat();
                }
                if (Activity==WitnessActivity.Surrendered)
                {
                    complianceAge+=dt;
                    if (aimed) Call.Reinforce(2.4f);
                }
                if (Actor.Recovering && returning && aimed && Call.Known!=Crime.None)
                {
                    Call.Threaten(3);
                    TakeCover();
                    returning=false;
                }
                if (!Actor.Recovering && alarmAge>1.3f) returning=false;
            }

            float ComplianceRate(Store shop)
            {
                if (Activity!=WitnessActivity.Surrendered || recoveringIncident) return 1;
                if (pressure>.78f) return .12f;
                float rate=.75f+Mind.Resistance+.3f*Mind.Fear;
                if (Mind.Unwatched>2) rate+=.35f;
                if (Mind.Encouraged>0 || shop.Dispatch.OnScene) rate+=.4f;
                if (Mind.Disposition==Disposition.Deceptive) rate+=.55f;
                if (Mind.Type==Persona.Coward) rate*=.68f;
                return Mathf.Clamp(rate-pressure,.3f,2.8f);
            }

            internal void SeePeer(Witness other)
            {
                if (other.Fleeing || other.Refusing) Mind.Encourage();
                else if (other.Activity==WitnessActivity.Surrendered)
                    pressure=Mathf.Max(pressure,.35f);
            }
        }

        void CastCivilians()
        {
            crowd=ActorProfiles.Load().crowd;
            // Independent visit-local draws. Avoid changing loot, actor art or cop RNG.
            var random=new System.Random(Mathf.RoundToInt(Witnesses[0].Mind.Nerve*10000000));
            float Roll() => (float)random.NextDouble();
            int budget=Mathf.Max(0,crowd.difficultLimit);
            int start=random.Next(Witnesses.Length);
            for(int i=0;i<Witnesses.Length;i++)
            {
                var mind=Witnesses[(start+i)%Witnesses.Length].Mind;
                var trait=Disposition.Ordinary;
                if (i<budget && Roll()<crowd.difficultChance)
                {
                    float r=Roll();
                    trait=r<.52f ? Disposition.Defiant :
                        !mind.Staff && r>.82f ? Disposition.Opportunist : Disposition.Deceptive;
                }
                else if (!mind.Staff && Roll()<.24f) trait=Disposition.Protector;
                mind.Blend(trait,Roll(),Roll(),crowd.resolve);
            }
        }
    }
}
