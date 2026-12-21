using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal sealed partial class Witness
        {
            internal bool Located;
            internal bool Fleeing => Activity==WitnessActivity.Fleeing;
            internal bool Gone => Activity==WitnessActivity.Gone;
            bool running,outside;
            float refresh;
            Vector3 next;

            internal void Release()
            {
                if (!Restrained || Health.Dead) return;
                Activity=WitnessActivity.Fleeing;
                Located=running=false;
                outside=Pivot.position.z<-5;
                refresh=0;
                Actor.Recover();
            }

            internal void Flee(Store shop,float dt)
            {
                if (Actor.Recovering) return;
                if (!running)
                {
                    Body.size=standingSize;
                    Body.center=Vector3.zero;
                    Actor.Walk();
                    Actor.SetFleeing(true);
                    running=true;
                }
                var pos=Pivot.position;
                if (pos.z<-5.2f) outside=true;
                var goal=outside ? new Vector3(8.35f,0,-7.1f) : new Vector3(0,0,-5.8f);
                if (outside && (pos-goal).sqrMagnitude<.36f)
                {
                    Activity=WitnessActivity.Gone;
                    Pivot.gameObject.SetActive(false);
                    return;
                }
                refresh-=dt;
                if (refresh<=0 || (next-pos).sqrMagnitude<.001f)
                {
                    next=shop.map.Next(pos,shop.DoorRoute(pos,goal));
                    refresh=.15f;
                }
                var delta=next-pos;
                if (delta.sqrMagnitude<.00001f) return;
                Pivot.rotation=Quaternion.RotateTowards(Pivot.rotation,Quaternion.LookRotation(-delta),620*dt);
                var move=Vector3.ClampMagnitude(delta,2.7f*dt);
                Pivot.position+=move;
                steps.Advance(Pivot,move,.66f,true);
            }
        }
    }
}
