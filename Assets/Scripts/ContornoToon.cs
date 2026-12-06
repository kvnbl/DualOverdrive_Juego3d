using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Optativo por objeto: dibuja una silueta adicional sin modificar la malla original.
public class ContornoToon : MonoBehaviour
{
    [SerializeField, Range(0f, 6f)] private float grosorPixeles = 1.5f;
    [SerializeField] private Color color = new Color(.015f, .025f, .04f);
    [SerializeField] private bool incluirHijos = true;
    [SerializeField] private Material materialContorno;
    private Material material;
    private readonly List<GameObject> contornos = new List<GameObject>();
    private void OnEnable()
    {
        if (!Application.isPlaying) return;
        var shader = materialContorno != null ? materialContorno.shader : Shader.Find("Juego3d/Contorno URP");
        if (shader == null) return;
        material = materialContorno != null ? new Material(materialContorno) : new Material(shader);
        ActualizarMaterial();
        var fuentes = incluirHijos ? GetComponentsInChildren<Renderer>() : GetComponents<Renderer>();
        foreach (var fuente in fuentes)
        {
            if (!(fuente is MeshRenderer) && !(fuente is SkinnedMeshRenderer)) continue;
            Mesh malla = fuente is SkinnedMeshRenderer piel ? piel.sharedMesh : fuente.GetComponent<MeshFilter>()?.sharedMesh;
            if (malla == null || !fuente.enabled) continue;
            var hijo = new GameObject("Contorno") { layer = fuente.gameObject.layer, hideFlags = HideFlags.DontSave };
            hijo.transform.SetParent(fuente.transform, false); Renderer render;
            if (fuente is SkinnedMeshRenderer original)
            {
                var copia = hijo.AddComponent<SkinnedMeshRenderer>(); copia.sharedMesh = malla;
                copia.bones = original.bones; copia.rootBone = original.rootBone; copia.localBounds = original.localBounds; render = copia;
            }
            else { hijo.AddComponent<MeshFilter>().sharedMesh = malla; render = hijo.AddComponent<MeshRenderer>(); }
            var materiales = new Material[malla.subMeshCount]; for (int i = 0; i < materiales.Length; i++) materiales[i] = material;
            render.sharedMaterials = materiales; render.shadowCastingMode = ShadowCastingMode.Off; render.receiveShadows = false;
            contornos.Add(hijo);
        }
    }
    private void ActualizarMaterial() { if (material == null) return; material.SetColor("_OutlineColor", color); material.SetFloat("_OutlineWidth", grosorPixeles); }
    private void OnValidate() => ActualizarMaterial();
    private void OnDisable()
    {
        foreach (var go in contornos) if (go != null) Destroy(go);
        contornos.Clear(); if (material != null) Destroy(material); material = null;
    }
}
