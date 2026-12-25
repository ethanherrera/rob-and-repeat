using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    [Serializable]
    public sealed class FloorItem
    {
        public ItemInstance item;
        public Vector3 position;
        public Quaternion rotation;
    }

    [Serializable]
    public sealed class GameSaveData
    {
#if UNITY_EDITOR || DEBUG
        [System.NonSerialized] internal bool DebugTainted;
#endif
        public const int CurrentVersion = 4;
        [SerializeField] internal MissionCareer progress=new();
        public int formatVersion;
        // Older saves omit this field and therefore load at full health.
        [SerializeField] internal int missingHealth;
        internal int Health
        {
            get => Robbery.MaxHealth-missingHealth;
            set => missingHealth=Robbery.MaxHealth-Mathf.Clamp(value,1,Robbery.MaxHealth);
        }
        public string careerId, gameVersion, savedUtc;
        public GarageInventory inventory;
        public List<FloorItem> garageDrops;
        [SerializeField] internal List<ItemInstance> recoveredGear=new();
        internal bool RecoverGear()
        {
            bool moved=false;
            for(int i=recoveredGear.Count-1;i>=0;i--)
                if(inventory.stash.PlaceIntact(recoveredGear[i]))
                {
                    recoveredGear.RemoveAt(i);
                    moved=true;
                }
            return moved;
        }
        public ItemInstance slot1, slot2;
        // Unity inline serialization turns null objects into default instances.
        // An array with zero or one entry distinguishes a missing mag from an empty one.
        [SerializeField] ItemInstance[] inserted;
        public ItemInstance equippedMagazine
        {
            get => inserted?.Length==1 ? inserted[0] : null;
            set => inserted=value==null ? Array.Empty<ItemInstance>() : new[]{value};
        }

        internal bool ValidMagazine(HashSet<Guid> seen) => inserted!=null &&
            (inserted.Length==0 || (inserted.Length==1 && inserted[0]?.Valid(seen,ItemDefinition.Magazine)==true));

        [NonSerialized] internal MinimumLoadout refill;
        // Up to 36 migrated items plus a duffle, magazine, two ammo stacks and two medicine stacks.
        internal const int RecoveryLimit=36+6;

        internal void CompleteJob(JobOutcome outcome,Backpack carried,ItemInstance magazine,Backpack pockets=null)
        {
            if (tutorialEnabled) lessons|=Lesson.Home;
            fenceRate=FenceMarket.Roll(new System.Random());
            bool escaped=outcome==JobOutcome.Escaped;
            if (escaped)
                for (int i=carried.Count-1;i>=0;i--)
                    if (carried.ItemAt(i).IsAccess || carried.ItemAt(i).definitionId is "records" or "parcel") carried.Discard(i);
            if (pockets!=null) inventory.Pockets=pockets;
            inventory.pack=escaped ? carried : new Backpack();
            equippedMagazine=escaped ? magazine : null;
            refill=outcome==JobOutcome.Abandoned ? null : MinimumLoadout.Refill(this);
        }
        public int fenceRate; // Zero is par for new and pre-market saves.
        public bool spareIssued;
        public bool tutorialEnabled;
        [SerializeField] internal Lesson lessons;
        public static GameSaveData NewCareer()
        {
            var data = new GameSaveData {
                formatVersion = CurrentVersion, careerId = Guid.NewGuid().ToString("D"),
                inventory = new GarageInventory(), garageDrops = new List<FloorItem>(),
                spareIssued = true
            };
            WeaponLoadout.Seed(data);
            data.inventory.pack.AddDuffle(0);
            for (int i=0;i<3;i++)
                data.inventory.pack.Receive(ItemInstance.Create(ItemDefinition.Ibuprofen));
            data.inventory.pack.Receive(ItemInstance.Create(ItemDefinition.Adrenaline));
            data.inventory.stash.AddDuffle(0);
            data.equippedMagazine=ItemInstance.LoadedMagazine();
            data.inventory.pack.Receive(ItemInstance.LoadedMagazine());
            data.inventory.pack.ReceiveStack(ItemInstance.BulletStack());
            data.progress.statistics.Sync(data.progress);
            data.progress.AppraiseCareer(data);
            return data;
        }

        internal void IssueSpare()
        {
            if (!spareIssued) spareIssued = inventory.stash.AddDuffle(0);
        }
    }

    public static class SaveValidator
    {
        public static bool Valid(GameSaveData data,bool legacyPack=false)
        {
            var seen = new HashSet<Guid>();
            if (data == null || data.missingHealth is <0 or >=Robbery.MaxHealth || data.progress?.Valid()!=true || (data.lessons & ~Lesson.All)!=0 || data.fenceRate!=0 && (data.fenceRate<70 || data.fenceRate>130) || data.formatVersion != GameSaveData.CurrentVersion ||
                !ItemInstance.Unique(data.careerId,seen) ||
                !data.ValidMagazine(seen) ||
                !WeaponLoadout.ValidPair(data.slot1,data.slot2,seen) ||
                data.inventory?.pack?.Valid(false,seen,legacyPack) != true ||
                data.inventory.stash?.Valid(true,seen) != true || !data.inventory.Pockets.Valid(false,seen) || data.garageDrops == null) return false;
            if(data.recoveredGear==null || data.recoveredGear.Count>GameSaveData.RecoveryLimit)return false;
            foreach(var item in data.recoveredGear)if(item?.Valid(seen)!=true)return false;
            foreach (var drop in data.garageDrops)
            {
                if (drop?.item?.Valid(seen) != true) return false;
                var p = drop.position;
                if (!(Mathf.Abs(p.x) <= 3.2f && Mathf.Abs(p.z) <= 3.8f && p.y >= 0 && p.y <= 3.6f &&
                    Mathf.Abs(Quaternion.Dot(drop.rotation,drop.rotation)-1) < .001f)) return false;
            }
            return true;
        }
    }
}
