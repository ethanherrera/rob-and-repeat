using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RobAndRepeat
{
    public sealed class Store : MonoBehaviour
    {
        Transform drawer;
        const float DrawerTravel = .56f;
        BoxCollider registerBase, registerBody, cashTray, drawerFront;
        public bool HasRegister => registerBase != null && registerBody != null && cashTray != null && drawerFront != null;
        Transform[] bundles = new Transform[8];
        Material[] materialsToRelease;
        Transform root;
        float travel;

        void Awake()
        {
            var paints = new Dictionary<string, Material>();
            root = Object.Instantiate(Resources.Load<GameObject>("CornerShop")).transform;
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
            materialsToRelease = new Material[paints.Count];
            paints.Values.CopyTo(materialsToRelease,0);
            drawer = root.Find("Drawer");
            for (int i = 0; i < bundles.Length; i++)
                bundles[i] = root.Find("Bundle" + i);

            Block("Floor", 0,-.1f,0,12,.2f,14);
            Block("Ceiling", 0,3.36f,0,9.7f,.12f,9.7f);
            Block("Back", 0,1.5f,4.65f,10,3,.3f);
            Block("Coolers", -.58f,1.1f,4.13f,8,2.2f,1.31f);
            foreach (int side in new[]{-1,1})
            {
                Block("Wall", side*4.85f,1.6f,0,.1f,3.2f,10);
                Block("Window", side*2.85f,1.5f,-4.8f,3.9f,3,.12f);
            }
            foreach (var x in new[]{-3.55f,-1.46f})
                Block("Shelves",x,.8f,.62f,.96f,1.6f,3.78f);
            Block("Counter",2.71f,.54f,.25f,4.19f,1.09f,.99f);
            Block("Clerk",2.72f,.97f,1.04f,.71f,1.94f,.45f);
            // Match the stepped profile so a ray above the drawer hits the keypad,
            // not an invisible front face extending up to the display.
            registerBase = Block("Till base",1.53f,1.185f,.17f,.85f,.185f,.62f);
            registerBody = Block("Till body",1.53f,1.33f,.18f,.81f,.13f,.58f);
            Block("Keypad",1.53f,1.46f,.24f,.79f,.13f,.48f).transform.rotation = Quaternion.Euler(-17,0,0);
            Block("Display",1.53f,1.56f,.414f,.78f,.31f,.17f);
            // The moving drawer must not push a player standing against the counter.
            cashTray = Block("Cash tray",1.53f,1.161f,.15f-DrawerTravel,.798f,.107f,.536f);
            drawerFront = Block("Drawer front",1.53f,1.174f,-.135f-DrawerTravel,.82f,.144f,.036f);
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
            Sign("COLD DRINKS", -.6f,2.97f,4.73f,.059f,new Color(.06f,.23f,.21f));
            Sign("0.00",1.62f,1.614f,.30f,.011f,new Color(.65f,1,.43f));
        }

        void Sign(string text, float x, float y, float z, float size, Color color)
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

        }

        BoxCollider Block(string name,float x,float y,float z,float w,float h,float d)
        {
            var collider = new GameObject(name).AddComponent<BoxCollider>();
            collider.transform.SetParent(root);
            collider.transform.position = new Vector3(x,y,z);
            collider.size = new Vector3(w,h,d);
            return collider;
        }

        public bool CanInteract(Ray aim, bool open)
        {
            if (open && travel < DrawerTravel) return false;
            if (!Physics.Raycast(aim, out var hit, 1.8f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide)) return false;
            if (open) return hit.collider == cashTray && hit.normal.y > .99f;
            return (hit.collider == registerBase || hit.collider == registerBody)
                && hit.normal.z < -.99f;
        }

        public void UpdateDrawer(bool open, int taken, float dt)
        {
            travel = Mathf.MoveTowards(travel, open ? DrawerTravel : 0, dt * 2.6f);
            drawer.position = Vector3.back * travel;
            for (int i = 0; i < bundles.Length; i++)
            {
                bundles[i].position = drawer.position;
                bundles[i].gameObject.SetActive(i >= taken);
            }
            cashTray.enabled = drawerFront.enabled = travel >= DrawerTravel;
        }

        void OnDestroy()
        {
            if (materialsToRelease == null) return;
            foreach (var material in materialsToRelease) Object.Destroy(material);
        }
    }
}
