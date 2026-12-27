using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Store
    {
        // Royale's glass circuit and the delayed safe alarm are independent.
        readonly System.Collections.Generic.List<Transform> glassDevices=new();
        BoxCollider glassPanel;
        bool glassDisabled, glassReported;
        float bypassSeconds;

        Transform SecurityDevice(string model, Transform parent, Vector3 position, Vector3 normal)
        {
            var device=Instantiate(Resources.Load<GameObject>(model),position,
                Quaternion.LookRotation(normal),parent).transform;
            device.name=model;
            device.Find("Disarmed").GetComponent<Renderer>().enabled=false;
            glassDevices.Add(device);
            return device;
        }

        void BuildGlassPanel(Transform room)
        {
            var panel=SecurityDevice("SentinelPanel",room,officeOrigin+officeRoom.Point("glassPanel"),Vector3.left);
            glassPanel=panel.gameObject.AddComponent<BoxCollider>();
            glassPanel.size=new Vector3(.5f,.38f,.12f);
        }

        void MountSensor(Transform display,Vector3 normal)
        {
            // Keep the module on the brass rail when individual panes shatter.
            var shell=display.Find("Glass0").GetComponent<Renderer>().bounds;
            foreach (Transform part in display)
                if (part.name.StartsWith("Glass")) shell.Encapsulate(part.GetComponent<Renderer>().bounds);
            var right=Vector3.Cross(normal,Vector3.up);
            var offset=Vector3.Scale(shell.extents,normal+right)-right*.13f;
            var mount=shell.center+offset+normal*.029f;
            mount.y=shell.min.y+.026f;
            SecurityDevice("SentinelSensor",display,mount,normal);
        }

        const double AlarmGraceSeconds = 10;
        bool alarmTriggered;
        double alarmRemaining;
        Vector3 alarmOrigin;
        AudioSource alarmSound;

        void TriggerAlarm(Vector3 origin)
        {
#if UNITY_EDITOR || DEBUG
            if(DebugSettings.Current?.Silent==true) return;
#endif
            if (alarmTriggered) return;
            alarmTriggered = true;
            alarmOrigin = origin;
            alarmRemaining = AlarmGraceSeconds;
        }

        internal void AdvanceAlarm(float dt)
        {
            if(dt>0 && bypassSeconds>0 && (bypassSeconds-=dt)<=0)
            {
                glassDisabled=false;
                foreach(var device in glassDevices)
                {
                    device.Find("Armed").GetComponent<Renderer>().enabled=true;
                    device.Find("Disarmed").GetComponent<Renderer>().enabled=false;
                }
            }
            if (alarmRemaining <= 0 || dt <= 0) return;
            alarmRemaining -= dt;
            if (alarmRemaining > 0) return;

            SoundAlarm(alarmOrigin);
        }

        internal void SoundAlarm(Vector3 origin)
        {
            if (!alarmSound) alarmSound = SpatialSound.Attach(gameObject, Cue.BuildingAlarm);
            if (alarmSound.clip) alarmSound.Play();

            // The alarm replaces the call banner and siren. Preserve any existing response.
            if (CityShop)
            {
                CityReport(Crime.Robbery,Venue ? city.CityPoint(origin) : city.Address(this),true);
                return;
            }
            if (!Dispatch.Report(Crime.Robbery,LocalPatrol)) return;
            Investigate(origin,false);
            foreach (var witness in Witnesses) witness.Call.Acknowledge(Crime.Robbery);
        }

        internal void StopAlarm()
        {
            if (alarmSound) alarmSound.Stop();
        }
    }
}
