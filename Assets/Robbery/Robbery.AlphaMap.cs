#if UNITY_EDITOR || RR_ALPHA_LEVELS
using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // Same east/south drawing axes as San Rosario. Alpha positions are already in world metres.
        static Vector2 AlphaPlan(Vector3 world) => new(world.x,-world.z);

        // One plan per visit. The two views sample the same textures, including rotated
        // walls, landings, the open passages and the actual outer edge of each deck.
        internal sealed class AlphaChart
        {
            readonly string id;
            readonly string[] numbers;
            public string Number(int i) => numbers[i];
            readonly (float y,string label)[] floors;
            readonly Texture2D[] maps;
            readonly Rect bounds;
            readonly float scale;
            readonly Vector2 origin;
            RenderTexture radar;
            public readonly Rect area;
            public readonly AlphaJob.Point[] places;
            public readonly int exitStart;
            public readonly string title;
            public int Count => floors.Length;
            public string Name(int i) => floors[i].label;
            public Texture2D Map(int i) => maps[i];

            public AlphaChart(AlphaLevel level,AlphaJob job,string title)
            {
                this.title=title;
                id=job.id;
                // Walking surfaces from the five measured exports. Aircraft cabins and
                // platform steps are continuous with the surrounding ground plan.
                floors=id switch
                {
                    "hotel" => new[] {(0f,"Lobby"),(3.6f,"Guest rooms"),(7.2f,"Penthouse"),(10.8f,"Pool terrace")},
                    "ship" => new[] {(-3.2f,"Cargo hold"),(0f,"Weather deck"),(5.3f,"Upper deck")},
                    "train" => new[] {(.01f,"Carriages"),(3.01f,"Roof")},
                    _ => new[] {(0f,"Ground level")}
                };
                exitStart=job.landmarks.Length;
                numbers=new string[exitStart];
                for (int i=0;i<exitStart;i++) numbers[i]=(i+1).ToString();
                places=new AlphaJob.Point[exitStart+job.exits.Length];
                job.landmarks.CopyTo(places,0);
                job.exits.CopyTo(places,exitStart);

                var lo=AlphaPlan(level.spawn);
                var hi=lo;
                void Include(Vector2 p)
                {
                    lo=Vector2.Min(lo,p);
                    hi=Vector2.Max(hi,p);
                }
                foreach (var box in level.boxes)
                {
                    var p=AlphaPlan(box.center);
                    float angle=box.yaw*Mathf.Deg2Rad;
                    float c=Mathf.Abs(Mathf.Cos(angle)), s=Mathf.Abs(Mathf.Sin(angle));
                    var half=.5f*new Vector2(c*box.size.x+s*box.size.z,s*box.size.x+c*box.size.z);
                    Include(p-half);
                    Include(p+half);
                }
                foreach (var place in places) Include(AlphaPlan(place.at));
                foreach (var walk in level.walks)
                    foreach (var point in walk.points) Include(AlphaPlan(point));
                // Leave a blank rim so the clamped rotating crop stays dark at the shoreline.
                bounds=new Rect(lo-Vector2.one,hi-lo+Vector2.one*2);
                scale=Mathf.Min((MapArea.width-30)/bounds.width,(MapArea.height-30)/bounds.height);
                origin=MapArea.center-bounds.center*scale;
                area=new Rect(origin+bounds.min*scale,bounds.size*scale);
                maps=new Texture2D[floors.Length];
                for (int i=0;i<maps.Length;i++) maps[i]=Bake(level,i);
            }

            public int Floor(Vector3 p)
            {
                // Pier 07 sits below the waterline of the weather deck, outside the hold.
                if (id=="ship" && p.z < -10) return 1;
                for (int i=1;i<floors.Length;i++)
                    if (p.y<(floors[i-1].y+floors[i].y)*.5f) return i-1;
                return floors.Length-1;
            }

            public Vector2 Screen(Vector2 plan) => origin+plan*scale;
            public Vector2 Metres(Vector2 screen) => (screen-origin)/scale;
            public int NearestExit(Vector2 here)
            {
                int pick=exitStart;
                for (int i=pick+1;i<places.Length;i++)
                    if ((AlphaPlan(places[i].at)-here).sqrMagnitude<(AlphaPlan(places[pick].at)-here).sqrMagnitude)
                        pick=i;
                return pick;
            }

            public RenderTexture Radar(int floor,Vector2 playerPoint,float span)
            {
                if (!radar) radar=new RenderTexture(256,256,0) {name="Alpha compass"};
                var extent=new Vector2(span/bounds.width,span/bounds.height);
                var uv=Rect.PointToNormalized(bounds,playerPoint);
                uv.y=1-uv.y;
                var previous=RenderTexture.active;
                Graphics.Blit(maps[floor],radar,extent,uv-extent*.5f);
                RenderTexture.active=previous;
                return radar;
            }

            public void Release()
            {
                foreach (var texture in maps) if (texture) UnityEngine.Object.Destroy(texture);
                if (radar) UnityEngine.Object.Destroy(radar);
            }

            static readonly Color32 Sea=new(7,16,19,255), Outside=new(37,58,62,255),
                Deck=new(54,78,78,255), Wall=new(128,156,148,255), Obstacle=new(21,39,41,255),
                Steps=new(96,162,159,255), Threshold=new(221,175,101,255), Water=new(24,93,111,255);

            Texture2D Bake(AlphaLevel level,int floor)
            {
                float density=Mathf.Min(32,scale*1.6f);
                int width=Mathf.CeilToInt(bounds.width*density);
                int height=Mathf.CeilToInt(bounds.height*density);
                var pixels=new Color32[width*height];
                Array.Fill(pixels,Sea);
                float y=floors[floor].y;
                // Paint into bottom-up texture coordinates. Work only inside each projected
                // box and transform pixel centres back into the local XZ rectangle.
                void Paint(AlphaLevel.Box box,Color32 color,bool supported=false,bool stripe=false,bool door=false)
                {
                    float a=box.yaw*Mathf.Deg2Rad,c=Mathf.Cos(a),s=Mathf.Sin(a);
                    float min=door ? density/scale : .75f;
                    float w=Mathf.Max(box.size.x*Mathf.Abs(Mathf.Cos(box.roll*Mathf.Deg2Rad))*density*.5f,min);
                    float pitch=box.pitch*Mathf.Deg2Rad;
                    float d=Mathf.Max(box.size.z*Mathf.Abs(Mathf.Cos(pitch))*density*.5f,min);
                    // Include the pitched slab's lip at the landing, plus half a texel for rounding.
                    if (stripe) d+=box.size.y*Mathf.Abs(Mathf.Sin(pitch))*density*.5f+.5f;
                    float rx=Mathf.Abs(w*c)+Mathf.Abs(d*s),rz=Mathf.Abs(w*s)+Mathf.Abs(d*c);
                    float px=(box.center.x-bounds.xMin)*density-.5f;
                    float pz=(box.center.z+bounds.yMax)*density-.5f;
                    int x0=Mathf.Max(0,Mathf.CeilToInt(px-rx)),x1=Mathf.Min(width-1,Mathf.FloorToInt(px+rx));
                    int z0=Mathf.Max(0,Mathf.CeilToInt(pz-rz)),z1=Mathf.Min(height-1,Mathf.FloorToInt(pz+rz));
                    for (int z=z0;z<=z1;z++)
                    for (int x=x0;x<=x1;x++)
                    {
                        float dx=x-px,dz=z-pz;
                        float v=dx*s+dz*c;
                        if (Mathf.Abs(dx*c-dz*s)>w || Mathf.Abs(v)>d) continue;
                        int index=z*width+x;
                        if (supported && pixels[index].r==Sea.r) continue;
                        pixels[index]=stripe && (int)((v+d)*2/density)%2==1 ? Outside : color;
                    }
                }
                // A wall, lamp or depot touching the underside of a slab isn't another
                // walking surface. Container tops and the aircraft floors are solid volumes.
                bool Cabin(AlphaLevel.Box b) => id=="airport" && b.name.EndsWith(" deck",StringComparison.Ordinal);
                foreach (var b in level.boxes)
                {
                    if (b.pitch!=0 || b.name=="Balcony soffit") continue;
                    float slabOffset=b.center.y+b.size.y*.5f-y;
                    if (b.name is "Waterfront quay" or "Island" or "Quay floor" or "Pier 07" or "Platforms")
                    {
                        if (floor==Floor(b.center)) Paint(b,Outside);
                    }
                    else if (b.name.EndsWith(" half landing",StringComparison.Ordinal) && Mathf.Abs(slabOffset)<2)
                        Paint(b,Steps);
                    else if (b.name=="Coach ceiling" && floor==1) Paint(b,Outside);
                    else if (b.name=="Station step" && floor==0) Paint(b,Steps);
                    else if (b.name=="Lower landing" && floor==0) Paint(b,Deck);
                    else if (Cabin(b) || Mathf.Abs(slabOffset)<.2f && (b.size.y<=.45f || b.name=="Sealed cargo"))
                        Paint(b,b.name.EndsWith(" cab floor",StringComparison.Ordinal)?Steps:Deck);
                }
                foreach (var b in level.boxes)
                {
                    if (b.pitch==0 || b.size.y>.35f) continue;
                    float rise=Mathf.Abs(Mathf.Sin(b.pitch*Mathf.Deg2Rad)*b.size.z)*.5f;
                    // Both legs of the hotel's switchback are part of each adjoining floor.
                    float margin=b.name.EndsWith(" flight",StringComparison.Ordinal) ? 1.9f : .42f;
                    if (Mathf.Abs(b.center.y-y)<rise+margin) Paint(b,Steps,stripe:true);
                }
                foreach (var b in level.boxes)
                {
                    if (b.pitch!=0 || b.center.y+b.size.y*.5f<=y+.35f || b.center.y-b.size.y*.5f>y+1.65f) continue;
                    if (Cabin(b)) continue;
                    bool wall=b.size.y>=1.75f && Mathf.Min(b.size.x,b.size.z)<.55f;
                    Paint(b,b.name=="R Pool" ? Water : wall ? Wall : Obstacle,true);
                }
                foreach (var action in level.actions)
                    if (action.Door)
                        foreach (var part in action.parts)
                            if (Floor(part.box.center-Vector3.up*part.box.size.y*.5f)==floor)
                                Paint(part.box,Threshold,door:true);
                var map=new Texture2D(width,height,TextureFormat.RGBA32,true) {
                    name=title+" "+Name(floor),filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp };
                map.SetPixels32(pixels);
                map.Apply(true,true);
                return map;
            }
        }

        internal AlphaChart alphaChart;
        int alphaMapFloor,alphaWaypointFloor,alphaChosen;
        static Rect AlphaMapRow(int i) => new(-540,-155+i*33,220,33);
        static readonly Rect AlphaLower=new(-540,126,46,35),AlphaHigher=new(-366,126,46,35);

        void StartAlphaMap()
        {
            StopAlphaMap();
            if (!mapSymbols) mapSymbols=Resources.Load<Texture2D>("JobUI/BendSymbols");
            alphaChart=new AlphaChart(alpha,alphaJob,AlphaLevel.Maps[alphaSelection].title);
            alphaMapFloor=alphaChart.Floor(player.transform.position);
        }

        void StopAlphaMap()
        {
            alphaChart?.Release();
            alphaChart=null;
            waypoint=null;
            mapFocus=alphaChosen=-1;
            alphaWaypointFloor=alphaMapFloor=0;
        }

        void CenterAlphaMap()
        {
            var feet=player.transform.position;
            alphaMapFloor=alphaChart.Floor(feet);
            mapCursor=alphaChart.Screen(AlphaPlan(feet));
            if (Pad.Active) menuPointer=mapCursor;
            mapFocus=-2;
        }

        int AlphaSnap(Vector2 cursor)
        {
            int best=-1;
            float nearest=16*16;
            for (int i=0;i<alphaChart.places.Length;i++)
            {
                var p=alphaChart.places[i].at;
                if (alphaChart.Floor(p)!=alphaMapFloor) continue;
                float d=(alphaChart.Screen(AlphaPlan(p))-cursor).sqrMagnitude;
                if (d>nearest) continue;
                nearest=d;
                best=i;
            }
            return best;
        }

        void SetAlphaWaypoint(int index)
        {
            alphaChosen=index;
            if (index>=0)
            {
                var p=alphaChart.places[index].at;
                alphaMapFloor=alphaChart.Floor(p);
                waypoint=AlphaPlan(p);
            }
            else waypoint=alphaChart.Metres(menuPointer);
            alphaWaypointFloor=alphaMapFloor;
        }

        void UpdateAlphaMap(Keyboard key,Mouse mouse)
        {
            if (Pad.Map || key.mKey.wasPressedThisFrame || key.escapeKey.wasPressedThisFrame ||
                Pad.Back || MenuClick(CloseMapArea,mouse))
            {
                SetMode(ScreenMode.Playing);
                return;
            }
            if (mapFocus==-1 || Pad.R3) CenterAlphaMap();
            if (Pad.Triangle || mouse.rightButton.wasPressedThisFrame)
            {
                pressedButton=null;
                waypoint=null;
                alphaChosen=-1;
                return;
            }
            if (alphaChart.Count>1)
            {
                int step=Pad.Tab;
                if (Pad.UsingDpad && Pad.X!=0) step=Pad.X;
                float wheel=mouse.scroll.ReadValue().y;
                if (key.qKey.wasPressedThisFrame || wheel<0 || MenuClick(AlphaLower,mouse)) step=-1;
                if (key.eKey.wasPressedThisFrame || wheel>0 || MenuClick(AlphaHigher,mouse)) step=1;
                if (step!=0)
                {
                    alphaMapFloor=(alphaMapFloor+step+alphaChart.Count)%alphaChart.Count;
                    mapFocus=-2;
                    pressedButton=null;
                }
            }
            if (Pad.Active)
            {
                if (Pad.UsingDpad && Pad.Y!=0)
                {
                    int count=alphaChart.places.Length;
                    mapFocus=mapFocus<0 ? (Pad.Y>0 ? 0 : count-1) : (mapFocus+Pad.Y+count)%count;
                    var p=alphaChart.places[mapFocus].at;
                    alphaMapFloor=alphaChart.Floor(p);
                    mapCursor=alphaChart.Screen(AlphaPlan(p));
                }
                else if (Pad.Move!=Vector2.zero)
                {
                    mapCursor+=new Vector2(Pad.Move.x,-Pad.Move.y)*Time.unscaledDeltaTime*435*Sensitivity(Pad.MapSpeed);
                    mapFocus=-2;
                }
                var area=alphaChart.area;
                mapCursor=Vector2.Max(area.min,Vector2.Min(area.max-Vector2.one,mapCursor));
                int snap=AlphaSnap(mapCursor);
                menuPointer=snap<0 ? mapCursor : alphaChart.Screen(AlphaPlan(alphaChart.places[snap].at));
                if (Pad.Confirm) SetAlphaWaypoint(snap);
                return;
            }
            for (int i=0;i<alphaChart.places.Length;i++)
                if (MenuClick(AlphaMapRow(i),mouse))
                {
                    SetAlphaWaypoint(i);
                    return;
                }
            if (MenuClick(alphaChart.area,mouse)) SetAlphaWaypoint(AlphaSnap(menuPointer));
        }

        void AlphaPlaceIcon(int index,Vector2 center,float size)
        {
            if (index>=alphaChart.exitStart)
            {
                MapIcon(5,center,size);
                return;
            }
            float r=size*.38f;
            Panel(center.x-r,center.y-r,r*2,r*2,Paper,r);
            Text(center.x-r,center.y-r,r*2,r*2,alphaChart.Number(index),Mathf.RoundToInt(size*.54f),Chip,
                TextAnchor.MiddleCenter,heavy);
        }

        // The ladder links have a separate interaction point at each end. The lift
        // is already shown at full scale by the tinted cab floor on every plan.
        void DrawAlphaLadders()
        {
            if (alphaJob.id is not ("train" or "ship")) return;
            foreach (var link in alpha.links)
            {
                if (alphaChart.Floor(link.at-Vector3.up)!=alphaMapFloor) continue;
                var p=alphaChart.Screen(AlphaPlan(link.at));
                Panel(p.x-9,p.y-10,18,20,Chip,3);
                Panel(p.x-5,p.y-7,2,14,Mint);
                Panel(p.x+3,p.y-7,2,14,Mint);
                for (int i=-4;i<=4;i+=4) Panel(p.x-3,p.y+i-1,6,2,Mint);
            }
        }

        void DrawAlphaMap()
        {
            if (Event.current.type!=EventType.Repaint) return;
            if (mapFocus==-1) CenterAlphaMap();
            var feet=player.transform.position;
            var here=AlphaPlan(feet);
            Panel(-565,-280,1118,560,Chip,12);
            Text(-533,-250,220,46,alphaChart.title,alphaChart.title.Length>14?26:34,Paper,Left,headline);
            Text(-532,-206,200,26,alphaChart.Name(alphaMapFloor),17,Yellow,Left,heavy);
            if (waypoint.HasValue)
                Text(-532,-206,200,26,AlphaDistance(waypoint.Value-here),15,Yellow,Right,heavy);
            Panel(-532,-163,200,1,Slate);
            Panel(-532,119,200,1,Slate);
            Panel(MapArea.x,MapArea.y,MapArea.width,MapArea.height,new Color32(7,16,19,255));
            GUI.DrawTexture(alphaChart.area,alphaChart.Map(alphaMapFloor));
            DrawAlphaLadders();
            int nearest=waypoint.HasValue?-1:alphaChart.NearestExit(here);
            for (int i=0;i<alphaChart.places.Length;i++)
            {
                var place=alphaChart.places[i];
                var row=AlphaMapRow(i);
                bool visible=alphaChart.Floor(place.at)==alphaMapFloor;
                bool highlight=alphaChosen==i || (Pad.Active ? mapFocus==i : row.Contains(menuPointer));
                AlphaPlaceIcon(i,new Vector2(-519,row.center.y),29);
                var color=highlight?Yellow:i==nearest?Mint:visible?Paper:Muted;
                Text(-495,row.y,174,row.height,place.name,17,color,Left,alphaChosen==i||i==nearest?heavy:body);
                if (visible) AlphaPlaceIcon(i,alphaChart.Screen(AlphaPlan(place.at)),32);
            }
            if (alphaChart.Floor(feet)==alphaMapFloor) MapIcon(6,alphaChart.Screen(here),40,yaw);
            if (waypoint.HasValue && alphaWaypointFloor==alphaMapFloor)
            {
                var p=alphaChart.Screen(waypoint.Value);
                p.y=Mathf.Max(MapArea.yMin+18,p.y-(alphaChosen<0?11:26));
                MapIcon(7,p,38);
            }
            Panel(487,-245,30,30,Chip,15);
            Text(487,-245,30,30,"N",14,Paper,TextAnchor.MiddleCenter,heavy);
            if (alphaChart.Count>1)
            {
                void FloorKey(Rect rect,string binding)
                {
                    controls.Keycap(new Rect(rect.x+4,rect.y+4,38,26),binding,
                        rect.Contains(menuPointer)?Yellow:Paper,Dark,15);
                }
                FloorKey(AlphaLower,Pad.Active?"LB":"Q");
                FloorKey(AlphaHigher,Pad.Active?"RB":"E");
                Text(-494,126,128,35,"Change floor",15,Muted);
            }
            void HintRow(float y,string binding,string action,Color color)
            {
                if (Pad.Active) controls.Keycap(new Rect(-532,y+3,34,25),binding,Paper,Dark,15);
                else Text(-532,y,44,32,binding,14,Paper,Left,heavy);
                Text(-486,y,150,32,action,15,color,Left);
            }
            if (Pad.Active)
            {
                var matrix=GUI.matrix;
                GUI.matrix=matrix*Matrix4x4.Translate(menuPointer);
                InteractionUI.Crosshair();
                GUI.matrix=matrix;
                Hint(-225,314,"D-pad","Landmarks",false,18);
                Hint(55,314,"R3","Center on player",false,18);
            }
            HintRow(163,"LMB","Set waypoint",Muted);
            HintRow(195,Pad.Active?"NORTH":"RMB","Clear waypoint",Muted);
            HintRow(227,Pad.Active?"ESC":"M","Close",CloseMapArea.Contains(menuPointer)?Yellow:Muted);
        }

        int alphaMetres=-1;
        string alphaDistance;

        string AlphaDistance(Vector2 delta)
        {
            int metres=Mathf.RoundToInt(delta.magnitude);
            if (alphaMetres!=metres)
            {
                alphaDistance=metres+" m";
                alphaMetres=metres;
            }
            return alphaDistance;
        }

        void DrawAlphaCompass(float w,float h)
        {
            if (Event.current.type!=EventType.Repaint) return;
            var center=new Vector2(112-w,110-h);
            var feet=player.transform.position;
            int floor=alphaChart.Floor(feet);
            var here=AlphaPlan(feet);
            bool pinned=waypoint.HasValue;
            int target=pinned?alphaChosen:alphaChart.NearestExit(here);
            var destination=waypoint ?? AlphaPlan(alphaChart.places[target].at);
            int to=pinned?alphaWaypointFloor:alphaChart.Floor(alphaChart.places[target].at);
            var delta=destination-here;
            var turn=Quaternion.Euler(0,0,-yaw);
            Vector2 Rotate(Vector2 v) => turn*v;
            const float zoom=5;
            Panel(center.x-74,center.y-74,148,148,Chip,74);
            var matrix=GUI.matrix;
            TurnMap(-yaw,center);
            GUI.DrawTexture(new Rect(center.x-70,center.y-70,140,140),alphaChart.Radar(floor,here,140/zoom),
                ScaleMode.StretchToFill,true,0,Color.white,0,70);
            for (int i=0;i<3;i++)
            {
                TurnMap(90,center);
                Panel(center.x-1,center.y-71,2,6,Paper);
            }
            GUI.matrix=matrix;
            for (int i=0;i<alphaChart.places.Length;i++)
            {
                var at=alphaChart.places[i].at;
                var offset=(AlphaPlan(at)-here)*zoom;
                if (alphaChart.Floor(at)==floor && offset.sqrMagnitude<58*58)
                    AlphaPlaceIcon(i,center+Rotate(offset),21);
            }
            if (pinned && to==floor && delta.magnitude*zoom<55)
                MapIcon(7,center+Rotate(delta*zoom)+Vector2.down*7,24);
            MapIcon(6,center,27);
            var bearing=delta.normalized;
            var north=center+Rotate(Vector2.down)*(bearing.y<-.96f?54:70);
            Panel(north.x-9,north.y-9,18,18,Chip,9);
            Text(north.x-9,north.y-9,18,18,"N",12,Paper,TextAnchor.MiddleCenter,heavy);
            if (delta.sqrMagnitude>1)
            {
                var direction=Rotate(bearing);
                MapIcon(8,center+direction*69,40,Vector2.SignedAngle(Vector2.down,direction));
            }
            Panel(center.x-92,197-h,184,55,Chip,8);
            Text(center.x-90,199-h,180,24,target<0?"Waypoint":alphaChart.places[target].name,16,
                pinned?Yellow:Mint,TextAnchor.MiddleCenter,heavy);
            controls.Keycap(new Rect(center.x-82,224-h,Pad.Active&&Pad.Sony?34:23,19),"M",Paper,Dark,13);
            Text(center.x-(Pad.Active&&Pad.Sony?44:53),221-h,44,24,"Map",14,Muted,Left);
            Text(center.x-17,221-h,98,24,to==floor ? AlphaDistance(delta) : alphaChart.Name(to),14,Paper,Right);
        }
    }
}
#endif
