using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SceneMap))]
public class SceneMapEditor : Editor
{
    private const string MapsFolder = "Assets/ScriptableObjects/Maps";

    private readonly MapBakePanel panel = new MapBakePanel();
    private SerializedProperty definitionProperty;

    private void OnEnable()
    {
        definitionProperty = serializedObject.FindProperty("definition");
        if (definitionProperty.objectReferenceValue is MapDefinition definition) panel.Refresh(definition);
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        EditorGUILayout.PropertyField(definitionProperty);
        serializedObject.ApplyModifiedProperties();

        MapDefinition definition = definitionProperty.objectReferenceValue as MapDefinition;
        if (definition == null)
        {
            EditorGUILayout.HelpBox("This scene has no map yet.", MessageType.Info);
            if (GUILayout.Button("Create Map Definition", GUILayout.Height(28f))) CreateDefinition();
            return;
        }
        panel.Draw(definition, this);
    }

    // Makes SO_Map_<Scene> in the Maps folder, already pointed at this scene.
    private void CreateDefinition()
    {
        string sceneName = ((SceneMap)target).gameObject.scene.name;
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning($"{target.name}: save the scene before creating its map.", target);
            return;
        }
        if (!AssetDatabase.IsValidFolder(MapsFolder)) AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Maps");

        MapDefinition definition = CreateInstance<MapDefinition>();
        definition.SetScene(sceneName, ObjectNames.NicifyVariableName(sceneName));
        string path = AssetDatabase.GenerateUniqueAssetPath($"{MapsFolder}/SO_Map_{sceneName}.asset");
        AssetDatabase.CreateAsset(definition, path);
        AssetDatabase.SaveAssets();

        definitionProperty.objectReferenceValue = definition;
        serializedObject.ApplyModifiedProperties();
        panel.Refresh(definition);
    }
}
