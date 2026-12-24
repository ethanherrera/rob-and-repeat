using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        internal bool Market { get; private set; }
        RoomDefinition sales,officeRoom;
        Vector3 salesOrigin,officeOrigin;
        Vector3 CheckoutOffset => salesOrigin+sales.Point("register")-new Vector3(1.53f,1.09f,.33f);
        Vector3 OfficeOffset => officeOrigin-new Vector3(4.08f,0,4.9f);

        readonly System.Collections.Generic.HashSet<Collider> browseSurfaces=new();

        static void ConfigureCover(BoxCollider collider,bool cover)
        {
            if (cover && !collider.TryGetComponent<CoverSurface>(out _))
                collider.gameObject.AddComponent<CoverSurface>();
        }

        readonly System.Collections.Generic.List<Rect> restrictedRooms=new();

        internal bool InMarketOffice(Vector3 position)
        {
            if(!Market || Royale || officeRoom==null)return false;
            var local=root.InverseTransformPoint(position)-officeOrigin;
            return Mathf.Abs(local.x)<officeRoom.width/2 && local.z>officeRoom.front && local.z<officeRoom.front+officeRoom.depth;
        }

        internal bool Restricted(Vector3 position)
        {
            if(AtBank)
            {
                var delta=position-MissionBend.BankEntrance;
                if(Mathf.Abs(delta.x)<11 && delta.z< -8.9f && delta.z> -27.7f) return true;
            }
            var point=new Vector2(position.x,position.z);
            foreach(var room in restrictedRooms)
                if (room.Contains(point)) return true;
            return false;
        }

        Transform PlaceRoom(RoomDefinition room,Vector3 origin,bool restricted=false)
        {
            if (restricted)
                restrictedRooms.Add(new Rect(origin.x-room.width*.5f,origin.z+room.front,room.width,room.depth));
            var asset=Resources.Load<GameObject>(room.model);
            var instance=Instantiate(asset,root,false).transform;
            instance.position=origin;
            foreach (var part in room.collisionParts)
            {
                ConfigureCover(instance.Find(part.path).gameObject.AddComponent<BoxCollider>(),part.cover);
            }
            foreach (var box in room.solids)
            {
                var collider=Block(box.label,origin.x+box.x,box.bottom+box.height/2,origin.z+box.z,
                    box.width,box.height,box.depth);
                collider.transform.SetParent(instance,true);
                ConfigureCover(collider,box.cover);
                if (IsFrontWindow(room,box) || room==sales && !Market && box.label=="Wall" && box.x>4.8f)
                    windowWalls.Add(collider);
                if (box.browse) browseSurfaces.Add(collider);
            }
            return instance;
        }

        void BuildRooms()
        {
            sales=RoomDefinition.Load(Royale ? "RoyaleShowroom" : Market ? "MarketSales" : "CornerSales");
            officeRoom=RoomDefinition.Load(Royale ? "RoyaleOffice" : "BackOffice");
            salesOrigin=new Vector3(-sales.Door("street").x,0,-4.8f-sales.front);
            var showroom=PlaceRoom(sales,salesOrigin);
            if (Royale) BuildShowroom(showroom);
            if (!Market)
            {
                officeOrigin=salesOrigin+sales.Connect("office",officeRoom,.1f);
                return;
            }
            var hall=RoomDefinition.Load(Royale ? "RoyaleHall" : "BackHall");
            var hallOrigin=salesOrigin+sales.Connect(Royale ? "private" : "public",hall);
            if (hallOrigin!=salesOrigin+sales.Connect("staff",hall))
                throw new System.InvalidOperationException("Staff entrance does not align with the hall");
            PlaceRoom(hall,hallOrigin,restricted:Royale);
            var bathroom=RoomDefinition.Load(Royale ? "RoyaleRestroom" : "Restroom");
            var closet=RoomDefinition.Load(Royale ? "RoyaleJanitor" : "Janitor");
            var wash=PlaceRoom(bathroom,hallOrigin+hall.Connect("restroom",bathroom),restricted:Royale);
            var supplies=PlaceRoom(closet,hallOrigin+hall.Connect("janitor",closet),restricted:true);
            if (Royale)
            {
                AddLeaf(wash,"RESTROOMLeaf",-.56f,7.2f,1.08f,null);
                AddLeaf(supplies,"SUPPLIESLeaf",2.78f,7.2f,1.08f,null);
            }
            officeOrigin=hallOrigin+hall.Connect("office",officeRoom,.1f);
        }

        internal bool Inside(Vector3 p) => Royale ? RoyaleLayout.Contains(p) : Market ? EightTwelveLayout.Inside(p) :
            Mathf.Abs(p.x)<4.8f && Mathf.Abs(p.z)<4.9f || layout.InOffice(p);

        void BuildMarket()
        {
            Block("Ground",0,-.1f,1.32f,24,.2f,26);
            foreach (float x in new[]{-11.9f,11.9f}) Block("Side boundary",x,3,1.32f,.2f,6.2f,26);
            foreach (float z in new[]{-11.6f,14.24f}) Block("Boundary",0,3,z,24,6.2f,.2f);

            if (Royale) return;
            // Use the model's floor-plan coordinates, with the street entrance at (0,-4.8).
            void Box(string name,float x,float y,float w,float d,float h,float bottom=0) =>
                Block(name,x+1,bottom+h/2,y-4.8f,w,h,d);
            foreach (float x in new[]{-7.15f,-3.1f,1.1f,6.95f}) Box("Bollard",x,-1.33f,.21f,.21f,.86f);
            foreach (float x in new[]{-9.3f,9.3f}) Box("Street lamp",x,-2,.14f,.14f,5.5f);
        }
    }

    public class EightTwelveLayout : PursuitLayout
    {
        public override RectInt Grid => new(-78,-76,156,170);
        public override Vector3 GuardPost => new(1.18f,0,-5.58f);
        internal static bool Inside(Vector3 p) =>
            p.x>=-7 && p.x<=9 && p.z>=-4.8f && p.z<=5.2f ||
            p.x>=-1.42f && p.x<=9 && p.z>=5.2f && p.z<=10.9f;
        public override bool InOffice(Vector3 p) => p.x>=5.2f && p.x<=9 && p.z>=7.25f && p.z<=10.9f;
        public override Vector3 DoorApproach(Vector3 from) => new(7.1f,0,InOffice(from)?7.95f:6.55f);
        public override Vector3 Arrival(float side,float progress) =>
            new(side*Mathf.Lerp(14,1.48f,progress),0,-7.85f);
        public override bool Entering(Vector3 from,Vector3 target) => !Inside(from) && Inside(target);
        public override bool CoverExit(Vector3 known,bool holding) =>
            Inside(known) && known.z>=(holding ? -3.35f : -2f);

        public override Vector3 PatrolPoint(int step,float side) => (step%7) switch
        {
            0 => new(side*3,0,-3.4f),
            1 => side<0 ? new(-3.1f,0,3.25f) : new(3.4f,0,2.9f),
            2 => new(side<0 ? -.32f : 7.07f,0,6.2f),
            3 => new(side<0 ? 3.3f : -1.14f,0,-2.7f),
            4 => new(side*3,0,-8),
            5 => new(side*10.4f,0,1.9f),
            _ => new(side*1.5f,0,-8.5f)
        };

        public override Vector3 SearchPoint(Vector3 origin,int step,float side,bool unlocked)
        {
            if (step==0) return origin;
            if (!Inside(origin)) return PatrolPoint(step==1 ? 4 : 5,side);
            if (origin.z>4 && step==1)
                return unlocked && !InOffice(origin) ? new(7.1f,0,8.4f) : new(3.8f,0,6.2f);
            return step==1 ? new(-3.1f,0,3.24f) : new(3.6f,0,-2.8f);
        }
    }
}
