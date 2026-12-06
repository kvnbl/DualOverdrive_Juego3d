using UnityEngine;

public sealed class NucleoJaula : MonoBehaviour
{
    [SerializeField,Min(.1f)] float resistencia=3;
    float acumulado;
    public float ResistenciaRestante => Mathf.Max(0,resistencia-acumulado);
    public bool RecibirImpacto(MovimientoRobot emisor,float dano)
    {
        if(emisor==null||!emisor.PuedeVolar||!emisor.EstaControlado()||dano<=0||acumulado>=resistencia)return false;
        acumulado+=dano;
        var r=GetComponent<Renderer>();if(r!=null){var b=new MaterialPropertyBlock();b.SetColor("_BaseColor",Color.Lerp(Color.cyan,Color.white,acumulado/resistencia));r.SetPropertyBlock(b);}
        if(acumulado>=resistencia) {AudioManager.Reproducir(SonidoJuego.Explosion,transform.position);GetComponentInParent<JaulaEnergia>()?.Liberar();}
        return true;
    }
}
