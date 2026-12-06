using System.Collections.Generic;
using UnityEngine;

// Guarda el estado real de cada renderer; no enciende objetos ocultos ni crea materiales por golpe.
public sealed class RespuestaVisualDanio : MonoBehaviour
{
    struct Estado { public Renderer renderer; public Material[] materiales; public bool oculto; }
    readonly List<Estado> estados = new List<Estado>();
    static Material blanco;
    float fin;
    bool parpadeo;
    public void Mostrar(float segundos, bool intermitente)
    {
        Restaurar();
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            if ((r is MeshRenderer || r is SkinnedMeshRenderer) && r.enabled && r.gameObject.activeInHierarchy)
                estados.Add(new Estado { renderer = r, materiales = r.sharedMaterials, oculto = r.forceRenderingOff });
        parpadeo = intermitente; fin = Time.time + segundos;
        if (!intermitente)
        {
            if (blanco == null) { blanco = Resources.Load<Material>("Robot/DestelloBlanco"); }
            if (blanco != null)
                foreach (var e in estados) { var ms = new Material[e.materiales.Length]; for (int i=0;i<ms.Length;i++) ms[i]=blanco; e.renderer.sharedMaterials=ms; }
        }
    }
    void LateUpdate()
    {
        if (estados.Count == 0) return;
        if (Time.time >= fin) { Restaurar(); return; }
        if (parpadeo) foreach (var e in estados) if(e.renderer!=null) e.renderer.forceRenderingOff=e.oculto || Mathf.FloorToInt((fin-Time.time)*14)%2==0;
    }
    public void Restaurar()
    {
        foreach(var e in estados) if(e.renderer!=null) { if(!parpadeo) e.renderer.sharedMaterials=e.materiales; e.renderer.forceRenderingOff=e.oculto; }
        estados.Clear();
    }
    void OnDisable() => Restaurar();
}
