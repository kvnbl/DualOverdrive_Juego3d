using System;
using UnityEngine;
using UnityEngine.InputSystem;

[Serializable]
public class RondaSincronizacion
{
    [Range(1,5)] public int cantidad=3;
    [Min(.3f)] public float segundosPorTecla=1.6f;
    [Tooltip("Opcional: define una secuencia fija. Vacio genera teclas de WASD y espacio.")] public Key[] secuencia=Array.Empty<Key>();
}

// La ventaja y las rondas se calculan aparte de la camara y los efectos.
public sealed class RetoSincronizacion
{
    public enum Resultado { Ninguno, Acierto, Error, RondaCompletada, Ganado, Perdido }
    static readonly Key[] permitidas={Key.W,Key.A,Key.S,Key.D,Key.Space};
    readonly Key[][] secuencias;readonly float[] duraciones;
    readonly float avance,penalizacion,desgaste;
    public int Ronda {get;private set;}
    public int Paso {get;private set;}
    public float Ventaja {get;private set;}=.5f;
    public float Restante {get;private set;}
    public bool Terminado {get;private set;}
    public bool Ganado {get;private set;}
    public Key[] Secuencia=>secuencias[Mathf.Clamp(Ronda,0,secuencias.Length-1)];
    public float TiempoTecla=>duraciones[Mathf.Clamp(Ronda,0,duraciones.Length-1)];
    public int TotalRondas=>secuencias.Length;
    public RetoSincronizacion(RondaSincronizacion[] rondas,float avance=.024f,float penalizacion=.12f,float desgaste=.004f)
    {
        if(rondas==null||rondas.Length==0)rondas=new[]{new RondaSincronizacion(),new RondaSincronizacion{cantidad=4,segundosPorTecla=1.5f},new RondaSincronizacion{cantidad=5,segundosPorTecla=1.4f},new RondaSincronizacion{cantidad=5,segundosPorTecla=1.3f},new RondaSincronizacion{cantidad=5,segundosPorTecla=1.2f}};
        this.avance=Mathf.Max(.001f,avance);this.penalizacion=Mathf.Max(.01f,penalizacion);this.desgaste=Mathf.Max(0,desgaste);
        secuencias=new Key[rondas.Length][];duraciones=new float[rondas.Length];
        for(int r=0;r<rondas.Length;r++)
        {
            var ronda=rondas[r]??new RondaSincronizacion();duraciones[r]=Mathf.Max(.3f,ronda.segundosPorTecla);
            int n=Mathf.Clamp(ronda.secuencia!=null&&ronda.secuencia.Length>0?ronda.secuencia.Length:ronda.cantidad,1,5);secuencias[r]=new Key[n];
            for(int i=0;i<n;i++)
            {
                Key k=ronda.secuencia!=null&&ronda.secuencia.Length>i?ronda.secuencia[i]:permitidas[UnityEngine.Random.Range(0,permitidas.Length)];
                if(Array.IndexOf(permitidas,k)<0)k=Key.Space;
                if((ronda.secuencia==null||ronda.secuencia.Length==0)&&i>0&&k==secuencias[r][i-1])k=permitidas[(Array.IndexOf(permitidas,k)+1)%permitidas.Length];
                secuencias[r][i]=k;
            }
        }
        Restante=duraciones[0];
    }
    public Resultado Actualizar(float delta)
    {
        if(Terminado)return Resultado.Ninguno;delta=Mathf.Max(0,delta);Restante-=delta;Ventaja=Mathf.Max(0,Ventaja-desgaste*delta);
        if(Ventaja<=0){Terminado=true;return Resultado.Perdido;}
        return Restante<=0?Fallar():Resultado.Ninguno;
    }
    public Resultado Pulsar(Key tecla)
    {
        if(Terminado||Array.IndexOf(permitidas,tecla)<0)return Resultado.Ninguno;
        if(tecla!=Secuencia[Paso])return Fallar();
        Paso++;Ventaja=Mathf.Min(.96f,Ventaja+avance);Restante=TiempoTecla;
        if(Paso<Secuencia.Length)return Resultado.Acierto;
        if(Ronda+1>=secuencias.Length){Ganado=Terminado=true;return Resultado.Ganado;}
        Ronda++;Paso=0;Restante=TiempoTecla;return Resultado.RondaCompletada;
    }
    Resultado Fallar()
    {
        Ventaja=Mathf.Max(0,Ventaja-penalizacion);Restante=TiempoTecla;
        if(Ventaja<=0){Terminado=true;return Resultado.Perdido;}return Resultado.Error;
    }
}
