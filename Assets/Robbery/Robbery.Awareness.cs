using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Color Orange = new Color32(255, 137, 32, 255);
        static readonly Color Ink = new Color32(32, 23, 17, 245);

        void DrawAwareness(float scale)
        {
            var vision = store.CashierVision;
            if (vision.Suspicion <= 0 && vision.AlertRemaining <= 0) return;

            var world = store.AlertAnchor;
            var pixel = view.WorldToScreenPoint(world);
            var point = new Vector2(pixel.x - Screen.width * .5f, Screen.height * .5f - pixel.y) / scale;
            // Leave a constant gap above the hair even across the store.
            point.y -= 31;
            float halfWidth = Screen.width / (2 * scale), halfHeight = Screen.height / (2 * scale);
            bool overhead = pixel.z > view.nearClipPlane &&
                Mathf.Abs(point.x) < halfWidth - 26 && Mathf.Abs(point.y) < halfHeight - 35;
            if (overhead && point.y < -halfHeight + 96 &&
                (point.x < -halfWidth + 159 || point.x > halfWidth - 362))
                overhead = false;
            bool alert = vision.Confirmed;
            Color previous = GUI.color;
            float opacity = alert ? Mathf.Clamp01(vision.AlertRemaining / .22f) : 1;
            GUI.color = new Color(1, 1, 1, opacity);

            if (!overhead)
            {
                // Behind the camera, projection mirrors left and right. Use a horizontal
                // compass bearing there, with directly behind always pointing down.
                var local = player.transform.InverseTransformDirection(world - transform.position);
                Vector2 direction = new Vector2(local.x, -local.z);
                if (local.z > 0 && pixel.z > view.nearClipPlane)
                    direction = point;
                if (direction.sqrMagnitude < .0001f) direction = Vector2.down;
                direction.Normalize();
                point = direction * 112;
                DrawBearing(point + direction * 34, direction, alert ? Orange : Paper);
            }

            string symbol = alert ? "!" : "?";
            float size = alert ? 53 + 10 * Mathf.Clamp01((vision.AlertRemaining - .82f) / .18f) : 46;
            var x = Mathf.Round(point.x) - 32;
            var y = Mathf.Round(point.y) - 36;
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                    if (i != 0 || j != 0) Text(x + i*2, y + j*2, 64, 72, symbol, (int)size, Ink);
            Text(x, y, 64, 72, symbol, (int)size, alert ? Orange : Paper);
            if (!alert)
            {
                // Clip a second copy of the glyph to fill its ink from bottom to top.
                float edge = Mathf.Lerp(54, 18, vision.Suspicion);
                GUI.BeginGroup(new Rect(x, y + edge, 64, 72 - edge));
                Text(0, -edge, 64, 72, symbol, (int)size, Orange);
                GUI.EndGroup();
            }
            GUI.color = previous;
        }

        static void DrawBearing(Vector2 tip, Vector2 direction, Color color)
        {
            var matrix = GUI.matrix;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90;
            for (int side = -1; side <= 1; side += 2)
            {
                GUI.matrix = matrix * Matrix4x4.TRS(tip, Quaternion.Euler(0,0,angle + side*52), Vector3.one);
                GUI.DrawTexture(new Rect(-3,-3,6,19), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Ink, 0, 3);
                GUI.DrawTexture(new Rect(-1.5f,-1.5f,3,16), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 1.5f);
            }
            GUI.matrix = matrix;
        }
    }
}
