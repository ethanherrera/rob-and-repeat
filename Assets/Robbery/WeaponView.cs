using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    // A camera-relative display model. The glove is the common origin for both slots.
    public sealed class WeaponView : MonoBehaviour
    {
        [SerializeField] Vector3 gripPosition = new(.19f, -.143f, .32f);
        [SerializeField] Vector3 gripAngles = new(0, 30, -15);
        const float ViewScale = .25f;
        Material[] finishes;
        Transform sleeve;
        GameObject knife, pistol;
        Transform pistolGlove;
        int modelVersion;
        const int CurrentModel = 5; // Bump when the runtime grip hierarchy changes.
        Transform leftHand, leftSleeve, magazine, gunGrip;
        GameObject gunModel;
        AnimationClip reloadClip, fireClip;
        Transform gunWrist;
        GameObject flash, casing, projectile;
        const float ShotInterval = .20f;
        float nextShot;
        bool firing;
        Vector3 gripRest;
        Quaternion gripRestRotation;
        float reloadTime;
        bool reloading;
        const float ReloadDuration = 1.35f;
        internal WeaponLoadout Loadout { get; private set; }
        internal WeaponType SelectedSlot => selected;
        WeaponType equipped = WeaponType.Fists, selected = WeaponType.Fists;
        const float Holster = .12f, Draw = .34f;
        float switchTime;
        bool switching;
        public bool Unarmed => selected == WeaponType.Fists;
        public bool PistolInHand => equipped == WeaponType.Pistol;
        public bool HasGunEquipped => !switching && PistolInHand;
        Vector3 fromPosition;
        Quaternion fromRotation;
        static readonly Quaternion GunInHand = Quaternion.LookRotation(Vector3.back, Vector3.left);
        static readonly Quaternion GunPose = Quaternion.Euler(0, -102, 6) * Quaternion.Inverse(GunInHand);
        static readonly Vector3 GunPosition = new(.143f, -.155f, .37f);
        enum Motion { Idle, Forehand, Backhand, Stab }
        Motion motion, queued;
        public event System.Action<StrikeKind> Impact;
        bool nextBackhand;
        float time;
        float Duration => motion == Motion.Stab ? .72f : .46f;
        static readonly Vector3 GunOffset = new(-.065f,-.036f,0);
        static readonly Vector3 Wrist = new(.062f, -.015f, .022f);
        static readonly Vector3 SleeveAxis = new(.158f, -.061f, .012f);

        readonly List<AudioSource> shotSounds = new();
        AudioSource switchSound, reloadSound;
        AudioClip knifeSwitch, pistolSwitch, knifeMiss;
        AudioClip pistolShot;
        AudioClip casingDrop;

        void OnEnable()
        {
            if (!reloadSound) reloadSound = SpatialSound.Attach(gameObject, "Audio/PistolReload");
            if (!switchSound) switchSound = SpatialSound.Attach(gameObject);
            if (!knifeMiss) knifeMiss = Resources.Load<AudioClip>("Audio/KnifeMiss");
            if (!knifeSwitch) knifeSwitch = Resources.Load<AudioClip>("Audio/KnifeSwitch");
            if (!pistolSwitch) pistolSwitch = Resources.Load<AudioClip>("Audio/PistolSwitch");
            if (!casingDrop) casingDrop = Resources.Load<AudioClip>("Audio/CasingDrop");
            if (!pistolShot) pistolShot = Resources.Load<AudioClip>("Audio/PistolShot");

            // A Play Mode script reload can leave an older model hierarchy alive.
            if (Loadout == null || modelVersion != CurrentModel || knife == null)
            {
                foreach (Transform child in transform)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
                ReleaseMaterials();
                Loadout = WeaponLoadout.Load(GameSession.Current);
                selected = WeaponType.Fists;
                BuildModels();
                modelVersion = CurrentModel;
            }
            switching = false;
            EndFire();
            EndReload();
            Begin(Motion.Idle);
            Equip();
        }

        void BuildModels()
        {
            transform.localScale = Vector3.one;
            knife = new GameObject("Knife mount");
            knife.transform.SetParent(transform, false);
            var palette = new Dictionary<string, Material>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            sleeve = new GameObject("Wrist pivot").transform;
            sleeve.SetParent(transform, false);
            var blade = Loadout.Find(WeaponType.Knife);
            var gun = Loadout.Find(WeaponType.Pistol);
            foreach (string model in new[] { "RightGrip", blade?.Model, gun?.Model })
            {
                if (model == null) continue;
                var part = Instantiate(Resources.Load<GameObject>(model), transform, false);
                // Capture only this asset’s meshes before attaching the already shaded glove.
                var meshes = part.GetComponentsInChildren<MeshRenderer>(true);
                if (model != gun?.Model) part.transform.SetParent(knife.transform, false);
                if (model == gun?.Model)
                {
                    pistol = new GameObject(gun.Name+" mount");
                    pistol.transform.SetParent(transform, false);
                    part.transform.SetParent(pistol.transform, false);
                    gunModel = part;
                    gunGrip = part.transform.Find("Grip");
                    gripRest = gunGrip.localPosition;
                    gripRestRotation = gunGrip.localRotation;
                    magazine = gunGrip.Find("FreshMagazine");
                    foreach (var clip in Resources.LoadAll<AnimationClip>(model))
                    {
                        if (clip.name == "ReloadPartial") reloadClip = clip;
                        if (clip.name == "Fire") fireClip = clip;
                    }
                    flash = gunGrip.Find("MuzzleFlash").gameObject;
                    casing = part.transform.Find("CasingFX").gameObject;
                    projectile = part.transform.Find("ProjectileFX").gameObject;
                    leftHand.SetParent(pistol.transform, true);
                    // The clip rotates Grip. Keep the glove and sleeve attached throughout recoil.
                    pistolGlove.SetParent(gunGrip, true);
                    gunWrist = new GameObject("Gun wrist").transform;
                    gunWrist.SetParent(pistol.transform, false);
                    gunWrist.localPosition = new(-.096f,-.07f,-.007f);
                    gunWrist.SetParent(gunGrip, true);
                    pistol.transform.SetLocalPositionAndRotation(GunOffset, GunInHand);
                    if (part.TryGetComponent<Animator>(out var animator)) animator.enabled = false;
                    pistol.SetActive(false);
                }
                foreach (var mesh in meshes)
                {
                    if (mesh.name == "ReloadGlove")
                    {
                        leftHand = new GameObject("Support hand").transform;
                        leftHand.SetParent(transform, false);
                        mesh.transform.SetParent(leftHand, true);
                    }
                    if (mesh.name == "PistolGrip") pistolGlove = mesh.transform;
                    if (mesh.name == "Sleeve") mesh.transform.SetParent(sleeve, true);
                    mesh.shadowCastingMode = ShadowCastingMode.Off;
                    mesh.receiveShadows = false;
                    var slots = mesh.sharedMaterials;
                    for (int i = 0; i < slots.Length; i++)
                    {
                        string swatch = slots[i].name;
                        if (!palette.TryGetValue(swatch, out var finish))
                        {
                            ColorUtility.TryParseHtmlString("#" + swatch.Replace("Swatch_", ""), out var color);
                            finish = new Material(shader) { color = color };
                            finish.SetFloat("_Smoothness", model == blade?.Model ? .48f : .13f);
                            finish.EnableKeyword("_EMISSION");
                            finish.SetColor("_EmissionColor", color.linear * (mesh.name == "MuzzleFlash" ? 3f : .25f));
                            palette.Add(swatch, finish);
                        }
                        slots[i] = finish;
                    }
                    mesh.sharedMaterials = slots;
                }
            }
            leftSleeve = Instantiate(sleeve, transform, false);
            leftSleeve.name = "Support sleeve";
            finishes = new Material[palette.Count];
            palette.Values.CopyTo(finishes, 0);
            // Compress depth uniformly to stay inside the player collider near walls.
            transform.localScale = Vector3.one * ViewScale;

        }

        internal void ReadSelection(UnityEngine.InputSystem.Keyboard keyboard)
        {
            var items=Loadout.Items;
            for (int i=0;i<items.Count;i++)
            {
                var item=items[i];
                var key = (UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + item.Key - 1);
                if (!keyboard[key].wasPressedThisFrame) continue;
                Select(item.Type);
                break;
            }
        }

        void Select(WeaponType next)
        {
            if (selected == next) return;
            if (firing) EndFire();
            if (reloading) EndReload();
            selected = next;
            Begin(Motion.Idle);
            fromPosition = transform.localPosition / ViewScale;
            fromRotation = transform.localRotation;
            switchTime = 0;
            switching = true;
            switchSound.Stop();
            if (Unarmed) return;
            switchSound.clip = next == WeaponType.Pistol ? pistolSwitch : knifeSwitch;
            if (switchSound.clip) switchSound.Play();
        }

        void Equip()
        {
            equipped = selected;
            knife.SetActive(equipped == WeaponType.Knife);
            if (pistol) pistol.SetActive(equipped == WeaponType.Pistol);
            sleeve.gameObject.SetActive(equipped != WeaponType.Fists);
            if (equipped == WeaponType.Fists) switching = false;
        }

        public void Reload()
        {
            if (switching || firing || reloading || equipped != WeaponType.Pistol) return;
            reloadTime = 0;
            reloading = true;
            if (reloadSound.clip) reloadSound.Play();
            magazine.gameObject.SetActive(true);
        }

        void SampleMagazine(float phase)
        {
            reloadClip.SampleAnimation(gunModel, phase * reloadClip.length);
            // The view animates both the glove and pistol, so only borrow the magazine tracks.
            gunGrip.SetLocalPositionAndRotation(gripRest, gripRestRotation);
        }

        void EndReload(bool interrupted = true)
        {
            if (interrupted) reloadSound.Stop();
            if (reloading) SampleMagazine(0);
            reloading = false;
            if (magazine) magazine.gameObject.SetActive(false);
            leftHand.gameObject.SetActive(false);
            leftSleeve.gameObject.SetActive(false);
        }

        void ReloadPose(ref Vector3 position, ref Quaternion rotation)
        {
            if (Time.timeScale == 0f) reloadSound.Pause();
            else reloadSound.UnPause();
            reloadTime += Time.deltaTime;
            float u = Mathf.Clamp01(reloadTime / ReloadDuration);
            if (u >= 1) { EndReload(interrupted: false); return; }
            SampleMagazine(u);
            float lift = Mathf.SmoothStep(0,1,u/.24f) * (1 - Mathf.SmoothStep(0,1,(u-.73f)/.27f));
            float tap = Mathf.Max(0,1 - Mathf.Abs(u-.68f)/.055f);
            position = Vector3.Lerp(position,new(.16f,-.055f,.35f),lift) + Vector3.up * (.012f*tap);
            rotation = Quaternion.Euler(-14*lift,-20*lift,-32*lift) * GunPose;

            // Follow the incoming magazine without inheriting its animated scale.
            bool visible = u >= .33f && u < .91f;
            leftHand.gameObject.SetActive(visible);
            leftSleeve.gameObject.SetActive(visible);
            if (!visible) return;
            var hand = pistol.transform.InverseTransformPoint(magazine.position);
            float away = Mathf.SmoothStep(0,1,(u-.69f)/.22f);
            hand += new Vector3(.035f,-.24f,.19f) * away;
            leftHand.SetLocalPositionAndRotation(hand, Quaternion.Euler(0,0,-16*away));
            Vector3 wrist = GunOffset + GunInHand * (hand + new Vector3(-.03f,-.043f,.065f));
            var axis = Quaternion.Inverse(rotation) * (new Vector3(-.32f,-.33f,.04f) - position) - wrist;
            var bend = Quaternion.FromToRotation(SleeveAxis, axis);
            leftSleeve.SetLocalPositionAndRotation(wrist - bend * Wrist, bend);
        }

        void SetFireEffects(bool active)
        {
            if (!flash) return;
            flash.SetActive(active);
            casing.SetActive(active);
            projectile.SetActive(active);
        }

        void EndFire()
        {
            if (firing) fireClip.SampleAnimation(gunModel, 0);
            firing = false;
            SetFireEffects(false);
        }

        // Keep each tail at its original position even when the player turns or moves.
        void PlayAt(AudioClip clip, Vector3 position, float volume)
        {
            var source = shotSounds.Find(sound => sound && !sound.isPlaying);
            if (!source)
            {
                source = SpatialSound.Attach(new GameObject("Weapon sound"));
                shotSounds.Add(source);
            }
            source.transform.position = position;
            source.PlayOneShot(clip, volume);
        }

        System.Collections.IEnumerator PlayCasingDrop(Vector3 ejection)
        {
            // CasingFX is camera-relative. Approximate its landing on the shop floor.
            var landing = ejection + transform.parent.right * .65f;
            landing.y = 0f;
            yield return new WaitForSeconds(Mathf.Sqrt(2f * Mathf.Max(0f, ejection.y) / 9.81f));
            PlayAt(casingDrop, landing, .45f);
        }

        public void PlayKnifeMiss()
        {
            var eye = transform.parent.position;
            if (knifeMiss) PlayAt(knifeMiss, eye + (transform.position - eye) / ViewScale, .9f);
        }

        public bool TryFire()
        {
            if (equipped != WeaponType.Pistol || switching || reloading || Time.time < nextShot) return false;
            nextShot = Time.time + ShotInterval;
            firing = true;
            SetFireEffects(true);
            // Undo the first-person model compression around the camera.
            var eye = transform.parent.position;
            if (pistolShot) PlayAt(pistolShot, eye + (flash.transform.position - eye) / ViewScale, 1f);
            if (casingDrop) StartCoroutine(PlayCasingDrop(eye + (transform.position - eye) / ViewScale));
            Impact?.Invoke(StrikeKind.Bullet);
            return true;
        }

        public bool Attack(bool stab)
        {
            if (Unarmed) return false;
            if (switching)
            {
                Equip();
                switching = false;
            }
            if (equipped == WeaponType.Pistol)
                return !stab && TryFire();

            Motion next = stab ? Motion.Stab : nextBackhand ? Motion.Backhand : Motion.Forehand;
            if (motion == Motion.Idle) Begin(next);
            else if (Duration - time <= .14f) queued = next;
            else return false;
            return true;
        }

        void Begin(Motion next)
        {
            motion = next;
            time = 0;
            queued = Motion.Idle;
            if (next == Motion.Forehand || next == Motion.Backhand)
                nextBackhand = next == Motion.Forehand;
        }

        void LateUpdate()
        {
            if (equipped == WeaponType.Fists && !switching) return;
            if (motion != Motion.Idle)
            {
                float contact = motion == Motion.Stab ? .30f : motion == Motion.Forehand ? .20f : .25f;
                float previous = time;
                time += Time.deltaTime;
                if (previous < contact && time >= contact)
                    Impact?.Invoke(motion == Motion.Stab ? StrikeKind.Stab : StrikeKind.Swing);
                if (time >= Duration) Begin(queued);
            }
            Vector3 position = gripPosition, angles = gripAngles;
            switch (motion)
            {
                case Motion.Forehand:
                    Strike(ref position, ref angles, new(.27f,-.06f,.30f), new(-22,66,-24),
                        new(-.13f,-.12f,.39f), new(-36,16,6), .10f,.24f);
                    break;
                case Motion.Backhand:
                    Strike(ref position, ref angles, new(-.08f,-.115f,.345f), new(18,42,5),
                        new(.22f,-.025f,.38f), new(14,142,-20), .15f,.29f);
                    break;
                case Motion.Stab:
                    Strike(ref position, ref angles, new(.21f,-.12f,.24f), new(-8,66,-9),
                        new(.103f,-.067f,.55f), new(-18,62,-16), .16f,.30f);
                    break;
            }
            var rotation = Quaternion.Euler(angles);
            if (switching)
            {
                switchTime += Time.deltaTime;
                if (switchTime >= Holster && equipped != selected) Equip();
            }
            if (equipped == WeaponType.Pistol)
            {
                if (firing)
                {
                    float elapsed = Time.time - (nextShot - ShotInterval);
                    if (elapsed >= fireClip.length) EndFire();
                    // Start on the flash frame even when rendering below the clip's 60 fps.
                    else fireClip.SampleAnimation(gunModel, Mathf.Max(1f / fireClip.frameRate, elapsed));
                }
                position = GunPosition;
                rotation = GunPose;
            }
            if (reloading) ReloadPose(ref position, ref rotation);
            if (switching) SwitchPose(ref position, ref rotation);
            transform.SetLocalPositionAndRotation(position * ViewScale, rotation);
            // Keep the arm connected to a point below the right edge as the wrist turns.
            var elbow = new Vector3(.34f,-.32f,.04f);
            var wrist = equipped == WeaponType.Pistol ? transform.InverseTransformPoint(gunWrist.position) : Wrist;
            var axis = Quaternion.Inverse(rotation) * (elbow - position) - wrist;
            var bend = Quaternion.FromToRotation(SleeveAxis, axis);
            sleeve.SetLocalPositionAndRotation(wrist - bend * Wrist, bend);
        }

        void SwitchPose(ref Vector3 position, ref Quaternion rotation)
        {
            // Swap below the frame. Retarget from the current pose on rapid key presses.
            if (switchTime < Holster)
            {
                float t = switchTime / Holster;
                position = Vector3.Lerp(fromPosition, new(.24f,-.54f,.28f), t*t);
                rotation = fromRotation * Quaternion.AngleAxis(48*t*t, Vector3.forward);
                return;
            }
            float u = Mathf.Clamp01((switchTime - Holster) / Draw);
            bool gun = equipped == WeaponType.Pistol;
            if (gun)
            {
                // Sweep up across the body, turn the slide into view, then settle.
                float raise = 1 - Mathf.Pow(1 - Mathf.Clamp01(u / .57f), 2);
                float align = Mathf.SmoothStep(0, 1, (u - .38f) / .48f);
                float settle = Mathf.SmoothStep(0, 1, (u - .80f) / .20f);
                var high = new Vector3(.185f,-.095f,.32f);
                var ready = position + new Vector3(-.008f,.012f,.025f);
                position = Vector3.Lerp(Vector3.Lerp(new(.25f,-.52f,.26f), high, raise),
                    Vector3.Lerp(ready, position, settle), align);
                var reveal = Quaternion.Euler(-32, -32, -24) * GunPose;
                var liftPose = Quaternion.Slerp(Quaternion.Euler(40, 24, -58) * GunPose, reveal, raise);
                rotation = Quaternion.Slerp(liftPose,
                    Quaternion.Slerp(Quaternion.Euler(-3, 2, 5) * GunPose, GunPose, settle), align);
                if (u >= 1) switching = false;
                return;
            }
            float lift = 1 - Mathf.Pow(1-u, 3);
            float arc = Mathf.Sin(Mathf.PI * u);
            position = Vector3.Lerp(new Vector3(.09f,-.54f,.28f), position, lift)
                + new Vector3(.085f, .048f, .035f) * arc;
            float turn = 1 - Mathf.SmoothStep(0, 1, u);
            rotation = Quaternion.Euler(-18*arc, 55*turn,
                20*turn - 59*arc) * rotation;
            if (u >= 1) switching = false;
        }

        void Strike(ref Vector3 position, ref Vector3 angles, Vector3 windup, Vector3 windupAngles,
            Vector3 reach, Vector3 reachAngles, float start, float end)
        {
            if (time < start)
            {
                float t = Mathf.SmoothStep(0, 1, time / start);
                position = Vector3.Lerp(position, windup, t);
                angles = Vector3.Lerp(angles, windupAngles, t);
            }
            else if (time < end)
            {
                float t = Mathf.SmoothStep(0, 1, (time - start) / (end - start));
                position = Vector3.Lerp(windup, reach, t);
                // Bow the wrist path outward across the screen.
                if (motion != Motion.Stab) position += new Vector3(0,.065f,.10f) * (4 * t * (1 - t));
                angles = Vector3.Lerp(windupAngles, reachAngles, t);
            }
            else
            {
                float t = Mathf.SmoothStep(0, 1, (time - end) / (Duration - end));
                position = Vector3.Lerp(reach, position, t);
                angles = Vector3.Lerp(reachAngles, angles, t);
            }
        }

        void OnDestroy() => ReleaseMaterials();

        void ReleaseMaterials()
        {
            if (finishes == null) return;
            foreach (var finish in finishes) Destroy(finish);
        }
    }
}
