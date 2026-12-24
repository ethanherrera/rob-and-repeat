using System;
using UnityEngine;

namespace RobAndRepeat
{
    // Each roster slot owns its progress. The HUD displays their sum.
    public sealed class ArrestMeter
    {
        public const float Range=1.5f, Seconds=2;
        readonly float[] progress;
        public ArrestMeter(int slots=2) => progress=new float[slots];
        public float Progress { get; private set; }
        public bool Busted => Progress>=1;
        internal bool PoliceContact
        {
            get
            {
                for(int i=0;i<progress.Length && i<Store.SecuritySlot;i++)
                    if(progress[i]>0) return true;
                return false;
            }
        }

        public void Interrupt(int slot)
        {
            if (Busted) return;
            progress[slot]=0;
            Sum();
        }

        public void Advance(ReadOnlySpan<bool> contact,float dt)
        {
            if (Busted || dt<=0) return;
            if (contact.Length!=progress.Length) throw new ArgumentException(nameof(contact));
            int count=0;
            foreach (bool close in contact) if (close) count++;
            float share=count==0 ? 0 : dt*(1+.5f*(count-1))/(Seconds*count);
            for (int i=0;i<progress.Length;i++)
                progress[i]=contact[i] ? progress[i]+share : 0;
            Sum();
        }

        void Sum()
        {
            float total=0;
            foreach (float amount in progress) total+=amount;
            Progress=Mathf.Clamp01(total);
        }
    }
}
