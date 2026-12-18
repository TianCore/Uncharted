#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Uncharted.Exploration.Editor
{
    [CustomEditor(typeof(ExplorationSystem))]
    public sealed class ExplorationSystemEditor : UnityEditor.Editor
    {
        private ExplorationSystem system;

        private void OnEnable()
        {
            system = (ExplorationSystem)target;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Exploration debug", EditorStyles.boldLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reveal all"))
                {
                    Undo.RecordObject(system, "Reveal all exploration");
                    system.RevealAll();
                    EditorUtility.SetDirty(system);
                }
                if (GUILayout.Button("Clear"))
                {
                    Undo.RecordObject(system, "Clear exploration");
                    system.ClearExploration();
                    EditorUtility.SetDirty(system);
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Rebuild mask"))
                    system.RebuildMask();
                if (GUILayout.Button("Save now"))
                    system.SaveNow();
            }

            if (system.Grid != null)
            {
                EditorGUILayout.LabelField("Explored", $"{system.Grid.ExploredCount} / {system.Grid.CellCount}");
                EditorGUILayout.LabelField("Mask", system.FogMask != null ? $"{system.FogMask.width} × {system.FogMask.height}" : "not initialized");
            }
        }

        private void OnSceneGUI()
        {
            ExplorationMapConfig config = system.MapConfig;
            if (config == null)
                return;

            Vector2 origin = config.OriginXZ;
            Vector2 size = config.SizeXZ;
            Vector3 a = new Vector3(origin.x, 0f, origin.y);
            Vector3 b = new Vector3(origin.x + size.x, 0f, origin.y);
            Vector3 c = new Vector3(origin.x + size.x, 0f, origin.y + size.y);
            Vector3 d = new Vector3(origin.x, 0f, origin.y + size.y);
            Handles.color = new Color(0.2f, 0.8f, 0.5f, 0.8f);
            Handles.DrawAAPolyLine(2f, a, b, c, d, a);

            GUIStyle labelStyle = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = Handles.color } };
            Handles.Label(a, $"Exploration map {config.Width} × {config.Height}", labelStyle);
        }
    }
}
#endif
