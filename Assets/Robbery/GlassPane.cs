using UnityEngine;
using System.Collections.Generic;

namespace RobAndRepeat
{
    // A storefront keeps its movement barrier. Only rays through the glazed area pass.
    internal sealed class GlassPane : MonoBehaviour
    {
        internal const string WindowName="Window pane";

        internal readonly struct Panel
        {
            internal readonly Store Owner;
            internal readonly Renderer Surface;
            internal readonly bool Display;
            internal readonly Bounds Local;

            internal Panel(Store owner,Renderer surface,bool display,Bounds local)
            {
                Owner=owner;
                Surface=surface;
                Display=display;
                Local=local;
            }
        }

        readonly List<Panel> panels=new();

        internal static void Attach(Store owner,BoxCollider wall,Renderer surface,bool display=false)
        {
            if (!wall.TryGetComponent<GlassPane>(out var glass))
                glass=wall.gameObject.AddComponent<GlassPane>();
            glass.panels.Add(new Panel(owner,surface,display,display ? default : Aperture(wall,surface)));
        }

        static Bounds Aperture(BoxCollider wall,Renderer surface)
        {
            // Read transform data before the first physics sync, then follow any district rebasing.
            var bounds=surface.localBounds;
            var matrix=wall.transform.worldToLocalMatrix*surface.transform.localToWorldMatrix;
            var local=new Bounds(matrix.MultiplyPoint3x4(bounds.center),Vector3.zero);
            for (int i=0;i<8;i++)
            {
                var sign=new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                local.Encapsulate(matrix.MultiplyPoint3x4(bounds.center+Vector3.Scale(sign,bounds.extents)));
            }
            var size=local.size;
            int axis=wall.size.x<wall.size.z ? 0 : 2;
            var center=local.center;
            center[axis]=wall.center[axis];
            size[axis]=wall.size[axis];
            return new Bounds(center,size+Vector3.one*.004f);
        }

        internal static bool Passes(RaycastHit hit,out Panel pane)
        {
            int index=0;
            return Next(hit,ref index,out pane);
        }

        // A lift car and its shaft can share one collision wall. Sight only
        // needs the first aperture, but a shot can cross both sheets of glass.
        internal static bool Next(RaycastHit hit,ref int index,out Panel pane)
        {
            if (hit.collider.TryGetComponent<GlassPane>(out var glass))
            {
                var point=glass.transform.InverseTransformPoint(hit.point);
                while (index<glass.panels.Count)
                {
                    var panel=glass.panels[index++];
                    if (!panel.Display && !panel.Local.Contains(point)) continue;
                    pane=panel;
                    return true;
                }
            }
            pane=default;
            return false;
        }
    }
}
