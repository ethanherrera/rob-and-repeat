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
        // A patrol assignment can send a guard to investigate. It does not give
        // them a radio report. Keep one first-hand account per actual sender.
        readonly List<(ISecurityMember sender,Crime crime,Vector3 point,Evidence source)> reports=new();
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
            reports.Clear();
            Call?.Interrupt();
            Call=null;
            Caller=null;
            Source=null;
        }

        void StartReport(int index)
        {
            var report=reports[index];
            Caller=report.sender;
            Incident=report.point;
            Source=report.source;
            Call?.Interrupt();
            Call=WitnessCall.SecurityRadio();
            Call.Alarm(report.crime);
        }

        internal void Request(ISecurityMember sender,Crime crime,Vector3 point,Evidence evidence=null)
        {
            if (!sender.Available || crime==Crime.None) return;
            int index=0;
            while (index<reports.Count && reports[index].sender!=sender) index++;
            var report=(sender,crime,point,evidence);
            if (index==reports.Count) reports.Add(report);
            else if (crime>reports[index].crime) reports[index]=report;
            else return;
            if (crime>Pending) StartReport(index);
        }

        internal bool Advance(float dt,Crime reported)
        {
            if (Call==null) return false;
            for (int i=reports.Count-1;i>=0;i--)
            {
                var r=reports[i];
                if (!r.sender.Available || r.crime<=reported || r.source!=null && !r.source.Reportable)
                    reports.RemoveAt(i);
            }
            if (reports.Count==0) { Cancel(); return false; }
            if (!Caller.Available || Pending<=reported || Source!=null && !Source.Reportable)
            {
                int next=0;
                for (int i=1;i<reports.Count;i++)
                    if (reports[i].crime>reports[next].crime) next=i;
                StartReport(next);
            }
            return Call.Tick(dt,false);
        }
    }
}
