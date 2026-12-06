using UnityEngine;

public sealed class CubiertaOcultable : MonoBehaviour
{
    [SerializeField] Bounds interior;
    Renderer[] visuales; Camera camara; ControlPersonajes control; bool oculto;
    void Awake() { visuales=GetComponentsInChildren<Renderer>(); camara=Camera.main; control=FindFirstObjectByType<ControlPersonajes>(); }
    void LateUpdate()
    {
        if(camara==null || control==null) return;
        var t=control.ObtenerPersonajeActual(); if(t==null)return;
        var rayo=new Ray(camara.transform.position,(t.position-camara.transform.position).normalized);
        bool tapando=false;
        // Solo ocultar una cubierta si la linea de vision cruza su geometria real.
        // Estar dentro del volumen de la sala no vuelve invisible el techo.
        foreach(var r in visuales)if(r!=null&&r.bounds.IntersectRay(rayo,out float d)&&d>0.05f&&d<Vector3.Distance(camara.transform.position,t.position)){tapando=true;break;}
        if(tapando==oculto)return; oculto=tapando;
        foreach(var r in visuales) if(r!=null) r.forceRenderingOff=oculto;
    }
    void OnDisable() { if(visuales!=null)foreach(var r in visuales)if(r!=null)r.forceRenderingOff=false; }
}
