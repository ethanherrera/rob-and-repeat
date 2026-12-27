using UnityEngine;
using UnityEngine.InputSystem;
using static RobAndRepeat.Robbery;

namespace RobAndRepeat
{
    // Only a preview is held. Ownership changes exclusively through InventoryActions.
    internal sealed class ControllerGrid
    {
        internal Backpack Target,Source;
        internal Vector2Int Cell;
        internal int Index=-1,Weapon;
        internal bool Rotated;
        internal bool Held=>Source!=null;
        internal int At
        {
            get
            {
                if(Target!=null && Weapon==0)
                    for(int i=0;i<Target.Count;i++)if(Target[i].Contains(Cell))return i;
                return -1;
            }
        }
        internal void Reset()
        {
            Target=Source=null;
            Index=-1;
            Cell=default;
            Rotated=false;
            Weapon=0;
            Pad.InActions=false;
        }
        internal void Focus(Backpack grid,int index)
        {
            Target=grid;
            Cell=index>=0 && index<grid.Count?grid[index].position:default;
        }
        void CrossTo(Backpack grid,bool right)
        {
            Target=grid;
            Cell.x=right?0:grid.Width-1;
            Cell.y=Mathf.Clamp(Cell.y,0,grid.Height-1);
        }

        internal void Navigate(Backpack pack,Backpack pockets,Backpack other,int weaponDrag)
        {
            if(Target==null)Focus(pack,0);
            if(Pad.Tab!=0 && weaponDrag==0)
            {
                if(Weapon!=0) { if(Pad.Right)Weapon=0; return; }
                if(Pad.Left && Target==pack && !Held && other==null){Weapon=1;return;}
                if(Pad.Left && Target!=pack)CrossTo(Target==pockets?pack:pockets,false);
                if(Pad.Right && Target!=other)CrossTo(Target==pack?pockets:other??pockets,true);
            }
            else if(Weapon!=0)
            {
                Weapon=Mathf.Clamp(Weapon+Pad.Y,1,2);
                if(Pad.X>0 && weaponDrag==0)Weapon=0;
                return;
            }
            else
            {
                var area=Selection;
                if(Pad.X<0 && area.xMin==0 && Target!=pack)
                    CrossTo(Target==other && Cell.y<pockets.Height?pockets:pack,false);
                else if(Pad.X>0 && area.xMax==Target.Width && Target!=other &&
                    (other!=null || Target==pack))
                    CrossTo(Target==pack && (other==null || Cell.y<pockets.Height)?pockets:other,true);
                else if(other==null && Target==pack && !Held && Pad.X<0 && area.xMin==0)
                    Weapon=Cell.y<Target.Height/2 ? 1 : 2;
                else Cell=Step(Target,Cell,Pad.X,Pad.Y,Held);
            }
            if(Target.DisplaySlots>0 && Cell.y*Target.Width+Cell.x>=Target.DisplaySlots)
                Cell.x=(Target.DisplaySlots-1)%Target.Width;
        }
        internal RectInt Selection=>At>=0 && !Held?Target[At]:new RectInt(Cell,Vector2Int.one);

        internal static RectInt AreaAt(Backpack grid,Vector2Int cell,bool carrying)
        {
            if(!carrying)
                for(int i=0;i<grid.Count;i++)
                    if(grid[i].Contains(cell))return grid[i];
            return new RectInt(cell,Vector2Int.one);
        }

        // Keep the entry row or column when crossing a large item. At an edge
        // stay put instead of walking the cursor around inside the same object.
        internal static Vector2Int Step(Backpack grid,Vector2Int cell,int dx,int dy,bool carrying)
        {
            cell.x=Mathf.Clamp(cell.x,0,grid.Width-1);
            cell.y=Mathf.Clamp(cell.y,0,grid.Height-1);
            if(dx==0 && dy==0)return cell;
            var r=AreaAt(grid,cell,carrying);
            int x=dx<0?r.xMin-1:dx>0?r.xMax:cell.x;
            int y=dy<0?r.yMin-1:dy>0?r.yMax:cell.y;
            if(x<0 || x>=grid.Width || y<0 || y>=grid.Height ||
                grid.DisplaySlots>0 && y*grid.Width+x>=grid.DisplaySlots)return cell;
            return new Vector2Int(x,y);
        }
        internal void Pick()
        {
            Index=At;
            if(Index<0 || Target.Delivery!=null){Index=-1;return;}
            Source=Target;
            Cell=Source[Index].position;
            Rotated=false;
        }
        internal void Release(){ Source=null;Index=-1;Rotated=false; }
        internal bool Place(InventoryActions actions)
        {
            int at=At;
            bool deposit=Source.IsLoot(Index) && Target.IsBag(at);
            var cell=at>=0 && Target.CanMergeAt(Source.ItemAt(Index),Target[at].position)?Target[at].position:Cell;
            bool success=deposit?actions.DepositAt(Source,Index,Target,at):actions.Place(Source,Index,Target,cell,Rotated);
            if(success)Release();
            return success;
        }

