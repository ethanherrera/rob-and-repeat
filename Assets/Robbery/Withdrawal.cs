using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static RobAndRepeat.Robbery;

namespace RobAndRepeat
{
    // Both grids pause gameplay. Use real time and pin the hold to the original UUID.
    internal sealed class Withdrawal
    {
        const float Interval=.4f;
        string id;
        bool pointer, pendingTap;
        float start;
        public void Cancel() { id=null; pendingTap=false; }

        internal static bool OnConfirm(ItemInstance item)=>item.Primary==InventoryPrimary.Separate && !item.IsJewelBag;

        internal bool Repeat(Backpack bag,int index,IInventoryActions actions,Action<string> notice)
        {
            var item=bag.ItemAt(index);
            bool confirm=OnConfirm(item);
            bool pressed=confirm?Pad.Confirm:Pad.Square;
            bool held=confirm?Pad.ConfirmHeld:Pad.SquareHeld;
            if(!item.CanSeparate || !held || id!=item.uuid || pointer)Cancel();
            if(!item.CanSeparate || !held || (id==null && !pressed))return false;
            if(id!=null && Time.unscaledTime-start<Interval)return true;
            id=item.uuid;
            pointer=pendingTap=false;
            start=Time.unscaledTime;
            if(!actions.Separate(bag,index))
            {
                notice("No space in inventory");
                Cancel();
            }
            else if(!item.CanSeparate)Cancel();
            return true;
        }

        public bool Tick(Backpack bag,int index,ref InventoryCommand command,Keyboard key,Mouse mouse,
            bool overButton,IInventoryActions actions,Action<string> notice)
        {
            if (id!=null && command==InventoryCommand.Cancel)
            {
                Cancel();
                return true;
            }
            var item=index>=0 && index<bag.Count ? bag.ItemAt(index) : null;
            if (item?.CanSeparate!=true || command is not (InventoryCommand.None or InventoryCommand.Transfer))
            {
                Cancel();
                return false;
            }
            float now=Time.unscaledTime;
            bool click=mouse.leftButton.wasPressedThisFrame;
            if (id!=null && (id!=item.uuid || (pointer && !overButton) || (!pointer && click))) Cancel();
            bool starting=id==null;
            if (starting)
            {
                pointer=click && overButton;
                if (!pointer && command!=InventoryCommand.Transfer) return false;
                id=item.uuid;
                start=now;
                // A primary tap and a repeated split must never fire on the same press.
                pendingTap=pointer || item.Primary!=InventoryPrimary.Separate;
            }
            var button=pointer ? mouse.leftButton : key.eKey;
            bool released=!button.isPressed && (!starting || pendingTap);
            if (released && (!pendingTap || !button.wasReleasedThisFrame))
            {
                Cancel();
                return true;
            }
            if (!pointer && pendingTap && released && now-start<Interval)
            {
                Cancel();
                command=InventoryCommand.Transfer;
                return false; // Dispatch through the same action as the load button.
            }
            if (!released && now-start<Interval && (pendingTap || !starting)) return true;
            pendingTap=false;
            start=now;
            if (!actions.Separate(bag,index))
            {
                notice("No space in inventory");
                Cancel();
            }
            else if (released || !item.CanSeparate) Cancel();
            return true;
        }

        public void Draw(ItemInstance item,Rect rect)
        {
            if (id==null || item.uuid!=id || Event.current.type!=EventType.Repaint) return;
            float progress=Mathf.Clamp01((Time.unscaledTime-start)/Interval);
            var old=GUI.matrix;
            var origin=old*Matrix4x4.Translate(rect.center);
            GUI.matrix=origin;
            Panel(-25,-25,50,50,Chip,25);
            Panel(-21,-21,42,42,Slate,21);
            Panel(-16,-16,32,32,Chip,16);
            for (int i=0;i<Mathf.RoundToInt(progress*60);i++)
            {
                GUI.matrix=origin*Matrix4x4.Rotate(Quaternion.Euler(0,0,i*6));
                Panel(-1.5f,-21,3,5,Yellow);
            }
            GUI.matrix=old;
        }
    }
}
