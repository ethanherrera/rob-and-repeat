using System;

namespace RobAndRepeat
{
    // One branch per district instance. Leaving a close-up never rerolls the job.
    internal sealed class BankVault
    {
        static readonly int[] Leads={3,1,4,2};
        readonly int[] order={1,2,3,4};
        internal readonly int[] Digits=new int[3];
        internal readonly string Seal;
        internal bool Tools,Open;
        internal bool KitSpent { get; private set; }
        internal bool CanTrace(Backpack pack)=>Tools && !Isolated &&
            (KitSpent || pack.SmallestStack(ItemDefinition.Cutters)>=0);
        internal bool CommitKit(Backpack pack)
        {
            if(!CanTrace(pack)) return false;
            if(!KitSpent) KitSpent=pack.UseTool(pack.SmallestStack(ItemDefinition.Cutters));
            return KitSpent;
        }
        internal int Cuts,Wire,Ring;
        internal bool Isolated=>Cuts==3;
        internal int Terminal(int step)=>order[step];
        internal bool Used(int wire)=>Array.IndexOf(order,Leads[wire],0,Cuts)>=0;
        internal BankVault(Random random)
        {
            Seal=random.Next(1000).ToString("D3");
            for(int i=0;i<3;i++)
            {
                int j=random.Next(i,4);
                (order[i],order[j])=(order[j],order[i]);
            }
        }
        internal void Move(int direction)
        {
            if(!Isolated)
            {
                do Wire=(Wire+direction+4)%4; while(Used(Wire));
            }
            else if(Ring<3) Digits[Ring]=(Digits[Ring]+10+direction)%10;
        }
        internal bool Cut()
        {
            if(!Tools || Isolated || Used(Wire) || Leads[Wire]!=order[Cuts]) return false;
            Cuts++;
            if(!Isolated) Move(1);
            return true;
        }
        internal bool SetRing()
        {
            if(!Isolated || Ring==3) return false;
            if(++Ring<3 || string.Concat(Digits)==Seal) return true;
            Ring=0;
            Array.Clear(Digits,0,3);
            return false;
        }
    }
}
