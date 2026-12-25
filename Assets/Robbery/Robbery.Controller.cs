using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        // Only slow deliberate right-stick input. The shot and hit tests are unchanged.
        internal float StickFriction(Ray ray)
        {
            float friction=1;
            void Consider(Collider body)
            {
                if(!body || !body.enabled || !body.gameObject.activeInHierarchy)return;
                var center=body.bounds.center;
                var offset=center-ray.origin;
                float depth=Vector3.Dot(offset,ray.direction);
                if(depth<=0 || depth>32)return;
                var nearest=body.ClosestPoint(ray.GetPoint(depth));
                float radius=Mathf.Clamp(.035f*depth,.09f,.55f);
                float miss=Vector3.Cross(nearest-ray.origin,ray.direction).magnitude;
                if(miss>=radius || !MarkerSight(ray.origin,nearest))return;
                friction=Mathf.Min(friction,Mathf.SmoothStep(.72f,1,miss/radius));
            }
            if(Dispatch.Heat!=Crime.None)
                foreach(var officer in patrol)if(officer!=null && officer.Ready)Consider(officer.Body);
            if(GuardHostile)Consider(Security.Body);
            foreach(var w in Witnesses)if(w!=null && w.Fighting && !w.Down && !w.Gone)Consider(w.Body);
            return friction;
        }
    }

    public sealed partial class Robbery
    {
        // No events are injected. On a pad-only machine the existing desktop handlers
        // can safely query an idle device until a real keyboard or mouse takes over.
        Keyboard idleKeyboard;
        Mouse idleMouse;
        void ReleaseDevices()
        {
            Pad.Stop();
            if(idleKeyboard!=null && idleKeyboard.added)InputSystem.RemoveDevice(idleKeyboard);
            if(idleMouse!=null && idleMouse.added)InputSystem.RemoveDevice(idleMouse);
            idleKeyboard=null;
            idleMouse=null;
        }

        void CancelControllerInput()
        {
            if(!Pad.Active && menuPointer.x < -1500)menuPointer=Vector2.zero;
            if(Pad.Active && mode==ScreenMode.Map)mapFocus=-1;
            pressedButton=null;
            dragLot=-1;
            weaponDrag=0;
            dragging=-1;
            CancelJewelPress();
            stash?.CancelDrag();
            medicine?.Cancel();
            withdrawal.Cancel();
            sortTap.Cancel();
            padGrid.Reset();
            Pad.InActions=false;
            waitForInteractRelease=true;
            if(!titleScreen)
            {
                ResetBodyAction();
                ResetTie();
                StopJewelry();
                if(store)store.ReleasePile();
                elapsed=0;
            }
        }

        void ControllerWeapon()
        {
            if(Pad.Holster)weapons.Select(WeaponType.Fists);
            else if(Pad.Slot1 || Pad.Slot2)
            {
                var items=weapons.Loadout.Items;
                int index=Pad.Slot2 ? 1 : 0;
                weapons.Select(items[index].Type);
            }
        }

        Vector2 StickLook()
        {
            if(Pad.Look==Vector2.zero)return Vector2.zero;
            float friction=Pad.Assist && store && weapons.PistolInHand && !dragBody
                ? store.StickFriction(new Ray(transform.position,transform.forward)) : 1;
            return Pad.Rotation(Pad.Look,Time.deltaTime,friction);
        }
    }
}
