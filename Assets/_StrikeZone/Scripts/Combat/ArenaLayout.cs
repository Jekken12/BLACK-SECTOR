using UnityEngine;
using UnityEngine.Rendering;

namespace StrikeZone
{
    public sealed class ArenaLayout : MonoBehaviour
    {
        public bool training;
        public float recoveryY = -4;
        public Vector3 spawnLookAt;
        public Vector3[] spawns = { new(-11, .1f, -10), new(11, .1f, 10), new(-11, .1f, 10), new(11, .1f, -10) };
        public Vector3[] pickupPositions = { new(-9,.45f,0), new(9,.45f,0), new(0,.45f,9), new(0,.45f,-9), new(0,2.47f,0) };
        public Transform[] targets;
        public Transform[] pickupModels;
        public Camera playerCamera;
        public Material steel, dark, orange, teal, concrete;
        public Material[] bodyColors;
        public Renderer[] targetIndicators;
        public Vector3[] targetTravel;

        public static Material MaterialFor(Color color, float metal = 0, float smoothness = .25f)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = color;
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        public static GameObject Shape(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale,
            Material material, bool collision = true)
        {
            var shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision)
            {
                var collider = shape.GetComponent<Collider>();
                collider.enabled = false;
                if (Application.isPlaying) Destroy(collider);
                else DestroyImmediate(collider);
            }
            return shape;
        }

        public void EnsurePopulated()
        {
            if (playerCamera != null) return;
            if (steel == null) steel = MaterialFor(new Color(.26f,.33f,.39f),.55f);
            if (dark == null) dark = MaterialFor(new Color(.085f,.103f,.12f),.25f);
            if (orange == null) orange = MaterialFor(new Color(.79f,.29f,.095f),.22f);
            if (teal == null) teal = MaterialFor(new Color(.09f,.48f,.46f),.3f);
            if (concrete == null) concrete = MaterialFor(new Color(.36f,.36f,.34f),.05f);
            if (bodyColors == null || bodyColors.Length < 2) bodyColors = new[] { orange, teal };
            Populate();
        }

        public void Populate()
        {
            if (transform.childCount != 0) return;
            Box("Losa de hormigón", new(0,-.35f,0), new(31,.7f,29), concrete);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Box("Fachada lateral", new(15.5f * sign, 3, 0), new(.7f,6,29), dark);
                Box("Fachada de fondo", new(0,3,14.5f * sign), new(31,6,.7f), dark);
                Box("Banda de seguridad", new(15.08f * sign,.23f,0), new(.06f,.19f,28), orange, false);
                Box("Banda de seguridad", new(0,.23f,14.08f * sign), new(30,.19f,.06f), orange, false);
                for (int bay = -2; bay <= 2; bay++)
                {
                    Box("Pilar de nave", new(14.9f * sign,3,5.5f * bay), new(.65f,6,.65f), steel);
                    Box("Ventanal industrial", new(15.11f * sign,4.4f,5.5f * bay+1.7f), new(.13f,1.4f,2.85f), teal, false);
                    Box("Tramo de carril", new(6.6f * sign,.013f,5f * bay), new(.14f,.024f,2.3f), orange, false);
                }

                Box("Contenedor", new(7.3f * sign,1.2f,4.4f * sign), new(4.9f,2.4f,2.25f), sign > 0 ? orange : teal);
                for (int rib = -4; rib <= 4; rib++)
                    for (int side = -1; side <= 1; side += 2)
                        Box("Nervio de contenedor", new(7.3f * sign + rib * .51f,1.2f,4.4f * sign + side * 1.14f),
                            new(.09f,2.25f,.07f), steel, false);

                Box("Almacén · muro", new(9.5f * sign,1.75f,-7 * sign), new(.28f,3.5f,5.1f), steel);
                Box("Almacén · retorno", new(11f * sign,1.75f,-9.45f * sign), new(3.2f,3.5f,.25f), concrete);
                Box("Almacén · cubierta", new(11f * sign,3.5f,-7 * sign), new(3.25f,.18f,5), dark);
                Box("Caja de carga", new(10.1f * sign,.55f,2.05f * sign), new(1.25f,1.1f,1.25f), steel);
                Shape(transform, "Barril", PrimitiveType.Cylinder, new(12.7f * sign,.48f,3.55f * sign), new(.82f,.48f,.82f), orange);
                var ramp = Box("Rampa antideslizante", new(3.8f * sign,.94f,0), new(5.55f,.24f,2.15f), steel);
                ramp.transform.localRotation = Quaternion.Euler(0,0,-21 * sign);
                Box("Cobertura de hormigón", new(-4.5f * sign,.65f,7.1f * sign), new(3f,1.3f,.8f), concrete);
                Box("Cubierta de pasillo", new(0,4.25f,9.8f * sign), new(27f,.25f,.35f), steel, false);
                Box("Sector " + (sign == 1 ? "A" : "B"), new(-6 * sign,2.75f,14.09f * sign), new(3.8f,.82f,.07f), sign == 1 ? orange : teal, false);
                for (int stripe = -2; stripe <= 2; stripe++)
                {
                    var slat = Box("Señal de tránsito", new(-6 * sign + stripe * .63f,2.75f,14.04f * sign), new(.21f,.79f,.025f), dark, false);
                    slat.transform.localRotation = Quaternion.Euler(0,0,25);
                }
            }
            Box("Plataforma central", new(0,1.94f,0), new(2.5f,.28f,3.25f), steel);
            Box("Mástil central", new(0,1,1.42f), new(.3f,2,.3f), dark);
            for (int index = -2; index <= 2; index++)
                Box("Travesaño superior", new(0,5.55f,index*5.4f), new(30.6f,.31f,.31f), steel, false);

