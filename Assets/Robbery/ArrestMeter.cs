using System;

namespace RobAndRepeat
{
    // One clock for the union of all eligible arrest radii. Slots track contact only.
    public sealed class ArrestMeter
    {
        public const float Range=1.5f, Seconds=2;
        readonly bool[] touching;
        double elapsed;
        public ArrestMeter(int slots=2) => touching=new bool[slots];
        public float Progress => (float)Math.Min(1,elapsed/Seconds);
        public bool Busted => elapsed>=Seconds;
        internal bool PoliceContact => Array.IndexOf(touching,true,0,Math.Min(touching.Length,Store.SecuritySlot))>=0;

        public void Interrupt(int slot)
        {
            if (Busted) return;
            touching[slot]=false;
            if (Array.IndexOf(touching,true)<0) elapsed=0;
        }

        public void Advance(ReadOnlySpan<bool> contact,float dt)
        {
            if (Busted || dt<=0) return;
            if (contact.Length!=touching.Length) throw new ArgumentException(nameof(contact));
            contact.CopyTo(touching);
            elapsed=Array.IndexOf(touching,true)<0 ? 0 : elapsed+dt;
            if (elapsed>=Seconds-1e-6) elapsed=Seconds;
        }
    }
}
