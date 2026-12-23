using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobAndRepeat
{
    // Blender exports metres relative to each shoulder. Keep the authored feet, head and gait.
    internal static class ResistancePose
    {
        [Serializable] internal struct Key
        {
            public Vector3 re,rh,le,lh;
            public float pitch,roll;
        }
        [Serializable] sealed class Clip { public string name; public Key[] keys; }
        [Serializable] sealed class Library { public Clip[] clips; }
        static readonly Dictionary<string,Key[]> moves=new();
        internal static Key Sample(string name,float t)
        {
            if (moves.Count==0)
                foreach(var clip in JsonUtility.FromJson<Library>(Resources.Load<TextAsset>("ResistanceMoves").text).clips)
                    moves.Add(clip.name,clip.keys);
            var keys=moves[name];
            float f=Mathf.Clamp01(t)*(keys.Length-1);
            int i=Mathf.Min(keys.Length-2,(int)f);
            float k=Mathf.SmoothStep(0,1,f-i);
            var a=keys[i];var b=keys[i+1];
            return new Key { re=Vector3.Lerp(a.re,b.re,k),rh=Vector3.Lerp(a.rh,b.rh,k),
                le=Vector3.Lerp(a.le,b.le,k),lh=Vector3.Lerp(a.lh,b.lh,k),
                pitch=Mathf.Lerp(a.pitch,b.pitch,k),roll=Mathf.Lerp(a.roll,b.roll,k) };
        }
        static readonly string[] strikes={"Jab","Cross","Heavy","Slash","Thrust"};
        internal static Key Sample(CivilianResistance ai,float time)
        {
            bool gun=ai.Weapon==WeaponType.Pistol,knife=ai.Weapon==WeaponType.Knife;
            return ai.Phase switch {
                ResistancePhase.Draw=>Sample(gun?"DrawPistol":knife?"DrawKnife":"Raise",ai.Progress),
                ResistancePhase.Strike=>Sample(strikes[(int)ai.Move],ai.Progress),
                ResistancePhase.Recoil=>Sample("Recoil",ai.Progress),
                ResistancePhase.Reload=>Sample("Reload",ai.Progress),
                ResistancePhase.Yield=>Sample(gun?"Yield":"Retreat",ai.Progress),
                _=>Sample(gun?"Aim":knife?"Blade":"Guard",Mathf.Repeat(time*.83f,1))
            };
        }
    }
    public sealed partial class Store
    {
        internal sealed partial class Witness
        {
            internal Transform HeldProp {get;private set;}
            Transform grip,flash;
            Material[] propPaints;
            AudioSource reloadSound;
            internal void ReleasePaints()
            {
                if (propPaints!=null) foreach(var material in propPaints) UnityEngine.Object.Destroy(material);
                propPaints=null;
            }
            internal void HideProp()
            {
                rightArm.Relax();
                leftArm.Relax();
                if (HeldProp) HeldProp.gameObject.SetActive(false);
                if (reloadSound) reloadSound.Stop();
            }
            internal void FightPose()
            {
                var ai=Resistance;
                if (ai.Phase==ResistancePhase.Hesitate) return;
                var pose=ResistancePose.Sample(ai,Time.time);
                var basis=Quaternion.LookRotation(-Pivot.forward);
                var wrist=rightArm.Reach(Pivot,pose.re,pose.rh);
                bool supporting=ai.Weapon==WeaponType.Pistol && ai.Phase is
                    ResistancePhase.Approach or ResistancePhase.Aim or ResistancePhase.Recoil or ResistancePhase.Recover;
                leftArm.Reach(Pivot,pose.le,pose.lh,supporting ?
                    wrist+basis*new Vector3(-.063f,-.025f,.025f) : null);
                if (ai.Phase!=ResistancePhase.Yield && (ai.Revealed || ai.Weapon==WeaponType.Fists))
                {
                    rightArm.Grip(basis*Quaternion.Euler(pose.pitch,0,pose.roll));
                    leftArm.Grip(basis);
                }
                if (ai.Weapon==WeaponType.Fists) return;
                if (!ai.Revealed || !ai.Armed ||
                    ai.Phase==ResistancePhase.Yield && ai.Progress>.45f) { HideProp(); return; }
                bool pistol=ai.Weapon==WeaponType.Pistol;
                if (!HeldProp)
                {
                    var info=WeaponLoadout.Describe(pistol?ItemDefinition.Pistol:ItemDefinition.Knife);
                    HeldProp=UnityEngine.Object.Instantiate(Resources.Load<GameObject>(info.Model),Pivot,false).transform;
                    WeaponLoadout.PrepareProp(HeldProp);
                    grip=pistol?HeldProp.Find("Grip"):HeldProp;
                    flash=HeldProp.Find("Grip/MuzzleFlash");
                    propPaints=ApplyPaints(HeldProp);
                    HeldProp.localScale=Vector3.one*(pistol?1.53f:1);
                }
                HeldProp.gameObject.SetActive(true);
                var rot=basis*Quaternion.Euler(pose.pitch,0,pose.roll);
                HeldProp.rotation=rot*Quaternion.Euler(0,pistol?-90:90,0)*Quaternion.Euler(-90,0,0);
                HeldProp.position+=wrist+rot*(pistol?new Vector3(0,.056f,.05f):Vector3.zero)-grip.position;
                if (flash) flash.gameObject.SetActive(ai.Phase==ResistancePhase.Recoil && ai.Progress<.32f);
            }
        }
    }
}
