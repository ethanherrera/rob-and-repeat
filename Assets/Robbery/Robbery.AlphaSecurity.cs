using UnityEngine;

namespace RobAndRepeat
{
    public sealed partial class Robbery
    {
        // Cameras are scenery, as in regular shops. The alarm panel controls wired contacts.
        const float AlphaPanelReach=2f;
        internal const float AlphaSightRadius=.012f;
        GameObject alphaDevices;
        AudioSource alphaSiren;
        Material[] alphaDevicePaints;
        BoxCollider[] alphaPanels;
        float alphaReportDelay,alphaWarningTime;
        Vector3 alphaLastReport;
        internal bool AlphaBypassed { get; private set; }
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
            if (!store) alphaSiren=SpatialSound.Attach(alphaDevices,Cue.BuildingAlarm);
            var cameraModel=Resources.Load<GameObject>("SecurityCamera");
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
            alphaPanels=null;
            AlphaBypassed=false;
            alphaReportDelay=alphaWarningTime=0;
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

        internal void TickAlphaSecurity(float dt)
        {
            if (!alphaDevices || dt<=0) return;
            alphaReportDelay=Mathf.Max(0,alphaReportDelay-dt);
            alphaWarningTime=Mathf.Max(0,alphaWarningTime-dt);
        }

        internal void AlphaReport(Vector3 at,bool alarm=false,Crime crime=Crime.Robbery,
            AlphaActor witness=null,bool shot=false)
        {
#if UNITY_EDITOR || DEBUG
            if (DebugSettings.Current?.Silent==true) return;
#endif
            if (!AlphaLive || !alphaDevices) return;
            // Only a live wired contact uses Royale's direct alarm path.
            alarm &= !AlphaBypassed;
            if (alarm)
            {
                if (store) store.SoundAlarm(at);
                else if (alphaSiren && alphaSiren.clip) alphaSiren.Play();
            }

            bool detected=alarm;
            foreach (var actor in alphaPeople)
            {
                if (actor.Down) continue;
                bool seen=actor==witness || ObservesAct(actor,at);
                if (!seen && (!shot || (actor.Pivot.position-at).sqrMagnitude>Store.GunshotRadius*Store.GunshotRadius))
                    continue;
                detected=true;
                // A heard shot conveys its origin, not the identity of the
                // shooter or the fate of a victim behind a wall.
                if (store)
                {
                    if (!seen && actor.Spec.guard)
                        store.QueueGuardReport(at,Crime.Assault,sender:actor.Rig);
                    else store.WitnessOffense(actor.Rig,seen ? crime : Crime.Assault,at);
                    if (shot && !actor.Spec.guard) actor.Rig.Gunfire(at);
                }
                if (seen) IdentifyPlayer(actor,at);
                else if (!ArmedGuard(actor)) { actor.Incident=at; Frighten(actor); }
            }
            if (detected) AlertResidents(at,alarm);
        }

        void AlertResidents(Vector3 at,bool alarm)
        {
            // Suppress duplicate local cues only. A second witness or a more
            // serious offense still has its own call and interruption state.
            if (alphaReportDelay>0 && (at-alphaLastReport).sqrMagnitude<1f) return;
            alphaReportDelay=.8f;
            alphaLastReport=at;
            if (!AlphaAlerted && !alarm) SpatialSound.PlayAlert();
            alphaWarningTime=4f;
            InvestigateAlphaIncident(at);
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
                    AlphaHint("Alarm disabled",enabled:false);
                    return true;
                }
                bool ready=AlphaHas(ItemDefinition.Cutters);
                AlphaHint(ready ? "Disable alarm" : "Needs reserve cutters",danger:true,enabled:ready);
                if (!pressed || !ready || !SpendAlphaCutters()) return true;
                AlphaBypassed=true;
                foreach(var face in alphaPanels)
                {
                    face.transform.Find("Armed").GetComponent<Renderer>().enabled=false;
                    face.transform.Find("Disarmed").GetComponent<Renderer>().enabled=true;
                }
                SpatialSound.PlayAt(Cue.SecurityBypass,hit.point);
                InventoryNotice("Alarm disabled");
                // Cutting the circuit neither clears an old report nor blinds staff.
                AlphaReport(player.transform.position);
                return true;
            }
            return false;
        }
    }
}
