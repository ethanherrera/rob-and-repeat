using UnityEngine;

namespace RobAndRepeat
{
    internal enum Persona { Coward, Runner, Snitch, Freezer, Composed }
    internal enum CivilianRole { Shopper, Cashier, Associate }
    internal enum Disposition { Ordinary, Defiant, Deceptive, Protector, Opportunist }
    internal enum Intent { Watch, Freeze, Hide, Escape, Report }

    // Per-visit preferences. Scripted orders, surrender, restraint and death always own the actor first.
    internal sealed class CivilianMind
    {
        internal readonly Persona Type;
        internal readonly CivilianRole Role;
        internal readonly float Nerve;
        internal Disposition Disposition { get; private set; }
        internal float Flight { get; private set; }
        internal float Reporting { get; private set; }
        internal float Resistance { get; private set; }
        internal bool Difficult => Disposition is Disposition.Defiant or Disposition.Deceptive or Disposition.Opportunist;
        internal float Unwatched { get; private set; }
        internal float Encouraged { get; private set; }
        internal bool ThreatVisible { get; private set; }
        internal void Encourage() => Encouraged=3.5f;
        internal void Blend(Disposition disposition,float flight,float reporting,float resolve)
        {
            Disposition=disposition;
            Flight=Mathf.Clamp01((Type==Persona.Runner ? .79f : Type==Persona.Coward ? .04f : .14f)+flight*.35f);
            Reporting=Mathf.Clamp01((Type==Persona.Snitch ? .86f : Type==Persona.Composed ? .62f :
                Type==Persona.Coward ? .05f : .22f)+reporting*.32f);
            Resistance=Mathf.Clamp01((.12f+.25f*Nerve+(disposition==Disposition.Defiant ? .59f :
                disposition==Disposition.Deceptive ? .36f : 0))*resolve);
        }
        internal bool Staff => Role!=CivilianRole.Shopper;
        internal bool CanServe => Role==CivilianRole.Cashier;
        internal Intent Choice { get; private set; }
        float commitment, memory, gaze;
        internal float Fear { get; private set; }
        internal Vector3 LastDanger { get; private set; }
        internal bool Remembers => memory>0;
        internal bool Watched => gaze>0;
        internal float Flinch { get; private set; }

        internal void Recoil() => Flinch=.34f;

        internal void Startle()
        {
            Fear=1;
            Unwatched=0;
            Flinch=.34f;
            Reset();
        }

        internal void Hear(Vector3 source)
        {
            LastDanger=source;
            memory=5;
            Fear=1;
            Flinch=.34f;
        }

        internal void Sense(float dt,bool visible,Vector3 player,bool facing,bool danger)
        {
            ThreatVisible=visible;
            Encouraged=Mathf.Max(0,Encouraged-dt);
            Flinch=Mathf.Max(0,Flinch-dt);
            memory=Mathf.Max(0,memory-dt);
            gaze=Mathf.Max(0,gaze-dt);
            if (visible)
            {
                LastDanger=player;
                memory=4+Nerve*2;
                gaze=facing ? .35f : 0;
            }
            Unwatched=Watched ? 0 : Unwatched+dt;
            float floor=danger && visible ? .85f : danger ? .32f : 0;
            Fear=Mathf.MoveTowards(Fear,floor,dt*(Fear<floor ? 2 : .12f+Nerve*.05f));
        }

        internal CivilianMind(CivilianRole role,float roll,float variation)
        {
            Role=role;
            Type=roll<.30f ? Persona.Coward : roll<.55f ? Persona.Runner :
                roll<.75f ? Persona.Snitch : roll<.90f ? Persona.Freezer : Persona.Composed;
            Nerve=variation;
            Blend(Disposition.Ordinary,variation,1-variation,1);
        }

        internal void Reset()
        {
            Choice=Intent.Watch;
            commitment=0;
        }

        internal Intent Decide(float age,bool pending,bool exitSafe,bool watched,float fear)
        {
            if (age<.45f+Nerve*.35f) return Intent.Watch;
            if (Type==Persona.Freezer && age<2.2f+Nerve) return Choice=Intent.Freeze;
            if (age<commitment && (Choice!=Intent.Escape || exitSafe) &&
                (Choice!=Intent.Report || pending)) return Choice;

            float hide=(Type==Persona.Coward ? 85 : 48)+fear*15+(watched?12:0);
            float opportunity=Mathf.Min(24,Unwatched*3)+(Encouraged>0 ? 24 : 0);
            float escape=exitSafe && !Staff ? 17+82*Flight+opportunity : -1;
            float report=pending ? 20+76*Reporting-(watched?24:0) : -1;
            Choice=escape>Mathf.Max(report,hide) ? Intent.Escape : report>hide ? Intent.Report : Intent.Hide;
            commitment=age+.65f+.45f*Nerve;
            return Choice;
        }
    }
}
