using UnityEngine;

namespace Uncharted.Exploration
{
    /// <summary>
    /// Creates a small playable smoke test when placed in SampleScene. It is intentionally separate
    /// from the runtime system so the demo can be removed without changing production code.
    /// </summary>
    public sealed class ExplorationDemoBootstrap : MonoBehaviour
    {
        [SerializeField] private bool createDemo = true;
        [SerializeField, Min(10f)] private float groundSize = 80f;
        [SerializeField, Min(1f)] private float moveSpeed = 8f;

        private void Start()
        {
            if (!createDemo)
                return;

            ExplorationSystem explorationSystem = GetComponent<ExplorationSystem>();
            if (explorationSystem == null)
                explorationSystem = gameObject.AddComponent<ExplorationSystem>();

            GameObject runtimeRoot = new GameObject("Exploration Demo Runtime");
            runtimeRoot.transform.SetParent(transform, false);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Exploration Demo Ground";
            ground.transform.SetParent(runtimeRoot.transform, false);
            ground.transform.localScale = Vector3.one * (groundSize / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = CreateGroundMaterial();

            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            player.name = "Exploration Demo Player";
            player.transform.SetParent(runtimeRoot.transform, false);
            player.transform.position = new Vector3(0f, 0.75f, 0f);
            player.transform.localScale = Vector3.one * 1.5f;
            player.GetComponent<Renderer>().sharedMaterial = CreatePlayerMaterial();

            ExplorationDriver driver = player.AddComponent<ExplorationDriver>();
            DemoPlayerMover mover = player.AddComponent<DemoPlayerMover>();
            mover.Speed = moveSpeed;

            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                mainCamera.transform.position = new Vector3(0f, 60f, -0.01f);
                mainCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                mainCamera.orthographic = true;
                mainCamera.orthographicSize = groundSize * 0.58f;
                mainCamera.backgroundColor = new Color(0.035f, 0.07f, 0.075f);
                mainCamera.clearFlags = CameraClearFlags.SolidColor;
            }

            // Keep these local variables visible in the debugger while setting up the demo.
            _ = explorationSystem;
            _ = driver;
        }

        private static Material CreateGroundMaterial()
        {
            Shader shader = Shader.Find("Uncharted/Exploration/Demo Ground");
            if (shader == null)
                return new Material(Shader.Find("Universal Render Pipeline/Lit"));

            Material material = new Material(shader) { name = "Exploration Demo Ground Material" };
            material.SetColor("_GroundColor", new Color(0.23f, 0.40f, 0.29f));
            material.SetColor("_GroundColorAlt", new Color(0.34f, 0.50f, 0.32f));
            material.SetColor("_FogColor", new Color(0.015f, 0.045f, 0.05f));
            material.SetFloat("_FogOpacity", 0.92f);
            return material;
        }

        private static Material CreatePlayerMaterial()
        {
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                name = "Exploration Demo Player Material"
            };
            material.SetColor("_BaseColor", new Color(1f, 0.45f, 0.1f));
            return material;
        }
    }

    internal sealed class DemoPlayerMover : MonoBehaviour
    {
        public float Speed { get; set; } = 8f;

        private void Update()
        {
            Vector2 input = Vector2.zero;
            if (InputSystemKeyboard.IsAvailable)
                input = InputSystemKeyboard.ReadMove();
            else
            {
                input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            }

            if (input.sqrMagnitude > 1f)
                input.Normalize();
            transform.position += new Vector3(input.x, 0f, input.y) * Speed * Time.deltaTime;
        }
    }

    internal static class InputSystemKeyboard
    {
        public static bool IsAvailable => UnityEngine.InputSystem.Keyboard.current != null;

        public static Vector2 ReadMove()
        {
            UnityEngine.InputSystem.Keyboard keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null)
                return Vector2.zero;

            return new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
        }
    }
}
