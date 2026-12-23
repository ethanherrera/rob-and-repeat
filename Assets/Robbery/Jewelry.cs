using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class Jewelry
    {
        internal enum Tier { Common, Uncommon, Rare, Epic, Legendary }

        [Serializable]
        internal sealed class Definition
        {
            public string id,title,rarity;
            public int price,legacy;
            [NonSerialized] internal Tier tier;
            [NonSerialized] Texture2D icon;
            [NonSerialized] GameObject model;
            internal Texture2D Icon => icon ? icon : icon=Resources.Load<Texture2D>("JobUI/"+id);
            internal GameObject Model => model ? model : model=Resources.Load<GameObject>("Jewel"+id);
            internal Color Color => tier switch
            {
                Tier.Uncommon=>new Color32(148,237,188,255),
                Tier.Rare=>new Color32(124,197,255,255),
                Tier.Epic=>new Color32(208,161,255,255),
                Tier.Legendary=>new Color32(255,172,91,255),
                _=>new Color32(242,233,219,255)
            };
        }

        [Serializable] internal sealed class Entry
        {
            public string item;
            public int weight;
            [NonSerialized] internal Definition definition;
        }
        [Serializable] internal sealed class Table
        {
            public string id;
            public Entry[] entries;
            [NonSerialized] internal int total;

            internal Definition Roll(System.Random rng)
            {
                int roll=rng.Next(total);
                foreach (var entry in entries)
                    if ((roll-=entry.weight)<0) return entry.definition;
                throw new InvalidOperationException(id);
            }
        }
        [Serializable] sealed class Catalog
        {
            public Definition[] items;
            public Table[] tables;
            [NonSerialized] internal Dictionary<string,Definition> lookup;
            [NonSerialized] internal Dictionary<string,Table> pools;

            internal static Catalog Load()
            {
                var c=JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>("Loot/Jewelry").text);
                c.lookup=new(); c.pools=new();
                foreach (var d in c.items)
                {
                    if (string.IsNullOrEmpty(d.id) || string.IsNullOrEmpty(d.title) ||
                        d.price is <1 or >1000000 || d.legacy<0 || !Enum.TryParse(d.rarity,out d.tier) ||
                        !Enum.IsDefined(typeof(Tier),d.tier))
                        throw new InvalidOperationException("Invalid jewelry "+d.id);
                    c.lookup.Add(d.id,d);
                }
                foreach (var t in c.tables)
                {
                    c.pools.Add(t.id,t);
                    var seen=new HashSet<string>();
                    foreach (var e in t.entries)
                    {
                        if (e.weight<=0 || !seen.Add(e.item)) throw new InvalidOperationException(t.id);
                        e.definition=c.lookup[e.item];
                        t.total=checked(t.total+e.weight);
                    }
                    if (t.total==0) throw new InvalidOperationException(t.id);
                }
                return c;
            }
        }

        static Catalog catalog;
        static Catalog Data => catalog??=Catalog.Load();
        internal static IReadOnlyList<Definition> All => Data.items;
        internal static Definition Get(string id) =>
            id!=null && Data.lookup.TryGetValue(id,out var d) ? d : null;
        internal static Table Pool(string id) => Data.pools[id];
        internal static int Price(string id) => Get(id)?.price??0;
        internal static int Historical(string id) => Get(id) is { legacy:>0 } d ? d.legacy : Price(id);
        internal static string Name(string id) => Get(id)?.title;
        internal static Texture2D Icon(string id) => Get(id)?.Icon;
    }
}
