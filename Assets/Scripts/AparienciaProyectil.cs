using UnityEngine;

public class AparienciaProyectil : MonoBehaviour
{
    public static void Aplicar(GameObject objeto, Color color, float brillo = 1f)
    {
        if (objeto.TryGetComponent(out EfectoBala efecto))
        {
            efecto.Configurar(color, brillo);
            return;
        }
        Color tono = color * Mathf.Clamp01(brillo);
        tono.a = color.a;
        var propiedades = new MaterialPropertyBlock();
        foreach (var renderer in objeto.GetComponentsInChildren<Renderer>(true))
        {
            if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer))
                continue;
            renderer.GetPropertyBlock(propiedades);
            propiedades.SetColor("_BaseColor", tono);
            propiedades.SetColor("_Color", tono);
            propiedades.SetColor("_EmissionColor", Color.black);
            renderer.SetPropertyBlock(propiedades);
        }
    }
}
