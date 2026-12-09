using System.Collections.Generic;
using UnityEngine;

// Reutiliza los emisores cortos; los materiales y las formas se editan en sus prefabs.
public sealed class EfectosImpacto : MonoBehaviour
{
    sealed class Emisor
    {
        public string tipo;
        public GameObject objeto;
        public ParticleSystem[] sistemas;
        public bool activo;
        public float fin;
        public Transform seguir;public Vector3 desplazamiento;
    }
    sealed class Carga
    {
        public Transform actor;
        public GameObject objeto;
        public ParticleSystem[] sistemas;
        public bool completa;
        public float actualizacion;
    }
    static EfectosImpacto instancia;
    readonly Dictionary<string,GameObject> prefabs=new Dictionary<string,GameObject>();
    readonly List<Emisor> emisores=new List<Emisor>();
    readonly List<Carga> cargas=new List<Carga>();
    Animator animadorPausado;float velocidadOriginal,finPausa;
    static EfectosImpacto Obtener()
    {
        if(instancia==null)instancia=new GameObject("Efectos").AddComponent<EfectosImpacto>();
        return instancia;
    }
    GameObject Prefab(string tipo)
    {
        if(!prefabs.TryGetValue(tipo,out var p)){p=Resources.Load<GameObject>("Efectos/"+tipo);prefabs[tipo]=p;}
        return p;
    }
    public static void Emitir(string tipo,Vector3 punto,Vector3 direccion,float escala=1,Transform seguir=null)
    {
        if(!Application.isPlaying)return;
        var servicio=Obtener();var prefab=servicio.Prefab(tipo);if(prefab==null)return;
        Emisor libre=null;int cantidad=0;
        foreach(var e in servicio.emisores)if(e.tipo==tipo){cantidad++;if(!e.activo)libre=e;}
        if(libre==null)
        {
            if(cantidad>=8)return;
            var g=Instantiate(prefab,servicio.transform);g.name=tipo;
            libre=new Emisor{tipo=tipo,objeto=g,sistemas=g.GetComponentsInChildren<ParticleSystem>(true)};
            servicio.emisores.Add(libre);
        }
        libre.objeto.SetActive(true);libre.activo=true;libre.fin=Time.time+3;
        libre.seguir=seguir;libre.desplazamiento=seguir!=null?punto-seguir.position:Vector3.zero;
        libre.objeto.transform.SetPositionAndRotation(punto,Quaternion.LookRotation(direccion.sqrMagnitude>.001f?direccion:Vector3.forward));
        libre.objeto.transform.localScale=Vector3.one*Mathf.Clamp(escala,.2f,3);
        foreach(var ps in libre.sistemas){ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);ps.Play(false);}
    }
    public static void Cargar(Transform actor,float progreso)
    {
        if(actor==null||!Application.isPlaying)return;var servicio=Obtener();Carga carga=null;
        foreach(var c in servicio.cargas)if(c.actor==actor){carga=c;break;}
        if(carga==null)
        {
            var prefab=servicio.Prefab("Carga");if(prefab==null)return;
            var g=Instantiate(prefab,servicio.transform);g.name="Carga";g.SetActive(false);
            carga=new Carga{actor=actor,objeto=g,sistemas=g.GetComponentsInChildren<ParticleSystem>(true)};servicio.cargas.Add(carga);
        }
        if(!carga.objeto.activeSelf){carga.completa=false;carga.objeto.SetActive(true);foreach(var ps in carga.sistemas)ps.Play(false);}
        carga.actualizacion=Time.time;
        var col=actor.GetComponent<Collider>();Vector3 p=col!=null?col.bounds.center:actor.position;
        carga.objeto.transform.position=p;carga.objeto.transform.localScale=Vector3.one*Mathf.Lerp(.55f,1,progreso);
        if(progreso>=1&&!carga.completa){carga.completa=true;Emitir("Descarga",p,actor.forward,.55f);}
    }
    public static void DetenerCarga(Transform actor)
    {
        if(instancia==null)return;
        foreach(var c in instancia.cargas)if(c.actor==actor){foreach(var ps in c.sistemas)ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);c.objeto.SetActive(false);c.completa=false;}
    }
    public static void LiberarActor(Transform actor)
    {
        if(instancia==null||actor==null)return;
        DetenerCarga(actor);
        if(instancia.animadorPausado!=null&&instancia.animadorPausado.transform.IsChildOf(actor))instancia.RestaurarAnimacion();
    }
    public static void Acentuar(Vector3 punto,float intensidad)
    {
        if(!Application.isPlaying)return;
        var camera=Camera.main;if(camera!=null)camera.GetComponent<CamaraRobot>()?.Sacudir(punto,intensidad);
        var cooperativo=CombateCooperativo.Activa;
        if(cooperativo==null)return;
        var robot=cooperativo.GetComponent<ControlPersonajes>().Robot;
        var combate=robot.GetComponent<CombateRobot>();
        if(!robot.EstaControlado()||combate==null||!combate.Atacando||combate.Animador==null)return;
        var servicio=Obtener();var anim=combate.Animador;
        if(servicio.animadorPausado!=anim){servicio.RestaurarAnimacion();servicio.animadorPausado=anim;servicio.velocidadOriginal=anim.speed;}
        anim.speed=0;servicio.finPausa=Time.unscaledTime+.035f;
    }
    void Update()
    {
        if(animadorPausado!=null&&Time.unscaledTime>=finPausa)RestaurarAnimacion();
        foreach(var e in emisores)if(e.activo)
        {
            if(e.seguir!=null)e.objeto.transform.position=e.seguir.position+e.desplazamiento;
            bool vivo=false;foreach(var ps in e.sistemas)if(ps.IsAlive(false)){vivo=true;break;}
            if(!vivo||Time.time>=e.fin){e.activo=false;e.objeto.SetActive(false);}
        }
        foreach(var c in cargas)if(c.objeto.activeSelf&&(c.actor==null||!c.actor.gameObject.activeInHierarchy||Time.time-c.actualizacion>.15f)){c.objeto.SetActive(false);c.completa=false;}
    }
    void RestaurarAnimacion(){if(animadorPausado!=null)animadorPausado.speed=velocidadOriginal;animadorPausado=null;}
    void OnDisable()=>RestaurarAnimacion();
    void OnDestroy(){RestaurarAnimacion();if(instancia==this)instancia=null;}
}
