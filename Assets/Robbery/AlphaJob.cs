using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    // These records refer to the action order in the frozen, sibling Layout.json.
    // The mutable world, population and loot belong to a single visit.
    [Serializable]
    internal sealed class AlphaJob
    {
#pragma warning disable CS0649
        [Serializable] internal sealed class Person
        {
            public string name,credential;
            public bool guard,staff;
            public float yaw;
            public Vector3[] route;
        }
        [Serializable] internal class Gate
        {
            public int action;
            public string requires;
            public bool alarm;
        }
        [Serializable] internal sealed class Cache : Gate { public string[] pool; public bool glass; public Vector3 rest; public float packingHeight; }
        [Serializable] internal sealed class Camera
        {
            public string name;
            public Vector3 at,aim;
        }
        [Serializable] internal sealed class Point
        {
            public string name;
            public Vector3 at;
            // Street-facing exits share an approach with an entrance. Zero allows any heading.
            public Vector3 outward;
            public float arrivalYaw;
        }
        public string id;
        public Person[] people;
        public Cache[] caches;
        public Gate[] gates;
        public Camera[] cameras;
        public Point[] panels,exits,landmarks;
#pragma warning restore CS0649

        internal Point Arrival { get; private set; }
        internal Point Extraction { get; private set; }

        internal static AlphaJob Read(AlphaLevel.Map map,AlphaLevel layout,int seed)
        {
            var asset=map.Asset<TextAsset>("Job.json");
            if (!asset) throw new InvalidOperationException("Missing alpha job "+map.id);
            var job=JsonUtility.FromJson<AlphaJob>(asset.text);
            if (job?.id!=map.id) throw new InvalidOperationException("Wrong alpha job "+map.id);
            job.Validate(layout);
            (job.Arrival,job.Extraction)=JobTravel.AssignEnds(job.exits[0],job.exits[1],seed);
            return job;
        }

        internal void Validate(AlphaLevel layout)
        {
            void Require(bool ok,string why)
            {
                if (!ok) throw new InvalidOperationException(id+" job — "+why);
            }
            Require(exits?.Length==2 && (exits[0].at-exits[1].at).sqrMagnitude>4 && landmarks?.Length>0 && cameras?.Length>0 &&
                panels?.Length>0 && people?.Length>0 && gates!=null && caches!=null,"incomplete data");
            var roles=new HashSet<string>();
            int cards=0, keys=0, guards=0;
            foreach(var person in people)
            {
                Require(!string.IsNullOrWhiteSpace(person.name) && roles.Add(person.name),
                    "missing or duplicate role "+person.name);
                Require(person.route?.Length>0,person.name+" has no route");
                if(person.guard) guards++;
                if(string.IsNullOrEmpty(person.credential)) continue;
                Require(person.staff && !person.guard,"public staff must hold credentials");
                if (person.credential==ItemDefinition.StaffKey) keys++;
                else if(person.credential==ItemDefinition.StaffCard) cards++;
                else Require(false,"unknown credential");
            }
            Require(keys==1 && cards==1 && guards>0,"check staff credentials and guards");
            var configured=new HashSet<int>();
            void Check(Gate gate,bool door)
            {
                int i=gate.action;
                Require((uint)i<layout.actions.Length && configured.Add(i) &&
                    layout.actions[i].Door==door,"invalid action "+i);
                Require(string.IsNullOrEmpty(gate.requires) ||
                    gate.requires is ItemDefinition.StaffKey or ItemDefinition.StaffCard or ItemDefinition.Cutters,
                    "bad requirement "+i);
            }
            foreach(var gate in gates) Check(gate,true);
            foreach(var cache in caches)
            {
                Check(cache,false);
                Require(cache.requires!=ItemDefinition.Cutters,"cutters are for security equipment, not storage");
                Require(!cache.glass || cache.alarm && string.IsNullOrEmpty(cache.requires),"invalid display circuit");
                Require(cache.pool?.Length>0,"empty pool "+cache.action);
                foreach(var item in cache.pool)
                    Require(!string.IsNullOrEmpty(item) &&
                        (item is ItemDefinition.Cash or ItemDefinition.Change ||
                         ItemDefinition.IsTool(item) || Jewelry.Price(item)>0),
                        "bad loot "+item+" at "+cache.action);
            }
            for(int i=0;i<layout.actions.Length;i++)
                Require(layout.actions[i].Door || configured.Contains(i),"missing cache "+i);
        }
    }
}
