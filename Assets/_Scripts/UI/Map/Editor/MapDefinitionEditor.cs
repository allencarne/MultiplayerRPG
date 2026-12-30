using UnityEditor;

[CustomEditor(typeof(MapDefinition))]
public class MapDefinitionEditor : Editor
{
    private readonly MapBakePanel panel = new MapBakePanel();

    private void OnEnable() => panel.Refresh((MapDefinition)target);

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        panel.Draw((MapDefinition)target, this);
    }
}
