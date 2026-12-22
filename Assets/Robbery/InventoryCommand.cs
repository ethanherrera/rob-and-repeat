using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public enum InventoryCommand { None, Close, Cancel, Rotate, Drop, Transfer, Combine, Discard, Confirm }

    public static class InventoryInput
    {
        internal static InventoryCommand Read(Keyboard key, bool confirming) =>
            Resolve(confirming, key.tabKey.wasPressedThisFrame, key.escapeKey.wasPressedThisFrame,
                key.qKey.wasPressedThisFrame,
                key.rKey.wasPressedThisFrame, key.gKey.wasPressedThisFrame, key.eKey.wasPressedThisFrame, key.shiftKey.isPressed);

        public static InventoryCommand Resolve(bool confirming, bool close=false, bool cancel=false, bool discard=false,
            bool rotate=false, bool drop=false, bool transfer=false, bool shift=false)
        {
            if (close) return InventoryCommand.Close;
            if (cancel) return InventoryCommand.Cancel;
            if (confirming) return discard ? InventoryCommand.Confirm : InventoryCommand.None;
            if (rotate) return InventoryCommand.Rotate;
            if (drop) return InventoryCommand.Drop;
            if (transfer) return shift ? InventoryCommand.Combine : InventoryCommand.Transfer;
            if (discard) return InventoryCommand.Discard;
            return InventoryCommand.None;
        }
    }
}
