using System.Collections;
using UnityEngine;
public class EfectoTeletransporte : MonoBehaviour
{
    LineRenderer[] aros;LineRenderer columna;float inicio,duracion;Transform actor;
    public static void Emitir(Transform destino,float segundos=.9f)
    {
        if(destino==null)return;var g=new GameObject("Teleport");g.transform.position=destino.position;
        var e=g.AddComponent<EfectoTeletransporte>();e.actor=destino;e.duracion=segundos;e.inicio=Time.time;e.Crear();
        AudioManager.Reproducir(SonidoJuego.Teletransporte,destino.position);Destroy(g,segundos+.1f);
    }
    void Crear()
    {
        aros=new LineRenderer[4];for(int i=0;i<aros.Length;i++){aros[i]=EfectosCombate.Linea(transform,"Ring",Color.cyan,.08f);aros[i].loop=true;aros[i].positionCount=40;}
        columna=EfectosCombate.Linea(transform,"Beam",new Color(.4f,.85f,1,.8f),.5f);columna.positionCount=2;columna.SetPosition(0,Vector3.down);columna.SetPosition(1,Vector3.up*5);
        var ps=new GameObject("Particles").AddComponent<ParticleSystem>();ps.transform.SetParent(transform,false);ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var m=ps.main;m.loop=false;m.duration=duracion;m.startLifetime=.45f;m.startSpeed=3;m.startSize=.09f;m.startColor=new Color(.4f,.9f,1);m.simulationSpace=ParticleSystemSimulationSpace.World;
        var em=ps.emission;em.rateOverTime=60;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.radius=.6f;shape.angle=8;ps.transform.localRotation=Quaternion.Euler(-90,0,0);
        var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=Resources.Load<Material>("Robot/ParticulaAzul");ps.Play();
    }
    void Update()
    {
        if(aros==null)return;if(actor!=null)transform.position=actor.position;
        float t=Mathf.Clamp01((Time.time-inicio)/Mathf.Max(.1f,duracion));var color=new Color(.4f,.95f,1,Mathf.Sin(t*Mathf.PI));
        for(int k=0;k<aros.Length;k++){float y=Mathf.Repeat(t*2+k*.25f,1)*3-1;for(int i=0;i<40;i++){float a=i*Mathf.PI*2/40;aros[k].SetPosition(i,new Vector3(Mathf.Cos(a)*.8f,y,Mathf.Sin(a)*.8f));}aros[k].startColor=aros[k].endColor=color;}
        columna.startColor=columna.endColor=color;columna.widthMultiplier=Mathf.Lerp(.6f,.02f,t);
    }
}
