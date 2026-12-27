#if UNITY_EDITOR || RR_ALPHA_LEVELS
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // Build at most one painted template per rolled definition, on first
        // reveal. The copies are scenery without physics or a second pickup path.
        readonly Dictionary<string,(Transform model,Vector3 size)> alphaTemplates=new();
        readonly List<Material> alphaItemPaints=new();
        readonly List<AlphaLevel.Mechanism> alphaClosing=new();

        static Transform AlphaSource(ItemInstance item)
        {
            if (item.IsCash) return DroppedItem.GarageModel(item);
            if (item.IsJewelry) return Jewelry.Get(item.definitionId).Model.transform;
            string name=item.Goods!=null ? "Merchandise/"+item.definitionId :
                item.IsMedicine ? item.MedicineModel : item.IsCutters ? "ReserveCutters" :
                item.IsLockpick ? "Lockpicks" : "ZipTies";
            return Resources.Load<GameObject>(name).transform;
        }

        (Transform model,Vector3 size) AlphaTemplate(string id,ItemInstance item=null)
        {
            if (alphaTemplates.TryGetValue(id,out var template)) return template;
            var source=item!=null ? AlphaSource(item) : Resources.Load<GameObject>("Merchandise/"+id).transform;
            var root=new GameObject("Stock "+id).transform;
            root.SetParent(alphaWorld.transform,false);
            var model=Instantiate(source,root,true);
            model.localPosition=Vector3.zero;
            model.gameObject.SetActive(true);
            if (item!=null && (item.IsLockpick || item.IsZipTie))
                foreach (Transform part in model)
                    part.gameObject.SetActive(part.name==(item.IsLockpick ? "HookPick" : "ClosedTie"));
            alphaItemPaints.AddRange(Store.ApplyPaints(model));
            var meshes=model.GetComponentsInChildren<MeshRenderer>();
            var bounds=meshes[0].bounds;
            foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            // Models such as the cash bundle use the shop's origin.
            model.position+=root.position-bounds.center;
            root.gameObject.SetActive(false);
            return alphaTemplates[id]=(root,bounds.size);
        }

        // A deep shipping case has a carton under the removable stock.
        // The packed carton is scenery and remains after the prize is taken.
        void ShowAlphaPacking(AlphaLevel.Mechanism action,AlphaStock stock,AlphaJob.Cache cache)
        {
            var parcel=AlphaTemplate("parcel");
            var packing=stock.Packing=Instantiate(parcel.model,alphaWorld.transform,false);
            packing.name="Packing";
            float height=cache.packingHeight;
            var center=cache.rest-Vector3.up*(height*.5f);
            var front=Vector3.ProjectOnPlane(action.at-action.parts[0].pivot,Vector3.up).normalized;
            // Centre on the enclosing case even when the item sits toward the
            // hinge. The label faces the latch and the tape supports the item.
            float area=float.PositiveInfinity;
            float scale=height/parcel.size.y;
            float across=scale;
            foreach (var box in alpha.boxes)
            {
                float footprint=box.size.x*box.size.z;
                if (footprint>=area) continue;
                var bounds=new Bounds(box.center,box.size);
                if (!bounds.Contains(cache.rest) || !bounds.Contains(cache.rest-Vector3.up*height)) continue;
                area=footprint;
                center.x=box.center.x;
                center.z=box.center.z;
                float width=Mathf.Abs(Vector3.Dot(Vector3.Cross(Vector3.up,front),box.size));
                float depth=Mathf.Abs(Vector3.Dot(front,box.size));
                across=Mathf.Min(scale,.78f*Mathf.Min(width/parcel.size.x,depth/parcel.size.z));
            }
            packing.SetPositionAndRotation(center,Quaternion.LookRotation(front));
            packing.localScale=new Vector3(across,scale,across);
            packing.gameObject.SetActive(true);
        }

        void ShowAlphaItem(AlphaLevel.Mechanism action,AlphaStock stock)
        {
            if (stock.Model)
            {
                stock.Model.gameObject.SetActive(true);
                return;
            }
            string id=stock.Item.definitionId;
            var template=AlphaTemplate(id,stock.Item);
            var cache=(AlphaJob.Cache)stock.Gate;
            if (cache.packingHeight>0) ShowAlphaPacking(action,stock,cache);
            var part=action.parts[0];
            var box=part.box;
            bool drawer=action.kind=="drawer";
            var parent=drawer ? part.Solid.transform : alphaWorld.transform;
            var model=stock.Model=Instantiate(template.model,parent,false);
            model.name="Contents "+id;
            var size=template.size;
            var rest=cache.rest;
            var origin=rest!=Vector3.zero ? rest : ApproximateAlphaRest(part,drawer);
            if (drawer && action.Open && !action.Moving) origin+=part.slide;

            // Fit to the measured clear space above the shelf in metres.
            // Lay bottles and cans flat, keeping their actual proportions.
            Quaternion orientation=Quaternion.identity;
            if (size.y>Mathf.Max(size.x,size.z))
            {
                orientation=Quaternion.Euler(0,0,90);
                size=new Vector3(size.y,size.x,size.z);
            }
            float width=.19f,depth=.19f,height=.08f;
            if (drawer)
            {
                // Align the long side with the travel of the tray so contents
                // clear the narrowest till partitions and archive sleeves.
                bool alongX=Mathf.Abs(part.slide.x)>Mathf.Abs(part.slide.z);
                if (alongX!=(size.x>size.z))
                {
                    orientation=Quaternion.Euler(0,90,0)*orientation;
                    size=new Vector3(size.z,size.y,size.x);
                }
                float length=Mathf.Min(width,part.slide.magnitude*.6f);
                width=alongX ? length : .12f;
                depth=alongX ? .12f : length;
                height=Mathf.Clamp(box.size.y-.06f,.035f,height);
            }
            else if (part.turn.y==0 && Mathf.Min(box.size.x,box.size.z)<.42f)
            {
                width=depth=.14f;
                height=.065f;
            }
            float scale=Mathf.Min(Mathf.Min(width/size.x,depth/size.z),height/size.y);
            model.localScale=Vector3.one*scale;
            model.SetPositionAndRotation(origin+Vector3.up*(size.y*scale*.5f+.002f),orientation);
            model.gameObject.SetActive(true);
        }

        // New jobs can still be explored before the measured floor of each
        // cache has been authored. All five release jobs supply these points.
        static Vector3 ApproximateAlphaRest(AlphaLevel.Part part,bool drawer)
        {
            var box=part.box;
            var origin=box.center-Vector3.up*(box.size.y*.5f);
            if (drawer) return origin+Vector3.up*.025f;
            if (part.turn.y==0) return origin-Vector3.up*.09f;
            var edge=Vector3.ProjectOnPlane(box.center-part.pivot,Vector3.up);
            var outward=Vector3.Cross(Vector3.up,edge).normalized*Mathf.Sign(part.turn.y);
            return origin-outward*.18f+Vector3.up*.04f;
        }

        // A moving drawer can reverse if someone steps into it. Hide its
        // contents only when it actually reaches the fully closed pose.
        void CheckAlphaClosures()
        {
            for (int i=alphaClosing.Count-1;i>=0;i--)
            {
                var action=alphaClosing[i];
                if (action.Moving) continue;
                var model=alphaStock[action].Model;
                if (!action.Open && model) model.gameObject.SetActive(false);
                alphaClosing.RemoveAt(i);
            }
        }

        static void RemoveAlphaItem(AlphaStock stock)
        {
            if (!stock.Model) return;
            stock.Model.gameObject.SetActive(false);
            Destroy(stock.Model.gameObject);
            stock.Model=null;
        }

        void ClearAlphaModels()
        {
            foreach (var template in alphaTemplates.Values) Destroy(template.model.gameObject);
            foreach (var paint in alphaItemPaints) Destroy(paint);
            alphaTemplates.Clear();
            alphaItemPaints.Clear();
            alphaClosing.Clear();
        }
    }
}
#endif