        internal static void Outline(Rect r)
        {
            Panel(r.x+1,r.y+1,r.width-2,3,Yellow);
            Panel(r.x+1,r.yMax-4,r.width-2,3,Yellow);
            Panel(r.x+1,r.y+1,3,r.height-2,Yellow);
            Panel(r.xMax-4,r.y+1,3,r.height-2,Yellow);
        }
    }

    internal sealed partial class StashScreen
    {
        internal Backpack Second=>inventory.stash;
        internal bool CanStashAll=>!Searching;
        internal bool Confirming {get=>confirming;set=>confirming=value;}
        internal void Focus(ControllerGrid grid,ref Vector2 cursor)
        {
            var area=grid.Selection;
            if(grid.Target.Height>VisibleRows)scroll.Reveal(area);
            pointer=cursor=VisibleSlot(grid.Target,area).center;
            source=grid.Source??grid.Target;
            selected=grid.Held?grid.Index:grid.At;
            held=dragging=grid.Held;
            rotated=grid.Rotated;
            grab=new Vector2(.5f,.5f);
        }
        internal void QuickPad(bool all)
        {
            // Leave the cursor on the source cell even when the panel empties.
            if(all)Activate(AllButton);
            else Quick();
        }
        internal void PadRemove(bool physical)=>Remove(physical);
        internal void PadNotice(string value)=>Changed(value);
    }

    public sealed partial class Robbery
    {
        readonly ControllerGrid padGrid=new();
        void ControllerInventory(Keyboard key,Mouse mouse)
        {
            var grid=padGrid;
            bool dual=mode==ScreenMode.Stash;
            var second=dual?stash.Second:null;
            var repeat=dual?stash.withdrawal:withdrawal;
            if(grid.Target==null)grid.Focus(second!=null && (second.IsPocket || bag.Count==0)?second:bag,0);
            bool confirming=dual?stash.Confirming:pendingDiscard>=0;
            if(confirming)
            {
                if(Pad.Confirm)
                {
                    if(dual)stash.PadRemove(false);
                    else inventoryActions.Discard(SelectedGrid,pendingDiscard);
                }
                if(Pad.Confirm || Pad.Back)
                {
                    if(dual)stash.Confirming=false;
                    pendingDiscard=-1;
                    Pad.InActions=false;
                }
                return;
            }
            if(Pad.Back)
            {
                medicine.Cancel();
                if(Pad.InActions){repeat.Cancel();Pad.InActions=false;return;}
                if(grid.Held || weaponDrag!=0)
                {
                    grid.Release();
                    dragging=-1;
                    weaponDrag=0;
                    stash.CancelDrag();
                    return;
                }
                if(dual)stash.Close();else SetMode(ScreenMode.Playing);
                return;
            }
            if(!Pad.InActions)grid.Navigate(bag,pockets,second,weaponDrag);
            if(grid.Weapon>0)
            {
                menuPointer=WeaponRect(grid.Weapon).center;
                if(Pad.Square && weaponDrag==0 && OverPistol && ammo.Equipped!=null)
                    ChangeMagazine(-1);
                else if(Pad.Confirm)
                {
                    if(weaponDrag==0)weaponDrag=grid.Weapon;
                    else FinishWeaponSwap(grid.Weapon);
                }
                return;
            }
            var target=grid.Target;
            if(!dual)FocusInventory(grid.Source??target);
            int index=grid.At;
            var item=index>=0?target.ItemAt(index):null;
            void Notice(string msg)
            {
                if(dual)stash.PadNotice(msg);else InventoryNotice(msg);
            }
            if(dual)stash.Focus(grid,ref menuPointer);
            else
            {
                menuPointer=PackSlot(target,new RectInt(grid.Cell,Vector2Int.one)).center+Vector2.right*BackpackOffset;
                if(index>=0)selectedItem=index;
            }
            if(Pad.InActions)
            {
                if(item==null || Pad.Actions){medicine.Cancel();repeat.Cancel();Pad.InActions=false;return;}
                if(Pad.Triangle && item.CanWithdrawAll)
                {
                    repeat.Cancel();
                    inventoryActions.WithdrawAll(target,index,Notice);
                    return;
                }
                if(repeat.Repeat(target,index,inventoryActions,Notice))return;
                if(item.IsMedicine && !target.IsPocket && medicine.Tick(target,index,InventoryCommand.None,key,mouse,false))return;
                if(Pad.Discard)
                {
                    if(dual)stash.Confirming=true;else pendingDiscard=index;
                }
                else if(Pad.Right)
                {
                    if(dual)stash.PadRemove(true);else DropItem(index);
                    Pad.InActions=false;
                }
                else if(Pad.Triangle && item.IsStackable)
                {
                    if(!inventoryActions.Combine(target,index,out var msg) && msg!=null)Notice(msg);
                }
                else if(Pad.Confirm && !item.IsMedicine && (item.IsJewelBag || item.Primary is not (InventoryPrimary.None or InventoryPrimary.CombineStacks)))
                {
                    if(item.IsJewelBag)InspectJewelry(target,index);
                    else if(item.Primary!=InventoryPrimary.None &&
                        !inventoryActions.Primary(target,index,out var msg,target==bag ? second??pockets : bag) && msg!=null)Notice(msg);
                    Pad.InActions=false;
                }
                if(grid.At<0 || target.ItemAt(grid.At)!=item)Pad.InActions=false;
            }
            else if(grid.Held)
            {
                if(dual && Pad.Square)
                {
                    var origin=grid.Source;
                    var cell=origin[grid.Index].position;
                    grid.Release();
                    grid.Target=origin;
                    grid.Cell=cell;
                    stash.Focus(grid,ref menuPointer);
                    stash.QuickPad(false);
                }
                else if(Pad.Triangle && grid.Source.ItemAt(grid.Index).CanRotate)grid.Rotated=!grid.Rotated;
                else if(Pad.Confirm && !grid.Place(inventoryActions))Notice("That space is blocked");
            }
            else if(Pad.Triangle && !target.IsPocket)
            {
                inventoryActions.Sort(target);
                grid.Focus(target,index);
                if(!dual)menuPointer=PackSlot(target,new RectInt(grid.Cell,Vector2Int.one)).center+Vector2.right*BackpackOffset;
            }
            else if(dual && Pad.Stab && stash.CanStashAll)stash.QuickPad(true);
            else if(item!=null && target.Delivery==null)
            {
                if(Pad.Actions){Pad.InActions=true;Pad.RestartHold();}
                else if(Pad.Confirm)grid.Pick();
                else if(dual && Pad.Square)stash.QuickPad(false);
                else if(!dual && Pad.Square && item.IsMagazine && PistolKey!=0)ChangeMagazine(index);
                else if(!dual && Pad.Square)QuickPocket(index);
                else if(Pad.R3 && item.CanRotate &&
                        !inventoryActions.Place(target,index,target,target[index].position,true))Notice("No room to rotate");
            }
            if(dual)stash.Focus(grid,ref menuPointer);
            else
            {
                FocusInventory(grid.Source??grid.Target);
                dragging=grid.Index;
                rotated=grid.Rotated;
                grab=Vector2.one*(Cell*.5f);
            }
        }