            AddLight("Luz general", Vector3.zero, Quaternion.Euler(54,-33,0), LightType.Directional, new Color(.83f,.91f,1), 1.45f, 0);
            AddLight("Luz de carga norte", new(7,5.2f,7), Quaternion.identity, LightType.Point, new Color(1,.72f,.37f), 4.0f, 15);
            AddLight("Luz de carga sur", new(-7,5.2f,-7), Quaternion.identity, LightType.Point, new Color(.39f,.77f,1), 4.0f, 15);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.48f,.52f,.59f);
            RenderSettings.ambientEquatorColor = new Color(.28f,.29f,.33f);
            RenderSettings.ambientGroundColor = new Color(.16f,.16f,.18f);

            pickupModels = new Transform[pickupPositions.Length];
            for (int index = 0; index < pickupPositions.Length; index++)
                pickupModels[index] = Shape(transform, "Suministro " + (index + 1), PrimitiveType.Cube, pickupPositions[index],
                    new(.42f,.31f,.42f), index < 3 ? orange : teal, false).transform;

            if (training)
            {
                targets = new Transform[4];
                for (int index = 0; index < targets.Length; index++)
                    targets[index] = Shape(transform, "Blanco " + (index + 1), PrimitiveType.Cylinder,
                        new Vector3(-10 + index * 2.45f,1.45f,-5.4f + (index % 2) * 2.7f), new(.9f,.09f,.9f), orange).transform;
                foreach (var target in targets) target.localRotation = Quaternion.Euler(90,0,0);
            }

            var cameraObject = new GameObject("Cámara local");
            cameraObject.transform.SetParent(transform, false);
            playerCamera = cameraObject.AddComponent<Camera>();
            playerCamera.clearFlags = CameraClearFlags.SolidColor;
            playerCamera.backgroundColor = new Color(.13f,.17f,.23f);
            playerCamera.nearClipPlane = .042f;
            playerCamera.farClipPlane = 100;
            playerCamera.enabled = false;
        }

        GameObject Box(string title, Vector3 position, Vector3 scale, Material material, bool collision = true) =>
            Shape(transform, title, PrimitiveType.Cube, position, scale, material, collision);

        void AddLight(string title, Vector3 position, Quaternion rotation, LightType type, Color color, float intensity, float range)
        {
            var light = new GameObject(title).AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.SetLocalPositionAndRotation(position, rotation);
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            if (type == LightType.Directional) light.shadows = LightShadows.Soft;
            else light.range = range;
        }
    }
}
