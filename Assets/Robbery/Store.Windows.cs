using UnityEngine;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        Material storefrontGlass;

        void GlazeStorefront()
        {
            // Royale already includes glass in its imported street front.
            if (Royale) return;
            storefrontGlass=new Material(Resources.Load<Shader>("StorefrontGlass"));
            var quad=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            void Pane(Vector3 center,float width,float bottom,float top,float yaw)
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
            }

            // The original solid walls retain movement, sight and hit rules.
            foreach(var box in sales.solids)
                if(IsFrontWindow(sales,box))
                    Pane(salesOrigin+new Vector3(box.x,0,box.z),box.width,
                        Market ? .55f : .52f,Market ? 2.49f : 2.6f,0);
            if(!Market) Pane(salesOrigin+new Vector3(4.82f,0,-1.26f),7.08f,.86f,2.42f,90);
        }

        bool IsFrontWindow(RoomDefinition room,RoomDefinition.Solid box) =>
            room==sales && (box.label=="Window" ||
                Market && box.label=="Wall" && Mathf.Abs(box.z-room.front)<.01f);
    }
}