        internal static void PadItemPanel(InteractionUI ui,Rect area,ItemInstance item,MedicineHold med,bool pocket,bool transferable,bool all,bool holding,bool hasPistol=false,bool illegalTake=false)
        {
            Panel(area.x,area.y,area.width,area.height,Chip,7);
            float y=area.y+4;
            float step=Mathf.Min(40,(area.height-8)/5);
            void Row(string key,string title,bool red=false)
            {
                ui.Button(new Rect(area.x+8,y,area.width-16,step-3),key,title,Slate,false,danger:red);
                y+=step;
            }
            if(Pad.InActions && item!=null)
            {
                if(item.IsMedicine && !pocket && med!=null)
                {
                    med.Draw(ui,new Rect(area.x+8,y,area.width-16,step-3),item,false);
                    y+=step;
                }
                else if(item.IsJewelBag)Row("OK","Open bag");
                else if(Withdrawal.OnConfirm(item))Row("OK",item.SeparateLabel+" (hold)");
                else if(item.Primary!=InventoryPrimary.None && item.Primary!=InventoryPrimary.CombineStacks)
                    Row("OK",item.PrimaryLabel,illegalTake && InventoryActions.TransfersContents(item.Primary));
                if(item.CanSeparate && (item.Primary!=InventoryPrimary.Separate || item.IsJewelBag))Row("WEST",item.SeparateLabel+" (hold)");
                if(item.CanWithdrawAll)Row("NORTH","Withdraw all");
                else if(item.IsStackable)Row("NORTH","Combine stacks");
                Row("RB","Drop",illegalTake);
                Row("LB","Hold to discard",true);
            }
            else
            {
                if(holding || item!=null)Row("OK",holding?"Place":"Pick up",illegalTake);
                if(!holding && item!=null)Row("RT","Item actions");
                if(item?.CanRotate==true)Row(holding?"NORTH":"R3","Rotate");
                if(transferable && item!=null)Row("WEST","Quick transfer",illegalTake);
                else if(!transferable && !holding && item?.IsMagazine==true && hasPistol)Row("WEST","Insert magazine");
                if(!holding && all)Row("LT","Stash all");
            }
        }
    }
}
