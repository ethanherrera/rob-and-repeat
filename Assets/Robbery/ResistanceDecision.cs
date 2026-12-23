using UnityEngine;

namespace RobAndRepeat
{
    internal enum ResistancePhase { Hidden, Hesitate, Draw, Approach, Strike, Aim, Recoil, Recover, Reload, Yield, Finished }
    internal enum ResistanceAction { None, Reveal, Contact, Fire, Reload, Surrender, Flee }
    internal enum AttackMove { Jab, Cross, Heavy, Slash, Thrust }

    // A decision has no access to a target transform. Only the witness can supply a sighting.
    internal sealed partial class CivilianResistance
    {
        internal ResistancePhase Phase {get;private set;}
        internal AttackMove Move {get;private set;}
        internal bool Active => Phase is not (ResistancePhase.Hidden or ResistancePhase.Finished);
        internal bool Revealed {get;private set;}
        internal float Progress => duration<=0 ? 0 : Mathf.Clamp01(age/duration);
        internal float Reach => Weapon==WeaponType.Knife ? 1.36f : 1.12f;
        internal int Damage => Move switch { AttackMove.Heavy=>16, AttackMove.Slash=>22, AttackMove.Thrust=>25, _=>10 };
        float duration,age,lost,exposure,elapsed;
        int sequence;
        bool committed,injured;

        void Enter(ResistancePhase phase,float seconds=0)
        {
            Phase=phase;
            duration=seconds;
            age=0;
        }

        internal void Stop()
        {
            Revealed=false;
            Enter(ResistancePhase.Finished);
        }

        internal void Hit()
        {
            injured=true;
            if (!Active || Phase==ResistancePhase.Yield) return;
            if (Revealed) Enter(ResistancePhase.Recover,.68f);
            else Enter(ResistancePhase.Hesitate,.55f);
        }

        internal bool Challenge(bool aimed,float nerve)
        {
            if (Phase==ResistancePhase.Finished || Phase==ResistancePhase.Yield || !Armed) return false;
            if (aimed && (injured || nerve<.62f)) { Stop(); return false; }
            return true;
        }

        internal ResistanceAction Tick(float dt,bool alert,bool identified,bool visible,bool aimed,
            float distance,float nerve,bool linedUp)
        {
            if (dt<=0 || Phase==ResistancePhase.Finished) return ResistanceAction.None;
            if (Phase==ResistancePhase.Hidden)
            {
                if (!alert || !identified || !visible) return ResistanceAction.None;
                if (!Armed) { Stop(); return ResistanceAction.None; }
                Enter(ResistancePhase.Hesitate,.84f-.28f*nerve);
                return ResistanceAction.None;
            }
            age+=dt;
            elapsed+=dt;
            lost=visible ? 0 : lost+dt;
            exposure=aimed && visible ? exposure+dt : Mathf.Max(0,exposure-dt*2);
            if (Phase==ResistancePhase.Yield)
            {
                if (age<duration) return ResistanceAction.None;
                Stop();
                return ResistanceAction.Surrender;
            }
            if (!Armed || (injured && nerve<.68f) || (nerve<.55f && exposure>.52f) ||
                (injured && exposure>.34f))
            {
                Enter(ResistancePhase.Yield,.48f);
                return ResistanceAction.None;
            }
            if (lost>1.65f || elapsed>17 || visible && distance>13)
            {
                Stop();
                return ResistanceAction.Flee;
            }
            switch (Phase)
            {
                case ResistancePhase.Hesitate:
                    if (visible && age>=duration) Enter(ResistancePhase.Draw,Weapon==WeaponType.Fists?.46f:.74f);
                    break;
                case ResistancePhase.Draw:
                    if (!Revealed && Progress>=.42f)
                    {
                        Revealed=true;
                        return ResistanceAction.Reveal;
                    }
                    if (age>=duration) Enter(ResistancePhase.Approach);
                    break;
                case ResistancePhase.Approach:
                    if (!visible || !linedUp) break;
                    if (Weapon==WeaponType.Pistol)
                    {
                        if (Rounds>0) Enter(ResistancePhase.Aim,1.8f-.6f*nerve);
                        else if (Spare()!=null)
                        {
                            Enter(ResistancePhase.Reload,2.9f);
                            return ResistanceAction.Reload;
                        }
                        else Enter(ResistancePhase.Yield,.48f);
                    }
                    else if (distance<=Reach-.05f)
                    {
                        Move=Weapon==WeaponType.Knife ? (sequence%2==0?AttackMove.Slash:AttackMove.Thrust) :
                            sequence%4==3 ? AttackMove.Heavy : sequence%2==0 ? AttackMove.Jab : AttackMove.Cross;
                        sequence++;
                        committed=false;
                        Enter(ResistancePhase.Strike,Move==AttackMove.Heavy?1.04f:.74f);
                    }
                    break;
                case ResistancePhase.Strike:
                    if (!committed && Progress>=.54f)
                    {
                        committed=true;
                        return ResistanceAction.Contact;
                    }
                    if (age>=duration) Enter(ResistancePhase.Recover,.51f);
                    break;
                case ResistancePhase.Aim:
                    if (!visible || !linedUp) Enter(ResistancePhase.Approach);
                    else if (age>=duration)
                    {
                        if (!Fire()) { Enter(ResistancePhase.Approach); break; }
                        Enter(ResistancePhase.Recoil,.26f);
                        return ResistanceAction.Fire;
                    }
                    break;
                case ResistancePhase.Recoil:
                    if (age>=duration) Enter(ResistancePhase.Recover,.48f);
                    break;
                case ResistancePhase.Recover:
                    if (age>=duration) Enter(ResistancePhase.Approach);
                    break;
                case ResistancePhase.Reload:
                    if (age>=duration)
                    {
                        if (Reload()) Enter(ResistancePhase.Approach);
                        else Enter(ResistancePhase.Yield,.48f);
                    }
                    break;
            }
            return ResistanceAction.None;
        }
    }
}
