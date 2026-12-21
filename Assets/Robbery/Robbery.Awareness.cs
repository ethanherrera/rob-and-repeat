using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Color Orange = new Color32(255, 119, 71, 255);
        static readonly Color Ink = new Color32(32, 23, 17, 245);

        void DrawAwareness(float scale)
        {
            var vision = store.CashierVision;
            if (vision.Suspicion <= 0 && vision.AlertRemaining <= 0) return;

            var world = store.AlertAnchor;
            var pixel = view.WorldToScreenPoint(world);
            var point = new Vector2(pixel.x - Screen.width * .5f, Screen.height * .5f - pixel.y) / scale;
            // Leave a constant gap above the hair even across the store.
            point.y -= 43;
            float halfWidth = Screen.width / (2 * scale), halfHeight = Screen.height / (2 * scale);
            bool overhead = pixel.z > view.nearClipPlane &&
                Mathf.Abs(point.x) < halfWidth - 38 && Mathf.Abs(point.y) < halfHeight - 35;
            if (overhead && point.y < -halfHeight + 156 &&
                (point.x < -halfWidth + 470 || point.x > halfWidth - 390 || Mathf.Abs(point.x) < TimerHalfWidth + 38))
                overhead = false;
            if (overhead && ToastVisible && point.y < -halfHeight + 250 &&
                point.x > halfWidth - ToastWidth - 77) overhead = false;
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
                DrawBearing(point + direction * 49, direction, alert ? Orange : Paper);
            }

            int frame = alert ? 63 : Mathf.RoundToInt(Mathf.Clamp01(vision.Suspicion)*62);
            float radius = alert ? 30 + 6*Mathf.Clamp01((vision.AlertRemaining-.82f)/.18f) : 29;
            GUI.DrawTextureWithTexCoords(new Rect(point.x-radius,point.y-radius,2*radius,2*radius),
                rings,new Rect(frame%8/8f,(7-frame/8)/8f,.125f,.125f));
            Text(point.x-radius,point.y-radius-2,2*radius,2*radius,alert?"!":"?",(int)(radius*1.38f),
                alert?Orange:Yellow,TextAnchor.MiddleCenter,headline);
            GUI.color = previous;
        }

        static void DrawBearing(Vector2 tip, Vector2 direction, Color color)
        {
            var matrix = GUI.matrix;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90;
            for (int side = -1; side <= 1; side += 2)
            {
                GUI.matrix = matrix * Matrix4x4.TRS(tip, Quaternion.Euler(0,0,angle + side*52), Vector3.one);
                GUI.DrawTexture(new Rect(-3,-3,6,19), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Tint(Ink), 0, 3);
                GUI.DrawTexture(new Rect(-1.5f,-1.5f,3,16), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Tint(color), 0, 1.5f);
            }
            GUI.matrix = matrix;
        }
    }
}
