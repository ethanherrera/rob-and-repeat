using UnityEngine;

namespace RobAndRepeat
{
    // A stimulus can redirect a search. Only vision can authorize a new burst.
    internal struct CombatPressure
    {
        internal float Level { get; private set; }
        internal bool Pinned { get; private set; }

        internal bool Add(float amount)
        {
            Level=Mathf.Clamp01(Level+amount);
            if (Pinned || Level<.65f) return false;
            Pinned=true;
            return true;
        }

        internal void Advance(float dt)
        {
            Level=Mathf.Max(0,Level-dt*.72f);
            if (Level<.28f) Pinned=false;
        }
    }

    public sealed partial class Store
    {
        Vector3 observedMotion;
        bool observedLastStep;
        float sourcePriority;

        // Distance is clipped to the first actual contact, including animated witnesses.
        void IncomingShot(Ray ray,float distance,Officer struck,bool hardImpact)
        {
            var impact=hardImpact ? ray.GetPoint(distance) : default;
            foreach (var cop in patrol)
            {
                if (!cop.Ready || cop==struck) continue;
                var body=cop.Body.bounds;
                bool close=NearMiss(ray,body.center,.29f,body.size.y,distance,out _);
                bool nearby=hardImpact && body.SqrDistance(impact)<1.44f;
                if (Lethal && (close || nearby)) cop.Pressure(close ? .45f : .36f);
            }
            if (hardImpact) EmitSound(SoundEvent.Impact,impact);
        }

        void ObservePartner(Officer cop,Officer partner)
        {
            if (!partner.Health.Incapacitated || cop.partnerLost ||
                !ActorVision.CanSee(cop.Eyes,cop.Head.forward,partner.Head.position,cop.Body,partner.Body)) return;
            cop.partnerLost=true;
            cop.Choice.Reset();
            cop.Pressure(.9f);
            if (!Dispatch.Pursued && !cop.SeesPlayer && leadTime<=0)
                Investigate(partner.Head.position,false);
        }

        internal sealed partial class Officer
        {
            internal CombatPressure pressure;
            internal bool partnerLost;
            internal bool Wounded => Health.Remaining<=ActorHealth.Maximum/3;
            internal void Pressure(float amount)
            {
                if (!pressure.Add(amount)) return;
                Gun.Interrupt();
                SeekCover=true;
            }
        }
    }
}
