using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal sealed partial class Witness
        {
            readonly float temperament;
            float attentionTime,lookYaw,lookPitch,desiredYaw,desiredPitch;
            int glance;
            bool watching,examining;
            float alarmAge,quietTime;
            bool recoveringIncident,evacuate;
            bool Employee => Mind.Staff;
            internal bool SpreadsAlarm => !Health.Incapacitated && !Fleeing && Call.Known!=Crime.None && !Restrained;

            internal bool Inspecting => inspect>.5f;
            float inspect;

            internal void NoticeDisturbance(Vector3 source)
            {
                Mind.Hear(source);
                LookTowardSound(source);
            }

            internal void LookTowardSound(Vector3 source)
            {
                examining=false;
                // Remember the direction of the sound, never track a hidden player.
                var delta=Floor(source-Pivot.position);
                if (delta.sqrMagnitude<.001f) return;
                desiredYaw=Mathf.Clamp(Vector3.SignedAngle(-Pivot.forward,delta,Vector3.up),-38,38);
                desiredPitch=0;
                attentionTime=.9f+temperament*.5f;
            }

            // Animate attention on top of the authored idle. Use short looks rather
            // than tracking the player through the shop. The face drives vision.
            internal void Attend(Store shop,float dt,Vector3 player)
            {
                if (relocating || Mind.Choice==Intent.Freeze || Actor.Recovering ||
                    Activity!=WitnessActivity.None || Call.Calling || replayingGasp) return;
                if (InConversation && !Call.Panicked)
                {
                    desiredYaw=0;
                    desiredPitch=Gesturing ? 0 : 6*Mathf.Sin(Time.time*6);
                    lookYaw=Mathf.MoveTowards(lookYaw,0,dt*110);
                    lookPitch=Mathf.MoveTowards(lookPitch,desiredPitch,dt*55);
                    return;
                }
                attentionTime-=dt;
                if (attentionTime<=0)
                {
                    glance++;
                    bool checking=(glance&1)==1;
                    attentionTime=checking ? .65f+temperament*.6f : 1.2f+temperament*1.7f;
                    var delta=player-Head.position;
                    bool nearby=(checking || watching || Call.Panicked) && delta.sqrMagnitude<(Call.Panicked ? 64 : 10) && Sees(player);
                    float side=(glance&2)==0 ? 1 : -1;
                    examining=checking && !nearby && !Call.Panicked && wait>.35f && !Employee &&
                        Physics.Raycast(Pivot.position+Vector3.up*1.14f,-Pivot.forward,out var shelf,.85f,
                            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                        shop.browseSurfaces.Contains(shelf.collider);
                    desiredYaw=nearby ? Mathf.Clamp(Vector3.SignedAngle(-Pivot.forward,
                        Vector3.ProjectOnPlane(delta,Vector3.up),Vector3.up),-38,38)
                        : checking ? side*(Call.Panicked ? 32 : Employee ? 21 : 14) : 0;
                    desiredPitch=checking && !nearby && !Call.Panicked && wait>0 ? (Employee ? 8 : 14) : 0;
                }
                inspect=Mathf.MoveTowards(inspect,examining && !watching && wait>.35f && !Call.Panicked ? 1 : 0,dt*2.5f);
                lookYaw=Mathf.MoveTowards(lookYaw,desiredYaw,dt*85);
                lookPitch=Mathf.MoveTowards(lookPitch,desiredPitch,dt*55);
                // The animation system writes the head anew before each LateUpdate.
                var forward=Vector3.ProjectOnPlane((left.position+right.position)*.5f-Head.position,Vector3.up);
                if (forward.sqrMagnitude<.00001f) return;
                Head.rotation=Quaternion.AngleAxis(lookYaw,Vector3.up)*
                    Quaternion.AngleAxis(lookPitch,Vector3.Cross(Vector3.up,forward).normalized)*Head.rotation;
            }

            internal void EndIncident(Crime heat)
            {
                if (Fighting) EndFight();
                identified=false;
                if (Health.Incapacitated) return;
                if (source!=null && !source.Reportable) Call.Acknowledge(source.Severity);
                var witnessed=Call.Known;
                Call.EndIncident();
                if (!Call.Pending) source=null;
                if (Call.Pending || Gone || Restrained) return;
                if (Fleeing)
                {
                    peaceful=true;
                    escaping=false;
                    Actor.SetFleeing(false);
                    return;
                }
                Vision.ResetSight();
                if (!Call.Panicked) return;
                StopRetreat();
                CancelHelp();
                recoveringIncident=true;
                evacuate=!Employee || Health.Remaining<ActorHealth.Maximum || witnessed==Crime.Killing;
                quietTime=evacuate ? .65f+2.1f*temperament : 3.5f+3*temperament;
                attentionTime=0;
            }

            internal void StandUp()
            {
                shuffling=false;
                Activity=WitnessActivity.None;
                Actor.Recover();
            }

            internal void Respond(Store shop,float dt)
            {
                poseTime+=dt;
                if (checking!=null || hesitation>0 || !Call.Panicked || PerformingOrder || Restrained || Refusing ||
                    Activity==WitnessActivity.Surrendered || Actor.Recovering || replayingGasp) return;
                if (!recoveringIncident)
                {
                    ChooseResponse(shop,dt);
                    return;
                }
                if (Vision.Suspicion>0) return;
                quietTime-=dt;
                if (quietTime>0) return;
                if (Activity==WitnessActivity.Sheltering)
                {
                    StandUp();
                    return;
                }
                recoveringIncident=false;
                if (evacuate && !CarriesCredential)
                {
                    BeginFlight(evacuating:true);
                    return;
                }
                Mind.Reset();
                Call.Settle();
                Vision.ResetSight();
                Actor.Settle();
                wait=1+temperament;
                blocked=0;
                // A directed cashier finishes behind the checkout. Walk back along
                // the existing service aisle without resetting the register or its loot.
                if (counterDuty && firstOrder==null) stop=0;
                else if (route!=null && (Floor(route[stop])-Pivot.position).sqrMagnitude>.01f)
                    stop=(stop+route.Length-1)%route.Length;
            }
        }
    }
}
