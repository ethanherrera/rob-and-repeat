using UnityEngine;

namespace RobAndRepeat
{
    internal sealed class MenuBackdrop
    {
        // Capture once per pause. Downsampling avoids a full-resolution blur on every frame.
        RenderTexture backdrop;
        internal bool Capturing { get; private set; }
        internal bool Ready => backdrop;
        int generation;
        internal System.Collections.IEnumerator Capture()
        {
            int request = ++generation;
            Capturing=true;
            yield return new WaitForEndOfFrame();
            if (request != generation) yield break;
            Capturing=false;
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGBA32,true);
            frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
            frame.Apply(true,true);
            backdrop=RenderTexture.GetTemporary(Mathf.Max(1,Screen.width/14),Mathf.Max(1,Screen.height/14),0);
            backdrop.filterMode=FilterMode.Bilinear;
            Graphics.Blit(frame,backdrop);
            Object.Destroy(frame);
        }

        internal void Release()
        {
            generation++;
            Capturing=false;
            if (backdrop) RenderTexture.ReleaseTemporary(backdrop);
            backdrop=null;
        }

        internal void Draw(float w,float h)
        {
            if (backdrop) GUI.DrawTexture(new Rect(-w,-h,2*w,2*h),backdrop,ScaleMode.StretchToFill,false);
            Robbery.Panel(-w,-h,2*w,2*h,new Color(.025f,.075f,.08f,.92f));
        }
    }
}
