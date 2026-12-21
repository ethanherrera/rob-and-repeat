using UnityEngine;
using UnityEngine.InputSystem;

namespace RobAndRepeat
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class Garage : MonoBehaviour
    {
        [SerializeField] Camera eyes;
        [SerializeField] BoxCollider exitDoor;
        [SerializeField] Font promptFont;
        CharacterController body;
        GUIStyle label;
        PlayerMotion motion;
        bool sprinting;
        float pitch;
        bool aiming, preview, focused;
        JobTravel travel;
        StashScreen stash;
        [SerializeField] BoxCollider chest;
        bool targetingStash;
        bool MenuOpen => preview || stash != null && stash.Open;
        int ignoreUntil;

        void Start()
        {
            SceneMusic.PlayLoop(gameObject, "Audio/GarageMusic");
        }

        void OnEnable()
        {
            travel = new JobTravel(eyes, true);
            stash = new StashScreen();
            if (!chest)
            {
                var anchor = new GameObject("Robme storage chest");
                anchor.transform.SetPositionAndRotation(new Vector3(-2.72f,0,.61f), Quaternion.Euler(0,-90,0));
                Instantiate(Resources.Load<GameObject>("RobmeStash"),anchor.transform,false);
                chest = anchor.AddComponent<BoxCollider>();
                chest.center = new Vector3(0,.382f,-.02f);
                chest.size = new Vector3(1.46f,.764f,.75f);
            }
            body = GetComponent<CharacterController>();
            pitch = Mathf.DeltaAngle(0,eyes.transform.localEulerAngles.x);
            OnApplicationFocus(Application.isFocused);
        }

        void OnApplicationFocus(bool active)
        {
            focused = active;
            if (!active || MenuOpen) { sprinting = false; motion.ClearJump(); }
            Cursor.lockState = active && !MenuOpen ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !active || MenuOpen;
            if (!active) stash?.CancelDrag();
            ignoreUntil = Time.frameCount + 2;
        }

        void OnDisable()
        {
            stash?.Close();
            travel?.Release();
            OnApplicationFocus(false);
        }

        void Preview(bool open)
        {
            preview = open;
            OnApplicationFocus(focused);
        }

        void Update()
        {
            var key = Keyboard.current;
            var mouse = Mouse.current;
            if (travel.Loading)
            {
                travel.Tick();
                ignoreUntil = Time.frameCount + 2;
                return;
            }
            if (!focused || key == null || mouse == null) return;
            if (stash.Open)
            {
                stash.Tick(key, mouse);
                if (!stash.Open) OnApplicationFocus(focused);
                return;
            }
            if (preview)
            {
                if (key.escapeKey.wasPressedThisFrame) Preview(false);
                else if (key.enterKey.wasPressedThisFrame || key.numpadEnterKey.wasPressedThisFrame) travel.Begin(false);
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse.leftButton.wasPressedThisFrame) OnApplicationFocus(true);
                return;
            }
            if (Time.frameCount > ignoreUntil)
            {
                Vector2 look = mouse.delta.ReadValue() * .105f;
                transform.Rotate(0,look.x,0);
                pitch = Mathf.Clamp(pitch-look.y,-82,82);
                eyes.transform.localRotation = Quaternion.Euler(pitch,0,0);
            }
            var direction = new Vector3((key.dKey.isPressed ? 1 : 0)-(key.aKey.isPressed ? 1 : 0), 0,
                (key.wKey.isPressed ? 1 : 0)-(key.sKey.isPressed ? 1 : 0));
            if (direction.z <= 0) sprinting = false;
            else if (key.leftShiftKey.wasPressedThisFrame || key.rightShiftKey.wasPressedThisFrame)
                sprinting = !sprinting;
            float speed = sprinting ? PlayerMotion.SprintSpeed : PlayerMotion.WalkSpeed;
            motion.Move(body, transform.TransformDirection(Vector3.ClampMagnitude(direction,1)) * speed,
                key.spaceKey.wasPressedThisFrame, Time.deltaTime);
            bool hitObject = Physics.Raycast(eyes.transform.position,eyes.transform.forward,out var hit,2.35f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            targetingStash = hitObject && hit.collider == chest;
            aiming = targetingStash || (hitObject && hit.collider == exitDoor);
            if (aiming && key.eKey.wasPressedThisFrame)
            {
                if (targetingStash)
                {
                    stash.Show();
                    OnApplicationFocus(focused);
                }
                else Preview(true);
            }
        }

        void OnGUI()
        {
            if (travel == null) return;
            float scale = Mathf.Min(Screen.width/1440f,Screen.height/810f);
            if (scale <= 0) return;
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(Screen.width*.5f,Screen.height*.5f,0),Quaternion.identity,Vector3.one*scale);
            float w = Screen.width/(2*scale), h = Screen.height/(2*scale);
            if (travel.Loading) travel.DrawTravel(w,h);
            else if (stash.Open) stash.Draw(w,h);
            else if (preview) travel.DrawBrief(w,h,CancelPreview);
            else if (Event.current.type == EventType.Repaint && focused && Cursor.lockState == CursorLockMode.Locked)
            {
                DrawPrompt();
                if (!aiming) travel.DrawArrival(true,w,h);
            }
            GUI.matrix = previous;
        }

        void CancelPreview() => Preview(false);

        void DrawPrompt()
        {
            Color paper = new Color32(255,245,222,255), ink = new Color32(16,30,32,253);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) { paper = paper.linear; ink = ink.linear; }
            GUI.DrawTexture(new Rect(-6,-6,12,12),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,ink,0,6);
            GUI.DrawTexture(new Rect(-4,-4,8,8),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,paper,0,4);
            if (aiming)
            {
                label ??= new GUIStyle { font = promptFont, alignment = TextAnchor.MiddleCenter };
                GUI.DrawTexture(new Rect(-120,255,240,72),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,ink,0,9);
                GUI.DrawTexture(new Rect(-96,275,32,32),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,paper,0,5);
                label.normal.textColor = ink;
                label.fontSize = 18;
                GUI.Label(new Rect(-96,275,32,32),"E",label);
                label.normal.textColor = paper;
                label.fontSize = 22;
                GUI.Label(new Rect(-56,270,155,42),targetingStash ? "Open stash" : "Leave garage",label);
            }
        }
    }
}
