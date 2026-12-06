using System.Collections.Generic;
using UnityEngine;
public class ProyectilApoyo : MonoBehaviour
{
    Vector3 dir;float recorrido,pulso;MovimientoRobot dron;HashSet<NucleoJaula> nucleos=new HashSet<NucleoJaula>();
    public void Preparar(MovimientoRobot emisor,Vector3 objetivo,GameObject visual)
    {
        dron=emisor;dir=(objetivo-transform.position).normalized;
        if(visual!=null){var v=Instantiate(visual,transform);v.transform.localScale=Vector3.one*3.5f;foreach(var c in v.GetComponentsInChildren<Collider>())c.enabled=false;v.GetComponent<EfectoBala>()?.ConfigurarColores(new Color(.6f,.2f,1),Color.white);}
        Destroy(gameObject,3);
    }
    void Update()
    {
        if(Time.timeScale<=0||MenuJuego.BloqueaEntrada)return;
        float paso=9*Time.deltaTime;
        if(Physics.SphereCast(transform.position,.7f,dir,out var hit,paso,CapasJuego.Escenario,QueryTriggerInteraction.Ignore)){EfectosCombate.Explosion(hit.point,null,.8f);Destroy(gameObject);return;}
        transform.position+=dir*paso;recorrido+=paso;if(recorrido>24){Destroy(gameObject);return;}
        if(Time.time<pulso)return;pulso=Time.time+.16f;
        DanioCombate.Area(transform.position,2,1.5f,dir,false,0,0,false);
        foreach(var c in Physics.OverlapSphere(transform.position,2,~0,QueryTriggerInteraction.Ignore))if(c.TryGetComponent<NucleoJaula>(out var nucleo)&&nucleos.Add(nucleo))nucleo.RecibirImpacto(dron,4);
    }
}
