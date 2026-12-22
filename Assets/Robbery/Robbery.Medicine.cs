using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        static readonly Rect MedicineArea=new(118,-22,318,42);
        MedicineHold medicine;
        float recoveryDelay, recovered;
        Volume adrenalineBlur;
        UniversalAdditionalCameraData effectCamera;
        bool previousPostProcessing;

        void SyncAdrenalineBlur()
        {
            bool active=stamina.Boosted && mode==ScreenMode.Playing && Health>0 && isActiveAndEnabled;
            if (!adrenalineBlur)
            {
                if (!active) return;
                effectCamera=GetComponent<Camera>().GetUniversalAdditionalCameraData();
                var owner=new GameObject("Adrenaline blur");
                owner.transform.SetParent(transform,false);
                adrenalineBlur=owner.AddComponent<Volume>();
                adrenalineBlur.enabled=false;
                adrenalineBlur.isGlobal=true;
                adrenalineBlur.priority=100;
                adrenalineBlur.sharedProfile=Resources.Load<VolumeProfile>("AdrenalineBlur");
            }
            if (active==adrenalineBlur.enabled) return;
            if (active) previousPostProcessing=effectCamera.renderPostProcessing;
            effectCamera.renderPostProcessing=active || previousPostProcessing;
            adrenalineBlur.enabled=active;
        }

        AudioSource medicineAudio, activation;
        Texture2D pills, injector;
        Texture2D MedicineArt(bool shot)
        {
            if (!pills) pills=Resources.Load<Texture2D>("JobUI/Ibuprofen");
            if (!injector) injector=Resources.Load<Texture2D>("JobUI/Adrenaline");
            return shot ? injector : pills;
        }

        internal void TickVitals(float dt)
        {
            bool boosted=stamina.Boosted;
            stamina.Tick(dt,sprinting);
            if (boosted && !stamina.Boosted) { SyncHeartbeat(); SyncAdrenalineBlur(); }
            if (Health<=0 || Health>=MaxHealth || dt<=0) return;
            float wait=Mathf.Min(dt,recoveryDelay);
            recoveryDelay-=wait;
            recovered+=(dt-wait)*5;
            int gain=(int)recovered;
            if (gain==0) return;
            recovered-=gain;
            bool low=Health<=Quarter;
            Health=Mathf.Min(MaxHealth,Health+gain);
            if (low && Health>Quarter) SyncHeartbeat();
        }

        bool CanDose(ItemInstance item) => Health>0 && item.IsMedicine &&
            (item.IsShot ? !stamina.Boosted : Health<MaxHealth);

        internal bool Dose(Backpack source,int index)
        {
            if (mode is not (ScreenMode.Backpack or ScreenMode.Stash) || source.IsPocket ||
                index<0 || index>=source.Count) return false;
            var item=source.ItemAt(index);
            if (!CanDose(item) || !source.UseTool(index)) return false;
            if (!medicineAudio) medicineAudio=SpatialSound.Attach(gameObject,AudioRoute.Hud);
            var cue=ItemSounds.Resolve(item.definitionId,ItemAction.Use);
            medicineAudio.PlayOneShot(cue.Clip(),cue.Gain());
            if (item.IsShot)
            {
                Health=Mathf.Max(0,Health-MaxHealth/10);
                if (Health==0)
                {
                    if (store) EndJob(JobOutcome.Died);
                    else travel.Begin(true);
                    return true;
                }
                stamina.Boost();
                recoveryDelay=stamina.BoostLeft;
                if (!activation) activation=SpatialSound.Attach(gameObject,Cue.AdrenalineActivation);
                activation.PlayDelayed(.59f);
            }
            else Health=Mathf.Min(MaxHealth,Health+MaxHealth/2);
            previousFill=previousTrail=(float)Health/MaxHealth;
            SyncHeartbeat();
            return true;
        }

        // Keep the original input and stack pinned until release or completion.
        internal sealed class MedicineHold
        {
            readonly Robbery game;
            const float Duration=.75f;
            ItemInstance held;
            bool pointer;
            float start;
            internal MedicineHold(Robbery game) => this.game=game;
            internal Texture2D Art(bool shot) => game.MedicineArt(shot);
            internal void Cancel() => held=null;
            internal bool Tick(Backpack source,int index,InventoryCommand command,Keyboard key,Mouse mouse,bool over)
            {
                var item=index>=0 && index<source.Count ? source.ItemAt(index) : null;
                if (source.IsPocket || item==null || !item.IsMedicine || command!=InventoryCommand.None ||
                    key.eKey.isPressed || !game.CanDose(item))
                {
                    Cancel();
                    return false;
                }
                if (held==null)
                {
                    pointer=over && mouse.leftButton.wasPressedThisFrame;
                    if (!pointer && !key.fKey.wasPressedThisFrame) return false;
                    held=item;
                    start=Time.unscaledTime;
                }
                bool down=pointer ? over && mouse.leftButton.isPressed : key.fKey.isPressed && !mouse.leftButton.isPressed;
                if (held!=item || !down) { Cancel(); return false; }
                if (Time.unscaledTime-start>=Duration)
                {
                    Cancel();
                    game.Dose(source,index);
                }
                return true;
            }

            internal void Draw(InteractionUI controls,Rect area,ItemInstance item,bool hover)
            {
                bool enabled=game.CanDose(item);
                bool fatal=item.IsShot && game.Health<=MaxHealth/10;
                string title=!enabled ? (item.IsShot ? "Adrenaline active" : "Health full") :
                    fatal ? "Hold to use (lethal)" : "Hold to use";
                controls.Button(area,enabled ? "F" : null,title,enabled ? (fatal ? Coral : Yellow) : Slate,hover,
                    light:true,center:true,enabled:enabled);
                if (held==item) Panel(area.x,area.yMax-5,area.width*Mathf.Clamp01((Time.unscaledTime-start)/Duration),5,Dark);
            }
        }
    }
}
