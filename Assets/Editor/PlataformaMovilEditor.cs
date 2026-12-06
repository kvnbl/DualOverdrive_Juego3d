#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(PlataformaMovil)), CanEditMultipleObjects]
public class PlataformaMovilEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.HelpBox("El objeto es el centro. Recorrido define la distancia hacia cada extremo en ejes del mundo. Ejemplo: X=5, Y=0, Z=0 produce 10 m entre A y B. Periodo es la ida y vuelta completa. Tambien puedes arrastrar los extremos en Scene.", MessageType.Info);
        var plataforma = (PlataformaMovil)target;
        foreach (var renderer in plataforma.GetComponentsInChildren<Renderer>())
            if ((GameObjectUtility.GetStaticEditorFlags(renderer.gameObject) & StaticEditorFlags.BatchingStatic) != 0)
            {
                EditorGUILayout.HelpBox("Desmarca Batching Static en las piezas que se moveran, antes de usarlas como plataforma movil.", MessageType.Warning);
                break;
            }
    }

    private void OnSceneGUI()
    {
        var plataforma = (PlataformaMovil)target;
        if (!plataforma.MostrarRecorrido) return;
        Vector3 centro = plataforma.CentroRecorrido;
        Color previo = Handles.color;
        Handles.color = Color.cyan;
        Handles.Label(plataforma.ExtremoA + Vector3.up * 0.4f, "A");
        Handles.Label(plataforma.ExtremoB + Vector3.up * 0.4f, "B");
        Handles.Label(centro + Vector3.up * 0.8f, "Recorrido A-B: " + (plataforma.Recorrido.magnitude * 2f).ToString("F1") + " m");
        if (!Application.isPlaying)
        {
            EditorGUI.BeginChangeCheck();
            Vector3 b = Handles.PositionHandle(plataforma.ExtremoB, Quaternion.identity);
            if (EditorGUI.EndChangeCheck()) CambiarRecorrido(plataforma, b - centro);
            EditorGUI.BeginChangeCheck();
            Vector3 a = Handles.PositionHandle(plataforma.ExtremoA, Quaternion.identity);
            if (EditorGUI.EndChangeCheck()) CambiarRecorrido(plataforma, centro - a);
        }
        Handles.color = previo;
    }
    private static void CambiarRecorrido(PlataformaMovil plataforma, Vector3 recorrido)
    {
        Undo.RecordObject(plataforma, "Cambiar recorrido");
        plataforma.Recorrido = recorrido;
        PrefabUtility.RecordPrefabInstancePropertyModifications(plataforma);
        EditorUtility.SetDirty(plataforma);
    }
}
#endif
