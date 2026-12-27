using UnityEngine;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        Material storefrontGlass;
        readonly System.Collections.Generic.List<BoxCollider> windowWalls=new();

        internal void GlazeDestination(Transform world)
        {
            // Doors carry their apertures with them. A window spanning several
            // wall segments can cross more than one solid, as in San Rosario.
            var walls=world.GetComponentsInChildren<BoxCollider>();
            foreach (var pane in world.GetComponentsInChildren<MeshRenderer>())
            {
                if (pane.name!=GlassPane.WindowName) continue;
                var leaf=pane.transform.parent.parent;
                var bounds=pane.bounds;
                bool narrowX=bounds.size.x<bounds.size.z;
                bool bound=false;
                foreach (var wall in walls)
                {
                    if (!bounds.Intersects(wall.bounds) || wall.isTrigger) continue;
                    if (leaf!=world && wall.transform.parent!=leaf) continue;
                    var size=wall.bounds.size;
                    if ((size.x<size.z)!=narrowX || size.y<.34f || Mathf.Min(size.x,size.z)>.65f) continue;
                    GlassPane.Attach(this,wall,pane);
                    // A pier touching an edge does not cover the open span.
                    var span=wall.bounds;
                    int across=narrowX ? 2 : 0;
                    bound|=span.min[across]<=bounds.min[across] && span.max[across]>=bounds.max[across] &&
                        span.min.y<=bounds.min.y && span.max.y>=bounds.max.y;
                }
                // Freestanding panes in otherwise open frames need a shot
                // surface without introducing a new player movement barrier.
                if (bound) continue;
                var glass=pane.gameObject.AddComponent<BoxCollider>();
                glass.center=pane.localBounds.center;
                glass.size=pane.localBounds.size;
                glass.isTrigger=true;
                GlassPane.Attach(this,glass,pane);
            }
        }

        void GlazeStorefront()
        {
            if (Royale)
            {
                foreach(var surface in root.GetComponentsInChildren<MeshRenderer>())
                    if (surface.name.StartsWith("StreetPane"))
                        foreach(var wall in windowWalls)
                            if (new Bounds(wall.center,wall.size).Contains(wall.transform.InverseTransformPoint(surface.transform.TransformPoint(surface.localBounds.center))))
                                GlassPane.Attach(this,wall,surface);
                return;
            }
            storefrontGlass=new Material(Resources.Load<Shader>("StorefrontGlass"));
            var quad=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            void Pane(BoxCollider wall,Vector3 center,float width,float bottom,float top,float yaw)
            {
                var pane=new GameObject("Storefront glass");
                pane.transform.SetParent(root,false);
                pane.transform.SetPositionAndRotation(center+Vector3.up*((bottom+top)*.5f),Quaternion.Euler(0,yaw,0));
                pane.transform.localScale=new Vector3(width,top-bottom,1);
                pane.AddComponent<MeshFilter>().sharedMesh=quad;
                var renderer=pane.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=storefrontGlass;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                GlassPane.Attach(this,wall,renderer);
            }

            // The room models already have mullions and a horizontal rail.
            void Panes(BoxCollider wall,Vector3 center,Vector3 across,int columns,float span,
                float upright,float sill,float rail,float top,float railWidth,float yaw)
            {
                float stride=span/columns;
                for (int column=0;column<columns;column++)
                {
                    var bay=center+across*((column+.5f)*stride-span*.5f);
                    Pane(wall,bay,stride-upright,sill+railWidth*.5f,rail-railWidth*.5f,yaw);
                    Pane(wall,bay,stride-upright,rail+railWidth*.5f,top-railWidth*.5f,yaw);
                }
            }

            foreach (var wall in windowWalls)
            {
                var bounds=new Bounds(wall.transform.position,wall.size);
                if (bounds.size.z>bounds.size.x)
                    Panes(wall,salesOrigin+new Vector3(4.82f,0,-1.26f),Vector3.forward,
                        4,7.04f,.087f,.86f,1.15f,2.42f,.06f,90);
                else if (Market)
                {
                    int columns=Mathf.RoundToInt(bounds.size.x/2);
                    var center=Floor(bounds.center)+Vector3.right*Mathf.Sign(bounds.center.x)*.05f;
                    Panes(wall,center,Vector3.right,columns,columns*2,.083f,.55f,1.06f,2.49f,.069f,0);
                }
                else
                    Panes(wall,Floor(bounds.center),Vector3.right,3,3.9f,.09f,.52f,1.05f,2.6f,.065f,0);
            }
        }

        bool IsFrontWindow(RoomDefinition room,RoomDefinition.Solid box) =>
            room==sales && (box.label=="Window" ||
                Market && box.label=="Wall" && Mathf.Abs(box.z-room.front)<.01f);
    }
}
