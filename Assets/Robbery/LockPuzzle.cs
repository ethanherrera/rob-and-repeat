using UnityEngine;

namespace RobAndRepeat
{
    // Each lock owns its layout for the lifetime of the loaded shop.
    public sealed class LockPuzzle
    {
        public enum Game { Timing, SweetSpot, Memory }
        public enum Result { None, Set, Miss, Empty, Unlocked }
        public Game Kind { get; }
        public int Step { get; private set; }
        public int Length => layout.Length;
        public bool Solved =>
#if UNITY_EDITOR || DEBUG
            DebugSettings.Current?.Bypass==true ||
#endif
            Step==Length;
        public bool Watching { get; private set; }
        public float Angle { get; private set; }
        public int Target => Solved ? -1 : layout[Step];
        public float Heat => Mathf.Clamp01(1-Mathf.Abs(Angle-Target)/100);
        public bool Close => Mathf.Abs(Angle-Target)<=(Kind==Game.Timing?22:16);
        public int Light { get; private set; }=-1;
        public bool Ready => !Watching && !Solved && delay<=0;
        readonly int[] layout;
        float clock,delay;

        public static LockPuzzle Roll() => new((Game)Random.Range(0,3));

        public LockPuzzle(Game kind)
        {
            Kind=kind;
            layout=new int[kind==Game.Memory?4:3];
            for (int i=0;i<Length;i++)
            {
                int v;
                do v=kind==Game.Memory ? Random.Range(0,4) : Random.Range(-108,109);
                while (i>0 && Mathf.Abs(v-layout[i-1])<(kind==Game.Memory?1:54));
                layout[i]=v;
            }
            Begin();
        }

        internal void UnlockWithCredential()
        {
            Step=Length;
            Watching=false;
        }

        public void Begin()
        {
            if (Solved) return;
            clock=0;
            delay=0;
            Watching=Kind==Game.Memory;
            Light=-1;
            Angle=Kind==Game.SweetSpot?0:-117;
        }

        // Sweet Spot uses held input. Memory moves once per key press, including during pin feedback.
        public void Move(int direction,float dt)
        {
            if (Watching || Solved || direction==0) return;
            int step=direction>0?1:-1;
            if (Kind==Game.SweetSpot)
                Angle=Mathf.Clamp(Angle+step*110f*dt,-125f,125f);
            else if (Kind==Game.Memory)
                Light=(Light+step+4)%4;
        }

        public void Advance(float dt)
        {
            if (Solved) return;
            delay=Mathf.Max(0,delay-dt);
            if (Kind==Game.Memory && delay>0) return;
            clock+=dt;
            if (Kind==Game.Timing) Angle=-117*Mathf.Cos(clock*1.55f);
            else if (Watching)
            {
                float beat=(clock-.5f)/.75f;
                if (beat>=Length)
                {
                    Watching=false;
                    clock=0;
                    Light=0;
                }
                else Light=beat<0 || beat%1>.72f ? -1 : layout[(int)beat];
            }
        }

        // A correct intermediate pin is free. The final press spends exactly one.
        public Result Press(Backpack bag)
        {
            if (!Ready) return Result.None;
            if (bag.PickCount==0) return Result.Empty;
            bool correct=Kind==Game.Memory ? Light==Target : Close;
            if (!correct || Step+1==Length) bag.UsePick();
            if (!correct)
            {
                delay=.36f;
                if (Kind==Game.Memory)
                {
                    Step=0;
                    Watching=true;
                    Light=-1;
                    clock=0;
                    delay=.65f;
                }
                return bag.PickCount==0 ? Result.Empty : Result.Miss;
            }
            Step++;
            delay=Kind==Game.Memory?0f:.25f;
            return Solved ? Result.Unlocked : Result.Set;
        }
    }
}
