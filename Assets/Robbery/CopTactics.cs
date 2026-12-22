using UnityEngine;

namespace RobAndRepeat
{
    // One decision for the whole pair, made from shared information before either moves.
    public sealed class CopTactics
    {
        public int Guard { get; private set; }=-1;
        const float CoverageSeconds=1.25f;
        float covering;
        public void Reset() { Guard=-1; covering=0; }

        // Give the lead cop room to cross the threshold, then send backup inside.
        public void Advance(float dt)
        {
            if (Guard<0) return;
            covering+=dt;
            if (covering>=CoverageSeconds) Guard=-1;
        }
        readonly PursuitLayout layout;
        public CopTactics(PursuitLayout layout) => this.layout=layout;
        Vector3 Post => layout.GuardPost;

        public void Assign(bool paired,bool pursuing,Vector3 known,Vector3 first,Vector3 second)
        {
            known.y=0;
            if (!paired || !pursuing || !layout.CoverExit(known,Guard>=0))
            {
                Reset();
                return;
            }
            if (Guard>=0 || covering>=CoverageSeconds) return;
            // Minimize combined travel to the two destinations.
            float firstGuards=Vector3.Distance(first,Post)+Vector3.Distance(second,known);
            float secondGuards=Vector3.Distance(second,Post)+Vector3.Distance(first,known);
            Guard=firstGuards<secondGuards?0:1;
        }

    }
}
