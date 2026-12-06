using System.Collections.Generic;
using UnityEngine;

public static class DanioCombate
{
    public static bool Golpear(VidaEnemigo vida,float dano,Vector3 direccion,bool corte=false,bool empujar=true,bool cuerpoACuerpo=true)
    {
        if(vida==null||!vida.EstaVivo()||vida.Protegido)return false;
        float antes=vida.VidaActualExacta;
        if(corte)vida.RecibirDanioPorCorte(Mathf.RoundToInt(dano),direccion);else vida.RecibirDanio(dano);
        if(vida.VidaActualExacta>=antes)return false;
        CombateCooperativo.Activa?.RegistrarImpacto(vida);
        vida.GetComponent<ResistenciaJefe>()?.RecibirImpacto(dano,cuerpoACuerpo);
        if(vida.Impacto!=null&&vida.Impacto.Bloqueado)vida.Impacto.RecibirGolpe();
        else if(empujar&&vida.TryGetComponent<EnemigoEmbestida>(out var e))e.RecibirEmpuje(direccion);
        else if(empujar&&vida.TryGetComponent<EnemigoTirador>(out var t))t.RecibirEmpuje(direccion);
        return true;
    }
    public static int Area(Vector3 origen,float radio,float dano,Vector3 direccion,bool corte=false,float empujeHorizontal=0,float elevacion=0,bool cuerpoACuerpo=true)
    {
        int n=0;var golpeados=new HashSet<VidaEnemigo>();
        foreach(var c in Physics.OverlapSphere(origen,radio,1<<6,QueryTriggerInteraction.Ignore))
        {
            var v=c.GetComponentInParent<VidaEnemigo>();if(v==null||!golpeados.Add(v))continue;
            if(Physics.Linecast(origen,c.bounds.center,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))continue;
            if(Golpear(v,dano,direccion,corte,empujeHorizontal<=0,cuerpoACuerpo))
            {
                n++;
                if(empujeHorizontal>0&&v.EstaVivo())v.Impacto?.Lanzar(direccion,empujeHorizontal,elevacion);
            }
        }
        return n;
    }
}
