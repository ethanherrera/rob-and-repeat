using UnityEngine;

namespace RobAndRepeat
{
    public sealed class ArrestMeter
    {
        public const float Range=1.5f, Seconds=2;
        public float Progress { get; private set; }
        public bool Busted => Progress>=1;

        public void Advance(int inRange,float dt)
        {
            if (Busted || dt<=0) return;
            if (inRange<=0) Progress=0;
            else Progress=Mathf.Min(1,Progress+dt*(inRange==1?1:1.5f)/Seconds);
        }
    }
}
