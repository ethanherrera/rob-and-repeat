using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // District plan uses metres east and south. The texture includes margins for the rotating crop.
        internal static Vector2 Plan(Vector3 world)
        {
            var local=world-MissionBend.Offset;
            return new Vector2(local.x,-local.z);
        }
        const int ExitRow=4;
        readonly (string name, Vector2 point)[] Landmarks =
        {
            ("Corner Shop",new(46,67.2f)), ("8/12 Market",new(163.5f,64.4f)),
            ("Royale Jewelers",new(114.225f,47.746f)), ("Palma Plaza",new(131.5f,83.2f)),
            default, // Assigned when the district loads.
            ("Royale Bank",Plan(MissionBend.BankEntrance))
        };
        const float MapScale=3.8f, RadarScale=1.35f;
        static readonly Rect MapArea=new(-303,-260,836,520);
        static readonly Vector2 MapOrigin=MapArea.position-Vector2.up*30;
        static readonly Rect CloseMapArea=new(-540,227,220,34);
        static Rect LandmarkRow(int i) => new(-540,-148+i*39,220,39);
        static Vector2 UV(Vector2 point) => new((point.x+60)/340,(205-point.y)/260);
        Vector2? waypoint;
        int mapFocus=-1;
        Vector2 mapCursor;
        void ControlMap()
        {
            if(mapFocus==-1 || Pad.R3)
            {
                mapCursor=MapOrigin+Plan(district.CityPoint(player.transform.position))*MapScale;
                mapFocus=-2;
            }
            if(Pad.Y!=0 && Pad.UsingDpad)
            {
                mapFocus=mapFocus<0?(Pad.Y>0?0:Landmarks.Length-1):(mapFocus+Pad.Y+Landmarks.Length)%Landmarks.Length;
                mapCursor=MapOrigin+Landmarks[mapFocus].point*MapScale;
            }
            else if(Pad.Move!=Vector2.zero)
            {
                mapCursor+=new Vector2(Pad.Move.x,-Pad.Move.y)*Time.unscaledDeltaTime*435*Sensitivity(Pad.MapSpeed);
                mapFocus=-2;
            }
            mapCursor=Vector2.Max(MapArea.min,Vector2.Min(MapArea.max-Vector2.one,mapCursor));
            menuPointer=mapCursor;
            foreach(var place in Landmarks)
            {
                var p=MapOrigin+place.point*MapScale;
                if(Vector2.Distance(mapCursor,p)<14){menuPointer=p;break;}
            }
        }
        Texture2D mapArt,mapSymbols;

        void UpdateMap(Keyboard key,Mouse mouse)
        {
            if (Pad.Map || key.mKey.wasPressedThisFrame || (key.escapeKey.wasPressedThisFrame || Pad.Back) || MenuClick(CloseMapArea,mouse))
            {
                SetMode(ScreenMode.Playing);
                return;
            }
            if(Pad.Active)ControlMap();
            if (Pad.Triangle || mouse.rightButton.wasPressedThisFrame)
            {
                pressedButton=null;
                waypoint=null;
                return;
            }
            for (int i=0;i<Landmarks.Length;i++)
                if (MenuClick(LandmarkRow(i),mouse))
                {
                    waypoint=Landmarks[i].point;
                    return;
                }
            if (!Pad.Confirm && !MenuClick(MapArea,mouse)) return;
            waypoint=(menuPointer-MapOrigin)/MapScale;
            foreach (var place in Landmarks)
                if (Vector2.Distance(place.point,waypoint.Value)*MapScale<=16)
                {
                    waypoint=place.point;
                    break;
                }
        }

        void LoadMapArt()
        {
            if (!mapArt) mapArt=Resources.Load<Texture2D>("JobUI/BendMap");
            if (!mapSymbols) mapSymbols=Resources.Load<Texture2D>("JobUI/BendSymbols");
        }

        // Compose in the same centered reference space as the HUD, including on ultrawide displays.
        static void TurnMap(float degrees,Vector2 pivot)
        {
            GUI.matrix=GUI.matrix*Matrix4x4.TRS(pivot,Quaternion.Euler(0,0,degrees),Vector3.one)
                *Matrix4x4.Translate(-pivot);
        }

        // Cover the old courtyard on the district plan, in the same east/south space.
        static void BankFootprint(Vector2 origin,float scale)
        {
            var front=origin+Plan(MissionBend.BankEntrance)*scale;
            Panel(front.x-11*scale,front.y,22*scale,27.7f*scale,new Color32(14,25,27,255));
            Panel(front.x-11*scale,front.y,22*scale,Mathf.Max(1,.3f*scale),new Color32(128,95,48,255));
        }

        void LandmarkIcon(int index,Vector2 center,float size)
        {
            if (Landmarks[index].point!=Plan(MissionBend.BankEntrance))
            {
                MapIcon(index==ExitRow && district.Extraction==MissionBend.Garden ? 5 : index,center,size);
                return;
            }
            float r=size*.39f;
            Panel(center.x-r,center.y-r,r*2,r*2,Paper,r);
            Text(center.x-r,center.y-r,r*2,r*2,"$",Mathf.RoundToInt(size*.64f),Chip,TextAnchor.MiddleCenter,heavy);
        }

        void MapIcon(int index,Vector2 center,float size,float angle=0)
        {
            var matrix=GUI.matrix;
            if (angle!=0) TurnMap(angle,center);
            GUI.DrawTextureWithTexCoords(new Rect(center-Vector2.one*(size/2),Vector2.one*size),
                mapSymbols,new Rect(index/9f,0,1f/9,1));
            GUI.matrix=matrix;
        }

        void DrawCompass(Vector2 center)
        {
            LoadMapArt();
            var here=Plan(district.CityPoint(player.transform.position));
            float heading=district.Heading(yaw);
            Quaternion turn=Quaternion.Euler(0,0,-heading);
            Vector2 Rotate(Vector2 v) => turn*v;
            var bankCenter=Plan(MissionBend.BankEntrance)+Vector2.up*13.85f;
            DrawRadarFace(center,heading,district.Radar(mapArt,UV(here),140/RadarScale),
                (bankCenter-here).sqrMagnitude<33*33 ? center-here*RadarScale : null);
            for (int i=0;i<Landmarks.Length;i++)
            {
                var offset=(Landmarks[i].point-here)*RadarScale;
                if (offset.sqrMagnitude<58*58) LandmarkIcon(i,center+Rotate(offset),21);
            }
            DrawCompassHeading(center,turn,here);
        }

        void DrawRadarFace(Vector2 center,float heading,Texture texture,Vector2? bankOrigin=null)
        {
            Panel(center.x-74,center.y-74,148,148,Chip,74);
            var matrix=GUI.matrix;
            TurnMap(-heading,center);
            GUI.DrawTexture(new Rect(center.x-70,center.y-70,140,140),texture,
                ScaleMode.StretchToFill,true,0,Color.white,0,70);
            if (bankOrigin.HasValue) BankFootprint(bankOrigin.Value,RadarScale);
            for (int i=0;i<3;i++)
            {
                TurnMap(90,center);
                Panel(center.x-1,center.y-71,2,6,Paper);
            }
            GUI.matrix=matrix;
        }

        // Both compasses follow the player's pin. An exit is just another map icon.
        internal Vector2 CompassBearing(Vector2 here) =>
            waypoint.HasValue ? (waypoint.Value-here).normalized : Vector2.zero;

        string WaypointDistance(Vector2 here) =>
            waypoint.HasValue ? $"{Mathf.RoundToInt(Vector2.Distance(here,waypoint.Value))} m" : "";

        void DrawCompassHeading(Vector2 center,Quaternion turn,Vector2 here)
        {
            var bearing=CompassBearing(here);
            MapIcon(6,center,27);
            var north=center+(Vector2)(turn*Vector2.down)*(bearing.y<-.96f ? 54 : 70);
            Panel(north.x-9,north.y-9,18,18,Chip,9);
            Text(north.x-9,north.y-9,18,18,"N",12,Paper,TextAnchor.MiddleCenter,heavy);
            if (bearing!=Vector2.zero)
            {
                Vector2 direction=turn*bearing;
                MapIcon(8,center+direction*69,40,Vector2.SignedAngle(Vector2.down,direction));
            }
        }

        void DrawMap()
        {
            if (Event.current.type!=EventType.Repaint) return;
            LoadMapArt();
            Panel(-565,-280,1118,560,Chip,12);
            Text(-533,-250,220,46,"SAN ROSARIO",34,Paper,Left,headline);
            Text(-532,-206,220,26,"FREE ROAM",14,Yellow,Left,heavy);
            Panel(-532,-163,200,1,Slate);
            Panel(-532,123,200,1,Slate);
            var uv=UV((MapArea.position-MapOrigin+Vector2.up*MapArea.height)/MapScale);
            GUI.DrawTextureWithTexCoords(MapArea,mapArt,new Rect(uv.x,uv.y,220f/340,MapArea.height/MapScale/260));
            var here=Plan(district.CityPoint(player.transform.position));
            BankFootprint(MapOrigin,MapScale);
            string distance=WaypointDistance(here);
            bool custom=waypoint.HasValue;
            for (int i=0;i<Landmarks.Length;i++)
            {
                var place=Landmarks[i];
                var row=LandmarkRow(i);
                bool selected=waypoint==place.point;
                LandmarkIcon(i,MapOrigin+place.point*MapScale,35);
                LandmarkIcon(i,new Vector2(-519,row.center.y),29);
                Text(-495,row.y,158,row.height,place.name,17,selected||Pad.Active && mapFocus==i||row.Contains(menuPointer)?Yellow:Paper,Left,selected?heavy:body);
                if (!selected) continue;
                custom=false;
                Text(-385,row.y,53,row.height,distance,15,Yellow,Right);
            }
            MapIcon(6,MapOrigin+here*MapScale,40,district.Heading(yaw));
            if (waypoint.HasValue)
            {
                var p=MapOrigin+waypoint.Value*MapScale;
                p.x=Mathf.Clamp(p.x,MapArea.xMin+16,MapArea.xMax-16);
                p.y=Mathf.Max(MapArea.yMin+20,p.y-(custom?11:28));
                MapIcon(7,p,40);
                if (custom) Text(-532,132,200,26,"Waypoint   "+distance,16,Yellow,Left);
            }
            DrawMapControls();
        }

        void DrawMapControls()
        {
            Panel(487,-245,30,30,Chip,15);
            Text(487,-245,30,30,"N",14,Paper,TextAnchor.MiddleCenter,heavy);
            void HintRow(float y,string binding,string action,Color color)
            {
                if(Pad.Active)controls.Keycap(new Rect(-532,y+3,34,25),binding,Paper,Dark,15);
                else Text(-532,y,44,32,binding,14,Paper,Left,heavy);
                Text(-486,y,150,32,action,15,color,Left);
            }
            if(Pad.Active)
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
    }
}
