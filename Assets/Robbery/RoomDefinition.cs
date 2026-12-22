using System;
using UnityEngine;

namespace RobAndRepeat
{
    // All measurements are local metres. The layout owns the world position.
    [Serializable]
    internal sealed class RoomDefinition
    {
        [Serializable] internal struct Opening { public string role,edge; public float x,width; }
        [Serializable] internal struct Anchor { public string role; public float x,y,z; }
        [Serializable] internal struct CollisionPart { public string path; public bool cover; }
        [Serializable] internal struct Solid { public string label; public bool cover,browse; public float x,z,width,depth,height,bottom; }
        [Serializable] internal struct Stop { public float x,z,yaw; }
        [Serializable] internal struct Route { public Stop[] stops; }

        [Serializable] internal struct Fixture { public string asset,stackId; public float x,y,z,yaw; }
        public Fixture[] fixtures;
        public string model,sizeType;
        public float width,depth,height,front,canopyWidth,canopyProjection;
        public CollisionPart[] collisionParts;
        public Opening[] openings;
        public Anchor[] anchors;
        public Solid[] solids;
        public Route[] routes;

        internal static RoomDefinition Load(string id)
        {
            var file=Resources.Load<TextAsset>("Rooms/"+id+".room");
            if (!file) throw new InvalidOperationException($"Missing room {id}");
            var room=JsonUtility.FromJson<RoomDefinition>(file.text);
            room.Validate();
            return room;
        }

        internal Vector3 Point(string role)
        {
            foreach (var a in anchors)
                if (a.role==role) return new Vector3(a.x,a.y,a.z);
            throw new InvalidOperationException($"{model} has no {role} anchor");
        }

        internal Opening Door(string role)
        {
            foreach (var door in openings)
                if (door.role==role) return door;
            throw new InvalidOperationException($"{model} has no {role} opening");
        }

        internal Vector3 Connect(string role,RoomDefinition child,float jamb=0)
        {
            var exit=Door(role);
            var entry=child.Door(role);
            if (exit.edge!="rear" || entry.edge!="front" || !Mathf.Approximately(exit.width,entry.width))
                throw new InvalidOperationException($"Incompatible {role} connection between {model} and {child.model}");
            return new Vector3(exit.x-entry.x,0,front+depth+jamb-child.front);
        }

        internal void Validate()
        {
            void Require(bool ok,string field)
            {
                if (!ok) throw new InvalidOperationException($"Invalid room {model} / {field}");
            }
            bool Contains(float x,float z) => Mathf.Abs(x)<=width/2+.001f && z>=front-.001f && z<=front+depth+.001f;
            var dimensions=sizeType switch
            {
                "Hideout" => new Vector3(6.4f,3.6f,7.6f),
                "Vault" => new Vector3(7.6f,3.3f,3.7f),
                "Office" => new Vector3(3.8f,3.3f,3.7f),
                "Utility" => new Vector3(3.8f,3.36f,3.69f),
                "Closet" => new Vector3(2.82f,3.36f,3.69f),
                "Corridor" => new Vector3(10.42f,3.36f,2),
                "CompactRetail" => new Vector3(9.6f,3.3f,9.6f),
                "LargeRetail" => new Vector3(16,3.36f,10),
                _ => throw new InvalidOperationException($"Unknown room size {sizeType}")
            };
            Require(new Vector3(width,height,depth)==dimensions,"dimensions");
            Require(openings is {Length:>0} && anchors is {Length:>0} && solids!=null && routes!=null && collisionParts!=null,"data");
            var names=new System.Collections.Generic.HashSet<string>();
            foreach (var door in openings)
            {
                Require(names.Add(door.role) && door.edge is "front" or "rear" &&
                    door.width>=.9f && Mathf.Abs(door.x)+door.width/2<=width/2+.001f,door.role);
                float z=door.edge=="front" ? front+.4f : front+depth-.4f;
                foreach (var box in solids)
                    Require(box.bottom>=2 || Mathf.Abs(box.x-door.x)>=(box.width+door.width)/2-.001f ||
                            Mathf.Abs(box.z-z)>=box.depth/2+.39f,door.role+" clearance");
            }
            names.Clear();
            foreach (var a in anchors)
                Require(names.Add(a.role) && Contains(a.x,a.z) && a.y>=0 && a.y<=height,a.role);
            foreach (var box in solids)
                Require(box.width>0 && box.depth>0 && box.height>0 && box.bottom>=0 &&
                    Mathf.Abs(box.x)+box.width/2<=width/2+.2f && box.z-box.depth/2>=front-.2f &&
                    box.z+box.depth/2<=front+depth+.2f && box.bottom+box.height<=height+.2f,box.label);
            foreach (var route in routes)
            {
                Require(route.stops is {Length:>1},"route");
                foreach (var stop in route.stops) Require(Contains(stop.x,stop.z),"route stop");
            }
        }
    }
}
