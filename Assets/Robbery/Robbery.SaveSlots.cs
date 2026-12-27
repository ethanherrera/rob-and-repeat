using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        enum SlotAction { None, Overwrite, Delete, Load }
        readonly SaveManager.Slot[] slots = new SaveManager.Slot[SaveManager.SlotCount];
        Texture2D savePhoto, saveFade;
        SlotAction pendingSlotAction;
        int slotIndex;
        bool loadingSlots, slotError;
        string slotNotice;
        float saveNoticeUntil;

        static readonly Rect SlotBack = new(-334,235,180,58);
        static readonly Rect SlotToggle = new(133,235,201,58);
        static readonly Rect SlotCancel = new(-252,87,201,60);
        static readonly Rect SlotConfirm = new(-37,87,289,60);
        static Rect TrashArea(int i) => new(266,-154+i*119,68,106);
        Rect SlotArea(int i) => new(-334,-154+i*119,CanDelete(i) ? 591 : 668,106);
        bool CanDelete(int i) => !loadingSlots && slots[i].Data != null;

        void OpenSaveSlots()
        {
            pendingSlotAction = SlotAction.None;
            slotIndex = 0;
            loadingSlots = false;
            saveNoticeUntil = 0;
            RefreshSlots();
        }

        void RefreshSlots()
        {
            for (int i=0;i<slots.Length;i++) slots[i] = GameSession.Saves.Inspect(i+1);
        }

        void SlotFeedback(string message,bool error=false)
        {
            slotNotice = message;
            slotError = error;
            saveNoticeUntil = Time.unscaledTime + ToastDuration;
        }

        void ActivateSlot(int index,bool delete)
        {
            slotIndex = index;
            var shown = slots[index];
            if (shown.Unavailable) { SlotFeedback("Save unavailable",true); return; }
            if (shown.Data == null)
            {
                if (!loadingSlots && !delete) CommitSlot();
                return;
            }
            saveNoticeUntil = 0;
            pendingSlotAction = delete ? SlotAction.Delete : loadingSlots ? SlotAction.Load : SlotAction.Overwrite;
            if (menuClick) menuClick.Play();
        }

        void CommitSlot()
        {
            var saves = GameSession.Saves;
            var shown = slots[slotIndex];
            var action = pendingSlotAction;
            pendingSlotAction = SlotAction.None;
            if (menuClick) menuClick.Play();
            if (action == SlotAction.Load)
            {
                if (saves.TryLoad(shown,out var loaded))
                {
                    GameSession.MarketSelected=false;
                    GameSession.Reattach(loaded);
                    travel.Begin(true);
                    return;
                }
                SlotFeedback("Load failed",true);
            }
            else if (action == SlotAction.Delete)
            {
                bool removed = saves.TryDelete(shown);
                SlotFeedback(removed ? $"Slot {shown.Number:00} deleted" : "Delete failed",!removed);
            }
            else
            {
#if UNITY_EDITOR || DEBUG
                if(career.DebugTainted) { SlotFeedback("Cheats used   Load a clean save to save again",true); return; }
#endif
                DroppedItem.CaptureGarage(career);
                bool saved;
                try { saved = saves.TrySave(career,shown); }
                finally { career.garageDrops.Clear(); }
                if (saved) garage.PlaySaveSound();
                SlotFeedback(saved ? $"Game saved to slot {shown.Number:00}" : "Game save failed",!saved);
            }
            RefreshSlots();
        }

        void UpdateSaveGame(Keyboard key,Mouse mouse)
        {
            var button = mouse.leftButton;
            bool Click(Rect rect)
            {
                if (!rect.Contains(menuPointer)) return false;
                if (button.wasPressedThisFrame) pressedButton = rect;
                return button.wasReleasedThisFrame && pressedButton == rect;
            }
            bool enter=Enter(key);
            if (pendingSlotAction != SlotAction.None)
            {
                Pad.CancelNorthHold();
                if ((key.escapeKey.wasPressedThisFrame || Pad.Back) || Click(SlotCancel)) pendingSlotAction = SlotAction.None;
                else if (enter || Click(SlotConfirm)) CommitSlot();
                return;
            }
            if ((key.escapeKey.wasPressedThisFrame || Pad.Back) || Click(SlotBack)) { ResumeGarage(); return; }
            if (key.tabKey.wasPressedThisFrame || Pad.Tab!=0 || Click(SlotToggle))
            {
                Pad.CancelNorthHold();
                loadingSlots = !loadingSlots;
                saveNoticeUntil = 0;
                RefreshSlots();
                return;
            }
            int previousSlot=slotIndex;
            if ((key.upArrowKey.wasPressedThisFrame || Pad.Y<0)) slotIndex = (slotIndex+slots.Length-1)%slots.Length;
            if ((key.downArrowKey.wasPressedThisFrame || Pad.Y>0)) slotIndex = (slotIndex+1)%slots.Length;
            for (int i=0;i<slots.Length;i++)
            {
                var area = SlotArea(i);
                if (mouse.delta.ReadValue()!=Vector2.zero && (area.Contains(menuPointer) ||
                    CanDelete(i) && TrashArea(i).Contains(menuPointer))) slotIndex = i;
                if (Click(area)) { ActivateSlot(i,false); return; }
                if (CanDelete(i) && Click(TrashArea(i))) { ActivateSlot(i,true); return; }
            }
            bool canDelete=CanDelete(slotIndex);
            bool sameSlot=previousSlot==slotIndex;
            if (!canDelete || !sameSlot) Pad.CancelNorthHold();
            if (enter) ActivateSlot(slotIndex,false);
            else if (canDelete && (key.deleteKey.wasPressedThisFrame || sameSlot && Pad.PollDeleteHold()))
                ActivateSlot(slotIndex,true);
        }

        static DateTime LocalSaveTime(GameSaveData data) =>
            DateTime.ParseExact(data.savedUtc,"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind).ToLocalTime();

        // Resolve once when the dialog opens. An older slot can be the active
        // branch even if the same career has a newer save elsewhere.
        internal static string SaveReminder(GameSaveData career,SaveManager saves,DateTime utcNow)
        {
            if (string.IsNullOrEmpty(career.savedUtc)) return "You haven’t saved this game yet.";
            for (int i=1;i<=SaveManager.SlotCount;i++)
            {
                var slot=saves.Inspect(i).Data;
                if (slot?.careerId!=career.careerId || slot.savedUtc!=career.savedUtc) continue;
                var local=LocalSaveTime(slot);
                int minutes=(int)(utcNow-local.ToUniversalTime()).TotalMinutes;
                string when=minutes switch
                {
                    0 => "just now",
                    1 => "1 minute ago",
                    >1 and <60 => minutes+" minutes ago",
                    _ => null
                };
                string stamp=local.ToString("MMM d, yyyy 'at' h:mm tt",CultureInfo.InvariantCulture);
                return when==null ? "Last saved "+stamp : $"Last saved {when} ({local.ToString("h:mm tt",CultureInfo.InvariantCulture)})";
            }
            return "Your last save is no longer available.";
        }

        void SlotSummary(SaveManager.Slot slot,float x,float y)
        {
            var data = slot.Data;
            string stamp = LocalSaveTime(data).ToString("MMM d, yyyy  ·  h:mm tt",CultureInfo.InvariantCulture);
            Text(x,y,371,36,stamp,23,Paper,Left,heavy);
            Text(x,y+36,170,30,"On person  "+Money(data.inventory.pack.Value),18,Mint,Left);
            Text(x+175,y+36,175,30,"Stash  "+Money(data.inventory.stash.Value),18,Mint,Left);
            if (slot.Backup) Text(x+268,y,94,36,"BACKUP",15,Coral,Right,heavy);
        }

        void DrawSlotRow(int i)
        {
            var slot = slots[i];
            var area = SlotArea(i);
            float y = area.y;
            bool selected = slotIndex==i && pendingSlotAction==SlotAction.None;
            bool empty = slot.Data==null;
            Panel(area.x,y,area.width,106,selected ? Yellow : Slate,8);
            Panel(area.x+2,y+2,area.width-4,102,empty ? Chip : new Color32(34,53,54,255),6);
            Text(-334,y,90,104,slot.Number.ToString("00"),46,empty ? Muted : Yellow,TextAnchor.MiddleCenter,headline);
            Panel(-245,y+25,1,56,Slate);
            if (empty)
            {
                Text(-222,y,355,106,slot.Unavailable ? "Save unavailable" : "Empty slot",24,slot.Unavailable ? Coral : Paper,Left,heavy);
                if (!loadingSlots && !slot.Unavailable)
                {
                    Panel(169,y+29,145,48,Yellow,6);
                    Text(169,y+29,145,48,"+  New save",19,Dark,TextAnchor.MiddleCenter,heavy);
                }
                return;
            }
            SlotSummary(slot,-222,y+20);
            Text(area.xMax-124,y,104,106,loadingSlots ? "Load" : "Overwrite",18,Yellow,Right,heavy);
            if (!CanDelete(i)) return;
            var trash = TrashArea(i);
            Panel(trash.x,y,trash.width,106,trash.Contains(menuPointer) ? new Color32(91,52,46,255) : Slate,7);
            Panel(291,y+45,18,21,Coral,3);
            Panel(294,y+45,12,18,Slate);
            Panel(287,y+40,26,3,Coral,1);
            Panel(295,y+36,10,4,Coral,1);
            for (int x=297;x<=302;x+=5) Panel(x,y+48,2,11,Coral,1);
        }

        void DrawSaveGame()
        {
            if (!savePhoto) savePhoto = Resources.Load<Texture2D>("JobUI/RoyaleDesk");
            if (!saveFade) saveFade = Resources.Load<Texture2D>("JobUI/TravelFade");
            Card(-370,-322,740,644);
            GUI.DrawTextureWithTexCoords(new Rect(-135,-322,505,168),savePhoto,new Rect(0,.17f,1,.59f));
            GUI.DrawTexture(new Rect(-135,-322,505,168),saveFade,ScaleMode.StretchToFill,true,0,Tint(Dark),0,0);
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(49,-322,0),Quaternion.Euler(0,0,90),Vector3.one);
            GUI.DrawTexture(new Rect(0,0,168,184),saveFade,ScaleMode.StretchToFill,true,0,Tint(Dark),0,0);
            GUI.matrix = matrix;
            Panel(-334,-292,99,34,Yellow,4);
            Text(-334,-292,99,34,"GARAGE",17,Dark,TextAnchor.MiddleCenter,heavy);
            Text(-334,-258,390,91,loadingSlots ? "LOAD GAME" : "SAVE GAME",69,Paper,Left,headline);
            for (int i=0;i<slots.Length;i++) DrawSlotRow(i);
            Panel(-334,213,668,1,Slate);
            controls.Button(SlotBack,"ESC","Cancel",Slate,SlotBack.Contains(menuPointer),center:true);
            controls.Button(SlotToggle,Pad.Active?"LB/RB":"TAB",loadingSlots ? "Save game" : "Load game",Slate,SlotToggle.Contains(menuPointer),center:true);
            if(Pad.Active && CanDelete(slotIndex) && Time.unscaledTime>=saveNoticeUntil)Hint(-119,265,"NORTH","Hold to delete",false,17);
            if (Time.unscaledTime < saveNoticeUntil)
                Text(-152,235,282,58,slotNotice,19,slotError ? Coral : Mint,TextAnchor.MiddleCenter,heavy);
            if (pendingSlotAction != SlotAction.None) DrawSlotConfirmation();
        }

        void DrawSlotConfirmation()
        {
            bool delete = pendingSlotAction == SlotAction.Delete;
            bool load = pendingSlotAction == SlotAction.Load;
            string verb = delete ? "Delete" : load ? "Load" : "Overwrite";
            var accent = delete ? Coral : Yellow;
            Panel(-Screen.width/UiScale,-Screen.height/UiScale,2*Screen.width/UiScale,2*Screen.height/UiScale,new Color(.02f,.06f,.07f,.86f));
            Card(-286,-181,572,362);
            Panel(-252,-147,74,8,accent);
            Text(-252,-129,504,70,$"{verb.ToUpperInvariant()} SLOT {slotIndex+1:00}?",55,Paper,Left,headline);
            Panel(-252,-49,504,88,Slate,7);
            SlotSummary(slots[slotIndex],-232,-38);
            string warning = delete ? "This permanently deletes this save and its backup." :
                load ? "Loading will discard your unsaved progress." : "This replaces the save in this slot.";
            Text(-252,43,504,38,warning,20,Paper,Left);
            controls.Button(SlotCancel,"ESC","Cancel",Slate,SlotCancel.Contains(menuPointer),center:true);
            controls.Button(SlotConfirm,"ENTER",delete ? "Delete save" : verb,accent,SlotConfirm.Contains(menuPointer),light:true,center:true);
        }
    }
}
