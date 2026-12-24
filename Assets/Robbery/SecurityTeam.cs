using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    internal interface ISecurityMember
    {
        bool Available { get; }
    }

    // One per premises. A report is a snapshot, never a live feed to dispatch.
    internal sealed class SecurityTeam
    {
        internal enum Post { Patrol, Respond, Exit, Protect }
        readonly List<ISecurityMember> members=new();
        internal void Register(ISecurityMember member) => members.Add(member);
        internal ISecurityMember Caller { get; private set; }
        internal WitnessCall Call { get; private set; }
        internal Crime Pending => Call?.Known ?? Crime.None;
        internal Vector3 Incident { get; private set; }
        internal Evidence Source { get; private set; }
        internal Vector3 LastSeen { get; private set; }
        internal bool Searching => memory>0;
        float memory;

        internal void Sight(Vector3 position)
        {
            LastSeen=position;
            memory=6;
        }

        internal void Age(float dt) => memory=Mathf.Max(0,memory-dt);

        internal Post Assignment(ISecurityMember member)
        {
            if (!Searching || !member.Available) return Post.Patrol;
            int rank=0;
            foreach (var peer in members)
            {
                if (peer==member) return rank switch
                {
                    0 or 2 => Post.Respond,
                    1 or 3 => Post.Exit,
                    _ => Post.Protect
                };
                if (peer.Available) rank++;
            }
            return Post.Patrol;
        }

        internal void Cancel()
        {
            Call=null;
            Caller=null;
            Source=null;
        }

        internal void Request(ISecurityMember sender,Crime crime,Vector3 point,Evidence evidence=null)
        {
            if (!sender.Available || crime<=Pending) return;
            Caller??=sender;
            Call??=WitnessCall.SecurityRadio();
            Call.Alarm(crime);
            Incident=point;
            Source=evidence;
        }

        internal bool Advance(float dt,Crime reported)
        {
            if (Call==null) return false;
            if (Pending<=reported || Source!=null && !Source.Reportable) { Cancel(); return false; }
            if (!Caller.Available)
            {
                Caller=null;
                foreach (var peer in members)
                    if (peer.Available) { Caller=peer; break; }
                if (Caller==null) { Cancel(); return false; }
                Call.Interrupt();
            }
            return Call.Tick(dt,false);
        }
    }
}
