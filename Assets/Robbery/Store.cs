using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    public sealed partial class Store : MonoBehaviour
    {
        public GameObject RegisterSpeaker => registerBody.gameObject;
        public Vector3 CashPosition(bool safe, bool counter, int taken) =>
            safe ? safeBundles[safeRemaining - 1].position :
            counter ? bundles[collected].position : bundles[taken + CounterStacks].position;

        Transform drawer, till;
        Renderer digits;
        Material worldText;
        const float DrawerTravel = .56f;
        BoxCollider registerBase, registerBody, cashTray, drawerFront;
        public bool HasRegister => exitBadge != null && duffleModel != null && staffDoor != null && digits != null && till != null && registerBase != null && registerBody != null && cashTray != null && drawerFront != null;
        Transform[] bundles = new Transform[8];
        public int RegisterStacks => bundles.Length;
        // Counter piles reuse the register bundles. Count each source only once.
        public int PotentialLoot => (RegisterStacks + safeBundles.Length) * Backpack.StackValue;
        Material[] materialsToRelease;
        Transform root, duffleModel;
        float travel;

        public CashierReactions Cashier { get; private set; }
        BoxCollider cashierBody;

        internal static Material[] ApplyPaints(Transform root)
        {
            var paints = new Dictionary<string, Material>();
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    string name = materials[i].name;
                    if (!paints.TryGetValue(name, out var paint))
                    {
                        string code = name.Replace("Swatch_", "");
                        bool lit = code.StartsWith("L");
                        ColorUtility.TryParseHtmlString("#" + code.TrimStart('L'), out var color);
                        paint = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        paint.color = color;
                        paint.SetFloat("_Smoothness", .18f);
                        if (lit)
                        {
                            paint.EnableKeyword("_EMISSION");
                            paint.SetColor("_EmissionColor", color.linear * 2);
                        }
                        paints.Add(name, paint);
                    }
                    materials[i] = paint;
                }
                renderer.sharedMaterials = materials;
            }
            var owned = new Material[paints.Count];
            paints.Values.CopyTo(owned,0);
            return owned;
        }

        void PlaceSecurityCameras()
        {
            var model = Resources.Load<GameObject>("SecurityCamera");
            void Mount(string name, Vector3 position, float wallYaw, float pan)
            {
                var prop = Instantiate(model,position,Quaternion.Euler(0,wallYaw,0),root);
                prop.name = name;
                // Turn only the head so the bracket stays flush against the wall.
                prop.transform.Find("PanJoint").Rotate(Vector3.up,pan,Space.World);
            }

            Mount("Sales floor camera",new Vector3(4.8f,2.92f,1.9f),-90,-37);
            Mount("Back office camera",new Vector3(5.44f,2.76f,8.5f),180,24);
        }

        void Awake()
        {
            root = Object.Instantiate(Resources.Load<GameObject>("CornerShop")).transform;
            root.Find("Clerk").gameObject.SetActive(false);
            Cashier = Instantiate(Resources.Load<GameObject>("CashierActor"), root, false)
                .GetComponent<CashierReactions>();
            Cashier.transform.position = CounterStart;
            for (int i=0;i<shoppers.Length;i++)
                shoppers[i]=Instantiate(Resources.Load<GameObject>("CashierActor"),root,false).GetComponent<CashierReactions>();
            BuildOffice();
            PlaceSecurityCameras();
            duffleModel = Instantiate(Resources.Load<GameObject>("CompactDuffle"),root,false).transform;
            SetUpPolice();
            materialsToRelease = ApplyPaints(root);
            foreach (var officer in patrol) officer.Pivot.gameObject.SetActive(false);
            duffleModel.gameObject.SetActive(false);
            // The FBX parts share the shop origin. Turn the whole station around
            // the counter centre, keeping interaction surfaces in the same frame.
            till = new GameObject("Checkout").transform;
            till.SetParent(root, false);
            root.Find("Till").SetParent(till, true);
            drawer = root.Find("Drawer");
            drawer.SetParent(till, true);
            for (int i = 0; i < bundles.Length; i++)
            {
                // The exported bundles share the store origin. Give each a centred pivot.
                var model = root.Find("Bundle" + i);
                var pivot = new GameObject("Cash stack " + i).transform;
                pivot.SetParent(drawer, false);
                pivot.position = model.GetComponent<MeshRenderer>().bounds.center;
                model.SetParent(pivot, true);
                bundles[i] = pivot;
            }

            BuildStreet();
            Block("Ceiling", 0,3.36f,0,9.7f,.12f,9.7f);
            FillSafe();
            Block("Coolers", -.58f,1.1f,4.13f,8,2.2f,1.31f);
            foreach (int side in new[]{-1,1})
            {
                Block("Wall", side*4.85f,1.6f,0,.1f,3.2f,9.7f);
                Block("Window", side*2.85f,1.5f,-4.8f,3.9f,3,.12f);
            }
            foreach (var x in new[]{-3.55f,-1.46f})
                Block("Shelves",x,.8f,.62f,.96f,1.6f,3.78f);
            Block("Counter",2.71f,.54f,.25f,4.19f,1.09f,.99f);
            cashierBody = Block("Cashier body",CounterStart.x,.97f,CounterStart.z,.71f,1.94f,.45f);
            SetUpCashier();
            SetUpWitnesses();
            // Match the stepped profile so a ray above the drawer hits the keypad,
            // not an invisible front face extending up to the display.
            registerBase = TillBlock("Till base",1.53f,1.185f,.17f,.85f,.185f,.62f);
            registerBody = TillBlock("Till body",1.53f,1.33f,.18f,.81f,.13f,.58f);
            TillBlock("Keypad",1.53f,1.46f,.24f,.79f,.13f,.48f).transform.rotation = Quaternion.Euler(-17,0,0);
            TillBlock("Display",1.53f,1.56f,.414f,.78f,.31f,.17f);
            // The moving drawer must not push a player standing against the counter.
            cashTray = TillBlock("Cash tray",1.53f,1.161f,.15f-DrawerTravel,.798f,.107f,.536f);
            drawerFront = TillBlock("Drawer front",1.53f,1.174f,-.135f-DrawerTravel,.82f,.144f,.036f);
            cashTray.isTrigger = drawerFront.isTrigger = true;
            cashTray.enabled = drawerFront.enabled = false;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.71f,.69f,.73f);
            var sun = RenderSettings.sun ?? Object.FindAnyObjectByType<Light>();
            sun.transform.rotation = Quaternion.Euler(22, -18, 0);
            sun.color = new Color(1,.71f,.47f);
            sun.intensity = 2.2f;
            foreach (float x in new[]{-2.6f,1.5f})
                foreach (float z in new[]{-2f,1.5f})
                {
                    var lamp = new GameObject("Fluorescent").AddComponent<Light>();
                    lamp.transform.SetParent(root);
                    lamp.transform.position = new Vector3(x,2.92f,z);
                    lamp.type = LightType.Point;
                    lamp.range = 5;
                    lamp.intensity = 4;
                    lamp.color = new Color(1,.97f,.9f);
                }
            Sign("CORNER SHOP",0,2.98f,-5.025f,.044f,new Color(.06f,.23f,.21f));
            Sign("COLD DRINKS", -.6f,2.97f,4.795f,.059f,new Color(.06f,.23f,.21f));
            var display = Sign("0.00",1.53f,1.629f,.307f,.011f,new Color(.65f,1,.43f));
            display.SetParent(till, true);
            digits = display.GetComponent<Renderer>();
            till.SetPositionAndRotation(new Vector3(3.06f,0,.50f), Quaternion.Euler(0,180,0));
        }

        static readonly Vector3 ExitPoint = new(1.2f,0,-9.7f);
        Transform exitBadge;

        public bool AtExit(Vector3 position) =>
            Vector3.ProjectOnPlane(position - ExitPoint,Vector3.up).sqrMagnitude <= .93f * .93f;

        void BuildStreet()
        {
            // One continuous surface from the sales floor to the outer curbs.
            Block("Ground",0,-.1f,.65f,18.6f,.2f,25);
            Block("Front boundary",0,3,-11.65f,18.6f,6.2f,.2f);
            Block("Rear boundary",0,3,12.98f,18.6f,6.2f,.2f);
            foreach (float x in new[]{-9.05f,9.05f})
                Block("Side boundary",x,3,.65f,.2f,6.2f,25);
            foreach (float x in new[]{-4f,3.7f})
                Block("Parking lamp",x,2,-9,.1f,4,.1f);
            foreach (float z in new[]{-2.7f,3.3f,6.4f})
                Block("Street lamp",7.6f,1.47f,z,.08f,2.94f,.08f);
            Block("Shop lintel",0,2.96f,-4.8f,1.8f,.78f,.17f);
            root.Find("ExitRing").position = ExitPoint;
            exitBadge = new GameObject("Street exit").transform;
            exitBadge.SetParent(root,false);
            root.Find("ExitBadge").SetParent(exitBadge,true);
            exitBadge.position = ExitPoint + Vector3.up * 1.48f;
        }

        void LateUpdate()
        {
            var bearing = Vector3.ProjectOnPlane(ExitPoint - transform.position, Vector3.up);
            if (bearing.sqrMagnitude > .001f) exitBadge.forward = bearing;
            exitBadge.position = ExitPoint + Vector3.up * (1.48f + .08f * Mathf.Sin(Time.time * 2.6f));
            UpdateFlash();
            FollowHand();
        }

        void ApplySignMaterial()
        {
            if (worldText || !digits) return;
            // Both TextMeshes use the same built-in font. Leave its shared UI material intact.
            worldText = new Material(Resources.Load<Shader>("WorldText"));
            worldText.mainTexture = digits.GetComponent<TextMesh>().font.material.mainTexture;
            foreach (var sign in root.GetComponentsInChildren<TextMesh>())
            {
                var surface = sign.GetComponent<Renderer>();
                surface.sharedMaterial = worldText;
                surface.enabled = true;
            }
        }

        Transform Sign(string text, float x, float y, float z, float size, Color color)
        {
            var sign = new GameObject(text).AddComponent<TextMesh>();
            sign.transform.SetParent(root);
            sign.transform.position = new Vector3(x,y,z);
            sign.text = text;
            sign.fontSize = 80;
            sign.fontStyle = FontStyle.Bold;
            sign.characterSize = size;
            sign.anchor = TextAnchor.MiddleCenter;
            sign.color = color;
            return sign.transform;
        }

        BoxCollider TillBlock(string name,float x,float y,float z,float w,float h,float d)
        {
            var box = Block(name,x,y,z,w,h,d);
            box.transform.SetParent(till, true);
            return box;
        }

        BoxCollider Block(string name,float x,float y,float z,float w,float h,float d)
        {
            var collider = new GameObject(name).AddComponent<BoxCollider>();
            collider.transform.SetParent(root);
            collider.transform.position = new Vector3(x,y,z);
            collider.size = new Vector3(w,h,d);
            return collider;
        }

        public bool CanInteract(Ray aim, bool open, out bool targetingPile)
        {
            targetingPile = false;
            if (!Physics.Raycast(aim, out var hit, 2.2f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide)) return false;
            targetingPile = hit.collider == pile && CashAvailable;
            if (targetingPile) return true;
            if (Directed || hit.distance > 1.8f || (open && travel < DrawerTravel)) return false;
            if (open) return hit.collider == cashTray && hit.normal.y > .99f;
            return (hit.collider == registerBase || hit.collider == registerBody)
                && Vector3.Dot(hit.normal, till.forward) < -.99f;
        }

        public void UpdateDrawer(bool open, int taken, float dt)
        {
            if (dt > 0 && Directed) AdvanceCashier(dt);
            travel = Mathf.MoveTowards(travel, open ? DrawerTravel : 0, dt * 2.6f);
            drawer.localPosition = Vector3.back * travel;
            for (int i = 0; i < bundles.Length; i++)
            {
                // A stopped transfer can leave loot in both the drawer and the pile.
                bool visible = i < placed ? i >= collected : i >= taken + CounterStacks;
                bundles[i].gameObject.SetActive(visible);
            }
            cashTray.enabled = drawerFront.enabled = travel >= DrawerTravel;
        }

        public bool Drop(CharacterController player, ItemInstance item) =>
            DroppedItem.TryDrop(player,item,item.IsDuffle ? duffleModel : safeBundles[0],root,cashierBody);

        void OnDestroy()
        {
            if (chirp) Destroy(chirp);
            if (worldText) Destroy(worldText);
            if (materialsToRelease == null) return;
            foreach (var material in materialsToRelease) Object.Destroy(material);
        }
    }
}
