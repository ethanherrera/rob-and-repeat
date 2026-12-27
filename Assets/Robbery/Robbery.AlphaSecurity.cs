#if UNITY_EDITOR || RR_ALPHA_LEVELS
using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // One circuit per visit. A camera observes an act, never an innocent visitor.
        const float AlphaPanelReach=2f;
        internal const float AlphaSightRadius=.012f;
        GameObject alphaDevices;
        AudioSource alphaSiren;
        Material[] alphaDevicePaints;
        BoxCollider[] alphaPanels;
        Renderer[] alphaCameraLights;
        float alphaReportDelay,alphaWarningTime,alphaScanDelay;
        Vector3 alphaLastReport;
        string alphaWarning;
        internal bool AlphaBypassed { get; private set; }
        internal bool AlphaInView { get; private set; }
        internal bool AlphaAlerted => alphaWarningTime>0;
        internal Vector3 AlphaLastReport => alphaLastReport;

        // The survey gives a point just off the wall. Snap to its actual face,
        // including diagonal walls, independently of the pan of the camera.
        static Vector3 AlphaMount(BoxCollider[] boxes,Vector3 at,Vector3 look,out Vector3 normal)
        {
            float closest=.45f;
            Vector3 wall=at;
            normal=Vector3.ProjectOnPlane(look,Vector3.up).normalized;
            if (normal==Vector3.zero) normal=Vector3.forward;
            foreach(var box in boxes)
            {
                if (box.isTrigger || !box.enabled) continue;
                Vector3 face=box.ClosestPoint(at);
                Vector3 offset=at-face;
                float distance=offset.magnitude;
                if (distance<.001f || distance>=closest || Mathf.Abs(offset.y)>.01f) continue;
                Vector3 outward=offset/distance;
                if (Vector3.Dot(outward,look)<-.01f) continue;
                normal=outward;
                closest=distance;
                wall=face;
            }
            return wall;
        }

        void StartAlphaSecurity()
        {
            StopAlphaSecurity();
            var boxes=alphaWorld.GetComponentsInChildren<BoxCollider>();
            alphaDevices=new GameObject("Local security");
            alphaDevices.transform.SetParent(alphaWorld.transform,false);
            alphaSiren=SpatialSound.Attach(alphaDevices,Cue.BuildingAlarm);
            var cameraModel=Resources.Load<GameObject>("SecurityCamera");
            alphaCameraLights=new Renderer[alphaJob.cameras.Length];
            for (int i=0;i<alphaJob.cameras.Length;i++)
            {
                var camera=alphaJob.cameras[i];
                var look=(camera.aim-camera.at).normalized;
                var wall=AlphaMount(boxes,camera.at,look,out var normal);
                var bracket=Instantiate(cameraModel,wall,Quaternion.LookRotation(normal),alphaDevices.transform).transform;
                bracket.name=camera.name;
                var pan=bracket.Find("PanJoint");
                var head=pan.Find("CameraBody");
                // Only the camera head moves. The source rig is pitched down 13 degrees.
                var forward=Vector3.ProjectOnPlane(look,Vector3.up).normalized;
                pan.Rotate(Vector3.up,Vector3.SignedAngle(normal,forward,Vector3.up),Space.World);
                var right=Vector3.Cross(Vector3.up,forward);
                head.Rotate(right,Vector3.SignedAngle(forward,look,right)-13f,Space.World);
                alphaCameraLights[i]=head.Find("StatusLight").GetComponent<Renderer>();
            }
            var panelModel=Resources.Load<GameObject>("SentinelPanel");
            alphaPanels=new BoxCollider[alphaJob.panels.Length];
            for (int i=0;i<alphaJob.panels.Length;i++)
            {
                var panel=alphaJob.panels[i];
                var wall=AlphaMount(boxes,panel.at,Vector3.zero,out var normal);
                var unit=Instantiate(panelModel,wall+.042f*normal,Quaternion.LookRotation(normal),alphaDevices.transform);
                unit.name=panel.name;
                unit.transform.Find("Disarmed").GetComponent<Renderer>().enabled=false;
                var face=unit.AddComponent<BoxCollider>();
                face.size=new Vector3(.5f,.38f,.12f);
                alphaPanels[i]=face;
            }
            alphaDevicePaints=Store.ApplyPaints(alphaDevices.transform);
            Physics.SyncTransforms();
        }

        void StopAlphaSecurity()
        {
            if (alphaSiren) alphaSiren.Stop();
            if (alphaDevices)
            {
                alphaDevices.SetActive(false);
                Destroy(alphaDevices);
            }
            if (alphaDevicePaints!=null)
                foreach(var paint in alphaDevicePaints) if (paint) Destroy(paint);
            alphaDevicePaints=null;
            alphaDevices=null;
            alphaSiren=null;
            alphaCameraLights=null;
            alphaPanels=null;
            AlphaInView=AlphaBypassed=false;
            alphaReportDelay=alphaWarningTime=alphaScanDelay=0;
            alphaWarning=null;
            alphaLastReport=default;
        }

        // Trace from the subject as in ActorVision. The sight point may be inside
        // the walker. A small radius prevents a view through the 8 mm clearance
        // between paired leaves while still allowing sight through a real opening.
        internal static bool AlphaUnobstructed(Vector3 subject,Vector3 observer,Collider body=null)
        {
            var delta=observer-subject;
            float distance=delta.magnitude;
            return distance<.001f || !Physics.SphereCast(subject,AlphaSightRadius,delta/distance,
                out var hit,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                hit.collider==body;
        }

        internal static bool AlphaCameraSees(AlphaJob.Camera camera,Vector3 subject,Collider body=null)
        {
            var delta=camera.at-subject;
            float distance=delta.magnitude;
            if (distance<.001f || distance>camera.range) return false;
            var axis=(camera.at-camera.aim).normalized;
            if (Vector3.Dot(axis,delta)<distance*Mathf.Cos(camera.angle*.5f*Mathf.Deg2Rad)) return false;
            return AlphaUnobstructed(subject,camera.at,body);
        }

        bool AlphaObserved()
        {
            if (AlphaBypassed || !player || !alphaDevices) return false;
            var chest=AlphaChest;
            foreach(var camera in alphaJob.cameras)
                if (AlphaCameraSees(camera,chest,player)) return true;
            return false;
        }

        internal void TickAlphaSecurity(float dt)
        {
            if (!alphaDevices || dt<=0) return;
            alphaReportDelay=Mathf.Max(0,alphaReportDelay-dt);
            alphaWarningTime=Mathf.Max(0,alphaWarningTime-dt);
            // Throttle the advisory badge only. Crime reports always resample sight.
            alphaScanDelay-=dt;
            if (alphaScanDelay>0) return;
            alphaScanDelay=.12f;
            AlphaInView=AlphaObserved();
        }

        internal void AlphaReport(Vector3 at,string reason,bool confirmed=false)
        {
            if (!AlphaLive || !alphaDevices) return;
            bool camera=!confirmed && AlphaObserved();
            if (!confirmed && !camera && !AlphaWitnessed(at)) return;
            // A search and its first transfer may describe the same incident.
            if (alphaReportDelay>0 && (at-alphaLastReport).sqrMagnitude<1f) return;
            alphaReportDelay=.8f;
            alphaLastReport=at;
            bool alarm=reason=="Alarm" || camera;
            if (!AlphaAlerted)
            {
                if (alarm && alphaSiren.clip) alphaSiren.Play();
                else SpatialSound.PlayAlert();
            }
            alphaWarningTime=4f;
            alphaWarning=camera ? "Camera alerted security" :
                reason=="Alarm" ? "Local alarm triggered" : "Security alerted";
            AlphaDispatch(at);
        }

        internal bool AlphaPanel(Ray ray,bool pressed)
        {
            if (!alphaDevices || !Physics.Raycast(ray,out var hit,AlphaPanelReach,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return false;
            foreach(var panel in alphaPanels)
            {
                if (hit.collider!=panel) continue;
                if (AlphaBypassed)
                {
                    AlphaHint("Cameras and alarms offline",enabled:false);
                    return true;
                }
                bool ready=AlphaHas(ItemDefinition.Cutters);
                AlphaHint(ready ? "Cut camera and alarm power" : "Needs reserve cutters",enabled:ready);
                if (!pressed || !ready || !SpendAlphaCutters()) return true;
                AlphaBypassed=true;
                AlphaInView=false;
                foreach(var face in alphaPanels)
                {
                    face.transform.Find("Armed").GetComponent<Renderer>().enabled=false;
                    face.transform.Find("Disarmed").GetComponent<Renderer>().enabled=true;
                }
                foreach(var light in alphaCameraLights) light.enabled=false;
                SpatialSound.PlayAt(Cue.SecurityBypass,hit.point);
                InventoryNotice("Cameras and alarms offline");
                // Cutting the circuit neither clears an old report nor blinds staff.
                AlphaReport(player.transform.position,"Tampering");
                return true;
            }
            return false;
        }

        void DrawAlphaSecurity(float w,float h)
        {
            if (!AlphaAlerted && !AlphaInView) return;
            float y=118-h; // Eight points below the shared timer.
            Panel(-163,y,326,40,Chip,7);
            Text(-161,y,322,40,AlphaAlerted ? alphaWarning : "In camera view",
                21,AlphaAlerted ? Coral : Yellow,TextAnchor.MiddleCenter,heavy);
        }
    }
}
#endif
