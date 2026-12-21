using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    public enum InventoryCommand { None, Close, Rotate, Drop, Transfer, Discard, Confirm }

    public static class InventoryInput
    {
        internal static InventoryCommand Read(Keyboard key, Mouse mouse, bool confirming) =>
            Resolve(confirming, key.escapeKey.wasPressedThisFrame || key.tabKey.wasPressedThisFrame,
                key.qKey.wasPressedThisFrame, mouse.rightButton.wasPressedThisFrame,
                key.rKey.wasPressedThisFrame, key.gKey.wasPressedThisFrame, key.eKey.wasPressedThisFrame);

        public static InventoryCommand Resolve(bool confirming, bool close=false, bool discard=false,
            bool rightClick=false, bool rotate=false, bool drop=false, bool transfer=false)
        {
            if (close) return InventoryCommand.Close;
            if (confirming) return discard ? InventoryCommand.Confirm : InventoryCommand.None;
            if (rotate) return InventoryCommand.Rotate;
            if (drop) return InventoryCommand.Drop;
            if (transfer) return InventoryCommand.Transfer;
            if (discard || rightClick) return InventoryCommand.Discard;
            return InventoryCommand.None;
        }
    }
}
