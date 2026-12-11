using UnityEngine;

public sealed class TomaCinematica : MonoBehaviour
{
    [Range(20,100)] public float campoVision=55;
    [Min(0)] public float transicion=.8f;
    [ContextMenu("Usar encuadre de Scene")]
    void UsarEncuadre()
    {
#if UNITY_EDITOR
        if(Application.isPlaying)return;
        var vista=UnityEditor.SceneView.lastActiveSceneView;
        if(vista==null||vista.camera==null)return;
        UnityEditor.Undo.RecordObject(transform,"Mover toma");UnityEditor.Undo.RecordObject(this,"Ajustar campo de vision");
        transform.SetPositionAndRotation(vista.camera.transform.position,vista.camera.transform.rotation);campoVision=Mathf.Clamp(vista.camera.fieldOfView,20,100);
        UnityEditor.EditorUtility.SetDirty(this);UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }
    void OnDrawGizmosSelected(){var m=Gizmos.matrix;Gizmos.matrix=transform.localToWorldMatrix;Gizmos.color=Color.cyan;Gizmos.DrawFrustum(Vector3.zero,campoVision,5,.2f,16f/9);Gizmos.matrix=m;}
}
