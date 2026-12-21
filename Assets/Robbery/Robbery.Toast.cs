using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        const float ToastDuration = 3f;
        const float ToastWidth = 333f;
        float toastUntil;
        string toastTitle, toastDetail;
        Texture2D toastIcon;
        bool ToastVisible => Time.unscaledTime < toastUntil;

        // Replace the current notification rather than covering more of the world.
        void ShowToast(Texture2D icon, string title, string detail)
        {
            toastIcon = icon;
            toastTitle = title;
            toastDetail = detail;
            toastUntil = Time.unscaledTime + ToastDuration;
        }

        void DrawToast(float x, float y)
        {
            if (!ToastVisible || Event.current.type != EventType.Repaint) return;
            float remaining = toastUntil - Time.unscaledTime;
            float enter = Mathf.SmoothStep(0, 1, (ToastDuration - remaining) / .18f);
            float opacity = enter * Mathf.SmoothStep(0, 1, remaining / .32f);
            var previous = GUI.color;
            GUI.color = new Color(1, 1, 1, opacity);
            y -= 10 * (1 - enter);
            Panel(x, y + 4, ToastWidth, 88, new Color(0,0,0,.22f), 9);
            Panel(x, y, ToastWidth, 88, Chip, 9);
            Panel(x, y, 5, 88, Mint, 3);
            Panel(x + 16, y + 10, 68, 68, Slate, 7);
            GUI.DrawTexture(new Rect(x + 17, y + 11, 66, 66), toastIcon, ScaleMode.ScaleToFit);
            Text(x + 99, y + 9, 226, 37, toastTitle, 29, Paper, Left, headline);
            Text(x + 100, y + 45, 222, 32, toastDetail, 21, Mint, Left, heavy);
            GUI.color = previous;
        }
    }
}
