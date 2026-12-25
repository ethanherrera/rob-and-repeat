using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        internal const int MaxHealth = 200;
        const int Quarter = MaxHealth/4;
        AudioSource playerImpact, playerPain, heartbeat;

        void SyncHeartbeat()
        {
            if (!heartbeat && Health>0 && (Health<=Quarter || stamina.Boosted))
                heartbeat=SpatialSound.Attach(gameObject,Cue.PlayerHeartbeat);
            if (!heartbeat) return;
            if (mode==ScreenMode.Results || Health==0 || (Health>Quarter && !stamina.Boosted)) heartbeat.Stop();
            else if (!hasFocus || mode!=ScreenMode.Playing) heartbeat.Pause();
            else
            {
                heartbeat.UnPause();
                if (!heartbeat.isPlaying) heartbeat.Play();
            }
        }

        void StopHealthAudio()
        {
            if (playerImpact) playerImpact.Stop();
            if (playerPain) playerPain.Stop();
            if (heartbeat) heartbeat.Stop();
        }

        int health=MaxHealth;
        public int Health
        {
            get => health;
            private set
            {
                health=value;
                if (garage && career!=null) career.Health=value;
            }
        }
        float lastHit = float.NegativeInfinity;
        float previousFill = 1, previousTrail = 1;
        Vector3 hitSource;
        Texture2D damageEdges, damageArc;

        float HealthFill => Mathf.Lerp(previousFill, Health/(float)MaxHealth, (Time.time-lastHit)/.16f);
        float HealthTrail => Mathf.Lerp(previousTrail, Health/(float)MaxHealth, (Time.time-lastHit-.35f)/.6f);

        public void TakeDamage(int amount, Vector3 source)
        {
#if UNITY_EDITOR || DEBUG
            if(debug.God) return;
#endif
            if (!store || mode!=ScreenMode.Playing || travel.Loading || changingScene || amount<=0 || Health==0) return;
            previousFill=HealthFill;
            previousTrail=HealthTrail;
            lastHit=Time.time;
            hitSource=source;
            int before=Health;
            Health=Mathf.Max(0,Health-amount);
            if(Tracking?.current is {} raid)
            {
                raid.damage+=before-Health;
                Tracking.Record("damage",before-Health);
            }
            if (Health==0) { EndJob(JobOutcome.Died); return; }

            if (!playerImpact) playerImpact=SpatialSound.Attach(gameObject,Cue.PlayerImpact);
            playerImpact.Play();
            // Count completed quarters of damage. A heavy hit triggers only one vocal.
            if ((MaxHealth-before)/Quarter < (MaxHealth-Health)/Quarter)
            {
                if (!playerPain) playerPain=SpatialSound.Attach(gameObject,Cue.PlayerPain);
                playerPain.Play();
            }
            SyncHeartbeat();
        }

        void DrawVitals(float halfW,float halfH)
        {
            float age=Time.time-lastHit;
            float pulse=Health<=Quarter ? .5f+.5f*Mathf.Cos(Time.time*5f) : 0;
            float flash=Mathf.Clamp01(1-age/.51f);
            float opacity=Mathf.Max(flash,Health<=Quarter ? .16f+.19f*pulse : 0);
            if (opacity>0)
            {
                if (!damageEdges) damageEdges=DamageTexture(false);
                GUI.DrawTexture(new Rect(-halfW,-halfH,2*halfW,2*halfH),damageEdges,
                    ScaleMode.StretchToFill,true,0,new Color(1,1,1,opacity),0,0);
            }
            if (age<.85f)
            {
                if (!damageArc) damageArc=DamageTexture(true);
                var delta=hitSource-transform.position;
                float angle=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg-transform.eulerAngles.y;
                var saved=GUI.matrix;
                GUI.matrix=saved*Matrix4x4.Rotate(Quaternion.Euler(0,0,angle));
                GUI.DrawTexture(new Rect(-128,-128,256,256),damageArc,ScaleMode.StretchToFill,true,
                    0,new Color(1,1,1,Mathf.Clamp01((.85f-age)/.35f)),0,0);
                GUI.matrix=saved;
            }

            float x=40-halfW, y=halfH-169;
            Panel(x,y,388,43,Chip,9);
            void Bar(float top,float fraction,Color color)
            {
                float width=374*fraction;
                Panel(x+7,y+top,width,12,color,Mathf.Min(6,width*.5f));
            }
            Bar(7,1,Slate);
            Bar(7,HealthTrail,Paper);
            Bar(7,HealthFill,Health<=Quarter ? Color.Lerp(new Color32(255,80,70,255),Coral,pulse) : Coral);
            Bar(24,1,Slate);
            bool blink=stamina.BoostLeft<2 && Mathf.Repeat(stamina.BoostLeft,.4f)<.18f;
            Bar(24,stamina.Boosted ? 1 : stamina.Seconds/PlayerStamina.Capacity,
                stamina.Boosted ? (blink ? Color.Lerp(Yellow,Slate,.68f) : Yellow) : Mint);
        }

        // Bake once per job. The arc faces up and rotates with the source bearing.
        static Texture2D DamageTexture(bool arc)
        {
            int size=arc ? 256 : 128;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color32[size*size];
            for (int i=0;i<pixels.Length;i++)
            {
                float x=(i%size+.5f)*2/size-1, y=(i/size+.5f)*2/size-1;
                float radius=Mathf.Sqrt(x*x+y*y);
                if (!arc)
                {
                    pixels[i]=new Color(.61f,.03f,.07f,.66f*Mathf.SmoothStep(0,1,(radius-.68f)/.8f));
                    continue;
                }
                float taper=1-Mathf.Abs(Mathf.Atan2(x,y))/.67f;
                if (taper<=0) continue;
                float depth=radius*128-106;
                Color ink=depth<2 ? Paper : new Color32(255,63,53,255);
                ink.a=Mathf.Clamp01(Mathf.Min(depth,12*taper-depth));
                pixels[i]=ink;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }
    }
}
