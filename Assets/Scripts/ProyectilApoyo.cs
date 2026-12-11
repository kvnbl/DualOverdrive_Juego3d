using System.Collections.Generic;
using UnityEngine;
public class ProyectilApoyo : MonoBehaviour
{
    [SerializeField] float velocidad=12,alcance=24,radioFinal=5.5f,danioFinal=5;
    [SerializeField,Min(0)] float distanciaTrasObjetivo=.3f;
    [SerializeField,Min(.1f)] float escalaExplosion=3f;
    Vector3 dir;float recorrido,pulso,vida;MovimientoRobot dron;bool terminado;
    readonly HashSet<NucleoJaula> nucleos=new HashSet<NucleoJaula>();
    public void Preparar(MovimientoRobot emisor,Vector3 objetivo,GameObject visual)
    {
        dron=emisor;dir=(objetivo-transform.position).normalized;
        alcance=Mathf.Min(alcance,Vector3.Distance(transform.position,objetivo)+distanciaTrasObjetivo);
        var esfera=Resources.Load<GameObject>("Efectos/EsferaAsistencia");
        if(esfera!=null)Instantiate(esfera,transform,false);
        else if(visual!=null){var v=Instantiate(visual,transform);v.transform.localScale=Vector3.one*3.5f;foreach(var c in v.GetComponentsInChildren<Collider>())c.enabled=false;}
    }
    void Update()
    {
        if(terminado||Time.timeScale<=0||MenuJuego.BloqueaEntrada)return;
        vida+=Time.deltaTime;Avanzar(velocidad*Time.deltaTime);
    }
    void Avanzar(float paso)
    {
        if(terminado)return;paso=Mathf.Min(paso,Mathf.Max(0,alcance-recorrido));
        if(Physics.SphereCast(transform.position,.6f,dir,out var hit,paso,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))
        {transform.position=hit.point+hit.normal*.08f;Detonar();return;}
        transform.position+=dir*paso;recorrido+=paso;
        if(recorrido>=alcance||vida>=3.5f){Detonar();return;}
        if(Time.time<pulso)return;pulso=Time.time+.16f;
        DanioCombate.Area(transform.position,2,1.5f,dir,false,0,0,false);
        AfectarNucleos(2);
    }
    void AfectarNucleos(float radio)
    {foreach(var c in Physics.OverlapSphere(transform.position,radio,~0,QueryTriggerInteraction.Ignore))if(c.TryGetComponent<NucleoJaula>(out var nucleo)&&nucleos.Add(nucleo)&&!Physics.Linecast(transform.position,c.bounds.center,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))nucleo.RecibirImpacto(dron,4);}
    public void Detonar()
    {
        if(terminado)return;terminado=true;
        DanioCombate.Area(transform.position,radioFinal,danioFinal,dir,false,0,0,false);AfectarNucleos(radioFinal);
        var prefab=Resources.Load<GameObject>("Efectos/ExplosionAsistencia");if(prefab!=null){var fx=Instantiate(prefab,transform.position,Quaternion.identity);fx.transform.localScale*=escalaExplosion;Destroy(fx,4);}
        AudioManager.Reproducir(SonidoJuego.Explosion,transform.position,.65f);Destroy(gameObject);
    }
}
