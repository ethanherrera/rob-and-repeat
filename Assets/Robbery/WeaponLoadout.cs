using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    public enum WeaponType { Fists, Knife, Pistol }

    public sealed class WeaponLoadout
    {
        [Serializable]
        sealed class Config
        {
            public string[] starter = null;
            public Entry[] weapons = Array.Empty<Entry>();
        }

        [Serializable]
        sealed class Entry
        {
            public int key = 0, width = 80;
            public string id = "", type = "", name = "", fullName = "", icon = "", model = "";
        }

        public sealed class Item
        {
            public readonly WeaponType Type;
            public int Key { get; private set; }
            public string Binding { get; private set; }
            public readonly string Name, Label, FullLabel, Model;
            internal void Bind(int key)
            {
                Key=key;
                Binding=key.ToString();
            }
            public readonly Texture2D Icon;
            public readonly int Width;

            internal Item(WeaponType type,int key,string name,string fullName,string model,Texture2D icon,int width)
            {
                Type=type;
                Bind(key);
                Name=name;
                Label=name.ToUpperInvariant();
                FullLabel=string.IsNullOrWhiteSpace(fullName) ? Label : fullName.ToUpperInvariant();
                Model=model;
                Icon=icon;
                Width=width;
            }
        }

        readonly List<Item> items = new();
        public IReadOnlyList<Item> Items => items;
        public string Bindings { get; }
        public string Names { get; private set; }

        // Swap bindings without rebuilding the hand rigs or changing the weapon in hand.
        internal bool Swap(GameSaveData career,int from,int to)
        {
            if (career==null || !SwapBindings(from,to)) return false;
            (career.slot1,career.slot2)=(career.slot2,career.slot1);
            return true;
        }

        internal bool SwapBindings(int from,int to)
        {
            if (from==to || from is <1 or >2 || to is <1 or >2 ||
                items.Count!=3 || items[0].Key!=1 || items[1].Key!=2) return false;
            (items[0],items[1])=(items[1],items[0]);
            items[0].Bind(1);
            items[1].Bind(2);
            Names=string.Join(" / ",items.ConvertAll(i=>i.Name));
            return true;
        }
        public Item Find(WeaponType type) => items.Find(item=>item.Type==type);
        static Config Catalog => JsonUtility.FromJson<Config>(Resources.Load<TextAsset>("WeaponLoadout").text);

        internal static void Seed(GameSaveData data)
        {
            var ids=Catalog.starter;
            data.slot1=ItemInstance.Create(ids[0]);
            data.slot2=ItemInstance.Create(ids[1]);
        }

        // Validate identities without loading models or icons during save inspection.
        internal static bool ValidPair(ItemInstance first,ItemInstance second,HashSet<Guid> seen)
        {
            if (first==null || second==null) return false;
            var definitions=Catalog.weapons;
            var a=Array.Find(definitions,e=>e.id==first.definitionId);
            var b=Array.Find(definitions,e=>e.id==second.definitionId);
            return a!=null && b!=null && a.type!=b.type && (a.key==0 || a.key!=b.key) &&
                first.Valid(seen,a.id) && second.Valid(seen,b.id);
        }

        // Standalone players require an Animator on the root sampled by non-legacy clips.
        internal static void PrepareAnimatedWeapon(GameObject model)
        {
            if (!model.TryGetComponent<Animator>(out var animator))
                animator=model.AddComponent<Animator>();
            animator.enabled=true;
        }

        internal static void PrepareProp(Transform model)
        {
            if (model.TryGetComponent<Animator>(out var animator)) animator.enabled=false;
            foreach (string path in new[]{"ProjectileFX","CasingFX","Grip/FreshMagazine","Grip/MuzzleFlash"})
                if (model.Find(path) is {} part) part.gameObject.SetActive(false);
        }
        static WeaponLoadout defaults;
        internal static Item Describe(string id) => (defaults??=Load()).Find(
            id==ItemDefinition.Pistol ? WeaponType.Pistol : WeaponType.Knife);

        internal static string PistolModel => Array.Find(Catalog.weapons,e=>e.id==ItemDefinition.Pistol).model;

        internal static WeaponLoadout Load(GameSaveData career=null) => new(Catalog,career);

        public WeaponLoadout(string json) : this(JsonUtility.FromJson<Config>(json),null) { }

        WeaponLoadout(Config catalog,GameSaveData career)
        {
            var ids=career==null ? catalog.starter : new[]{career.slot1.definitionId,career.slot2.definitionId};
            var entries=ids==null ? catalog.weapons ?? Array.Empty<Entry>() :
                Array.ConvertAll(ids,id=>Array.Find(catalog.weapons,e=>e.id==id));
            // One mount per supported rig. The third binding always puts both away.
            for (int i=0;i<entries.Length;i++)
            {
                var entry=entries[i];
                if (entry!=null && entry.key==0) continue;
                // Catalog keys seed the default UI. A career owns its numbered slots.
                int key=career==null ? entry?.key ?? 0 : i+1;
                if (entry==null || entry.key is <1 or >2 || items.Exists(item=>item.Key==key) ||
                    !Enum.TryParse<WeaponType>(entry.type,out var type) ||
                    type is not (WeaponType.Knife or WeaponType.Pistol) || Find(type)!=null ||
                    string.IsNullOrWhiteSpace(entry.name) || string.IsNullOrWhiteSpace(entry.model) ||
                    string.IsNullOrWhiteSpace(entry.icon))
                    throw new ArgumentException("Invalid or duplicate weapon or binding in WeaponLoadout.");
                var icon=Resources.Load<Texture2D>(entry.icon);
                var model=Resources.Load<GameObject>(entry.model);
                if (!icon || !model) throw new ArgumentException("Missing weapon art for "+entry.name);
                items.Add(new Item(type,key,entry.name,entry.fullName,entry.model,icon,
                    entry.width>0 ? Mathf.Min(97,entry.width) : 80));
            }
            items.Sort((a,b)=>a.Key.CompareTo(b.Key));
            items.Add(new Item(WeaponType.Fists,3,"Fists",null,null,Resources.Load<Texture2D>("JobUI/Fists"),53));
            Bindings=string.Join(" / ",items.ConvertAll(i=>i.Binding));
            Names=string.Join(" / ",items.ConvertAll(i=>i.Name));
        }
    }
}
