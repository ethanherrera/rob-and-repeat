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
            public readonly int Key;
            public readonly string Binding, Name, Label, FullLabel, Model;
            public readonly Texture2D Icon;
            public readonly int Width;

            internal Item(WeaponType type,int key,string name,string fullName,string model,Texture2D icon,int width)
            {
                Type=type;
                Key=key;
                Binding=key.ToString();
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
        public string Names { get; }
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

        internal static WeaponLoadout Load(GameSaveData career=null) => new(Catalog,career);

        public WeaponLoadout(string json) : this(JsonUtility.FromJson<Config>(json),null) { }

        WeaponLoadout(Config catalog,GameSaveData career)
        {
            var ids=career==null ? catalog.starter : new[]{career.slot1.definitionId,career.slot2.definitionId};
            var entries=ids==null ? catalog.weapons :
                Array.ConvertAll(ids,id=>Array.Find(catalog.weapons,e=>e.id==id));
            // One mount per supported rig. The third binding always puts both away.
            foreach (var entry in entries ?? Array.Empty<Entry>())
            {
                if (entry!=null && entry.key==0) continue;
                if (entry==null || entry.key is <1 or >2 || items.Exists(i=>i.Key==entry.key) ||
                    !Enum.TryParse<WeaponType>(entry.type,out var type) ||
                    type is not (WeaponType.Knife or WeaponType.Pistol) || Find(type)!=null ||
                    string.IsNullOrWhiteSpace(entry.name) || string.IsNullOrWhiteSpace(entry.model) ||
                    string.IsNullOrWhiteSpace(entry.icon))
                    throw new ArgumentException("Invalid or duplicate weapon or binding in WeaponLoadout.");
                var icon=Resources.Load<Texture2D>(entry.icon);
                var model=Resources.Load<GameObject>(entry.model);
                if (!icon || !model) throw new ArgumentException("Missing weapon art for "+entry.name);
                items.Add(new Item(type,entry.key,entry.name,entry.fullName,entry.model,icon,
                    entry.width>0 ? Mathf.Min(97,entry.width) : 80));
            }
            items.Sort((a,b)=>a.Key.CompareTo(b.Key));
            items.Add(new Item(WeaponType.Fists,3,"Fists",null,null,Resources.Load<Texture2D>("JobUI/Fists"),53));
            Bindings=string.Join(" / ",items.ConvertAll(i=>i.Binding));
            Names=string.Join(" / ",items.ConvertAll(i=>i.Name));
        }
    }
}
