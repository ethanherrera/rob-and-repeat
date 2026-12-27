namespace RobAndRepeat
{
    // Reuse the illustrated guide's subjects, pictures and page order.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class ControllerGuide
    {
        internal static readonly (string,string)[] PadWorld={
            ("Left stick","Move"),("Right stick","Look"),("L3","Sprint while moving forward"),("CROUCH","Crouch"),
            ("JUMP","Jump"),("E","Interact, hold to collect or restrain"),("F","Threaten, steal or smash glass"),
            ("G","Knock out, hold to drag"),("RT","Fire or swing"),("LT","Knife stab"),
            ("WEST","Reload away from interactions"),("TAB","Open backpack"),
            ("← / →","Equip weapon 1 or 2"),("3","Switch to fists"),("PAUSE","Pause")
        };
        internal static readonly (string,string)[] PadBag={
            ("TAB","Backpack"),("D-pad","Move selection"),("OK","Pick up or place"),("NORTH","Sort panel, rotate while carrying"),
            ("WEST","Quick transfer"),("LB/RB","Switch panels"),("Right stick","Scroll stash"),("LT","Stash all"),
            ("RT","Open item actions"),("OK","Use, open, withdraw or hold for meds"),
            ("WEST","Split in actions"),("NORTH","Combine in actions"),("RB","Drop in actions"),("LB","Hold to discard in actions")
        };

        static GuidePages.Page Page(int index,string note,params (string,string)[] rows)
        {
            var original=GuidePages.Controls[index];
            return new GuidePages.Page(original.Name,original.Title,original.Image,note,rows);
        }
        internal static readonly GuidePages.Page[] Pages={
            Page(0,"Set look sensitivity, inversion and hold preferences in Controller settings.",
                ("Left stick","Move. Push partway to walk slowly."),("Right stick","Look around and aim."),
                ("L3","Sprint while moving forward."),("CROUCH","Crouch or stand up when there’s room."),
                ("JUMP","Jump."),("PAUSE","Pause and open the menu.")),
            Page(1,"The HUD shows which weapon is in each slot. With empty hands you can’t attack.",
                ("← / →","Equip a specific weapon."),
                ("3","Switch to fists."),
                ("RT","Swing the knife or fire the pistol. Hold for repeated shots."),("WEST","Reload a spare magazine when there’s no interaction."),
                ("LT","Stab with the knife.")),
            Page(2,"Red actions are illegal. Grey actions are unavailable.",
                ("E","Open doors, registers or safes. Pick up an item or talk."),
                ("E","Hold to collect cash or jewelry. Release to stop."),
                ("F","Pickpocket from behind or search someone on the ground."),
                ("F","Threaten, smash glass or disable a sensor panel."),
                ("E","Hold to restrain someone with a zip tie."),("G","Knock out from behind. Hold to drag a body.")),
            Page(3,"Pockets keep items after a loss. Bags and job items stay out.",
                ("TAB","Open your backpack."),("D-pad","Move left from the backpack to reach weapons."),
                ("OK","Pick up and place items. Select one weapon, then the other to swap."),("NORTH","Sort this panel or rotate while carrying. Click the right stick to rotate in place."),
                ("LB/RB","Switch between weapons, backpack and pockets."),
                ("ESC","Cancel or close.")),
            Page(4,"Inspect the highlighted area.",
                ("Backpack","The left grid travels with you. Large items use more than one cell."),
                ("Stash","The right grid stays home. Scroll with the right stick. Stashed items survive a failed job."),
                ("Selection","The yellow border shows the selected cell."),
                ("Actions","Open item actions to use, split or combine the selected item."),
                ("Transfer","Quick transfer moves what fits. Stash all leaves your pockets alone."),
                ("Help","Open this guide from either grid. Back cancels a move before closing.")),
            Page(5,"Open the green chest in the garage. Left travels with you. Right stays home.",
                ("WEST","Quick transfer. Selection stays on the same side."),("LB/RB","Choose a panel while carrying an item."),
                ("OK","Pick up or place an item."),("LT","Stash everything that fits."),
                ("Right stick","Scroll the stash."),("ESC","Cancel or close.")),
            Page(6,"Inside jewelry bags, click the left or right stick to switch bags. Use the triggers to change pages.",
                ("RT","Show item actions."),("OK","Open a bag or deposit. Hold to repeat withdrawals or use one dose."),
                ("WEST","Separate one or split cash. Hold to repeat."),("NORTH","Withdraw all from a bag or magazine, or combine stacks."),
                ("RB","Drop it on the floor."),("LB","Hold to request permanent discard. Confirm separately.")),
            Page(7,"A spare magazine needs rounds before you reload.",
                ("TAB","Open your backpack."),("OK","Place loose rounds onto a magazine with room."),
                ("RT","Alternatively, open actions on the rounds."),("OK","Move rounds to an available magazine."),
                ("WEST","Insert a spare or remove the magazine from the pistol. Reload in the world.")),
            Page(8,"A miss breaks a pick. Leave a puzzle and come back to finish it.",
                ("E","Begin picking a lock or inspect the relay or vault."),
                ("OK","Set a pin as the marker crosses yellow."),("← / →","Turn until green or select the next digit."),
                ("↑ / ↓","Choose a relay wire."),("OK","Confirm the pin, digit, wire cut or vault wheel."),("ESC","Leave the puzzle.")),
            Page(9,GuidePages.Controls[9].Note,
                ("E","Check the briefing at the orange garage door."),("OK","Leave for San Rosario or return from results."),
                ("MAP","Find shops and your exit. Move with the left stick or cycle landmarks with the D-pad."),
                ("OK","Set a waypoint."),("NORTH","Clear the waypoint to stop route tips."),
                ("PAUSE","Open the pause menu to abandon a robbery.")),
            Page(10,"Purchases use the stash. The fence only sells items you put in the offer.",
                ("LT/RT","Switch sites."),("LB/RB","Switch tabs or categories."),("← / →","Choose a variant."),
                ("OK","Buy, trade or move one piece on Fence."),("WEST","Move the whole stack on Fence."),
                ("NORTH","Review your sale. Confirm to finish.")),
            Page(11,"The garage typewriter is your save point. Returning home doesn’t save automatically.",
                ("E","Use the typewriter."),("LB/RB","Switch between save and load."),
                ("↑ / ↓","Choose a slot."),("OK","Select or confirm an overwrite."),
                ("NORTH","Hold to request deletion. Check the confirmation carefully."),("ESC","Cancel or leave."))
        };

        internal static string Picture(string source,bool sony)=>source switch
        {
            "Guide/Pack"=>sony?"Guide/PlayStationPack":"Guide/XboxPack",
            "Guide/stash"=>sony?"Guide/PlayStationStash":"Guide/XboxStash",
            "Guide/Offer"=>"Guide/CaseArmed",
            "Guide/Confirm"=>"Guide/exit",
            _=>source
        };
        // These early gameplay shots include the desktop HUD at their edges.
        internal static bool CropHud(string source)=>source is "Guide/812sales" or "Guide/812till" or
            "Guide/hall" or "Guide/Return" or "Guide/SalesCam" or "Guide/sales" or "Guide/Chest" or "Guide/BananaWorld";

        internal static string Article(string key,string detail)=>key switch
        {
            "Know the lock"=>"Set the pin when the marker crosses yellow. For a sweet spot, turn left or right until the dial goes green.",
            "Memory locks"=>"Watch the four digits. Select each number in order and confirm it.",
            "When a bag fills up"=>"Loose cash stacks up to $200. Choose Withdraw in the duffle’s item actions.",
            "An estimate, not cash"=>"Hold Interact to collect jewelry. Each piece takes one slot.",
            "Sell from the stash"=>"Move one item or a stack into the offer and review the sale. The rate changes after each job.",
            "Protect your haul"=>"Quick transfer valuables into the stash. Robme also takes payment from stashed bags.",
            _=>detail
        };
    }
}
