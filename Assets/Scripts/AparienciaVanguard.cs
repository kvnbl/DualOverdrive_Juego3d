using UnityEngine;

[ExecuteAlways]
public class AparienciaVanguard : MonoBehaviour
{
    [SerializeField]
    private Texture2D atlasColor;
    [SerializeField]
    private Texture2D atlasEmision;
    [SerializeField]
    private Vector2 desplazamientoPaleta;
    [SerializeField]
    private Color tinte = Color.white;
    [SerializeField]
    private Color colorLuces = Color.white;
    [SerializeField, Range(0f, 5f)]
    private float brilloLuces = 0.7f;
    private bool actualizar = true;
    private void OnEnable() => actualizar = true;
    private void OnValidate() => actualizar = true;
    private void Update()
    {
        if (!actualizar)
            return;
        actualizar = false;
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (!(renderer is SkinnedMeshRenderer) && !(renderer is MeshRenderer))
                continue;
            var bloque = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(bloque);
            bloque.SetColor("_BaseColor", tinte);
            bloque.SetColor("_EmissionColor", colorLuces * brilloLuces);
            bloque.SetVector("_BaseMap_ST", new Vector4(1, 1, desplazamientoPaleta.x, desplazamientoPaleta.y));
            if (atlasColor != null)
                bloque.SetTexture("_BaseMap", atlasColor);
            if (atlasEmision != null)
                bloque.SetTexture("_EmissionMap", atlasEmision);
            renderer.SetPropertyBlock(bloque);
        }
    }
}
