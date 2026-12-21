using UnityEngine;

namespace RobAndRepeat
{
    // One decision for the whole pair, made from shared information before either moves.
    public sealed class CopTactics
    {
        public int Guard { get; private set; }=-1;
        public void Reset() => Guard=-1;
        readonly PursuitLayout layout;
        public CopTactics(PursuitLayout layout) => this.layout=layout;
        Vector3 Post => layout.GuardPost;

        public void Assign(bool paired,bool pursuing,Vector3 known,Vector3 first,Vector3 second)
        {
            known.y=0;
            if (!paired || !pursuing || !layout.CoverExit(known,Guard>=0))
            {
                Guard=-1;
                return;
            }
            if (Guard>=0) return;
            // Minimize combined travel to the two destinations.
            float firstGuards=Vector3.Distance(first,Post)+Vector3.Distance(second,known);
            float secondGuards=Vector3.Distance(second,Post)+Vector3.Distance(first,known);
            Guard=firstGuards<secondGuards?0:1;
        }

    }
}
