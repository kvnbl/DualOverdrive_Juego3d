using UnityEngine;
[RequireComponent(typeof(VidaEnemigo))]
public class ResistenciaJefe : MonoBehaviour
{
    [SerializeField,Min(1)] float resistenciaMaxima=100;
    [SerializeField,Min(1)] int golpesPermitidos=12;
    [SerializeField,Min(1)] float duracionVentana=8;
    public float Actual {get;private set;}
    public float Porcentaje=>Actual/Mathf.Max(1,resistenciaMaxima);
    public bool Desprotegido=>Actual<=0&&Time.time<finVentana&&vida!=null&&vida.EstaVivo();
    public int GolpesRestantes {get;private set;}
    float finVentana,recuperarDesde,ultimoImpacto;VidaEnemigo vida;
    void Awake(){vida=GetComponent<VidaEnemigo>();Actual=resistenciaMaxima;}
    public void RecibirImpacto(float dano,bool cuerpoACuerpo)
    {
        if(!vida.EstaVivo()||vida.Protegido)return;
        if(Desprotegido){if(cuerpoACuerpo&&GolpesRestantes>0){GolpesRestantes--;if(GolpesRestantes==0)finVentana=Mathf.Min(finVentana,Time.time+.18f);}return;}
        if(Time.time<recuperarDesde)return;
        ultimoImpacto=Time.time;Actual=Mathf.Max(0,Actual-dano*(cuerpoACuerpo?3:1.5f));
        if(Actual<=0)
        {
            finVentana=Time.time+duracionVentana;GolpesRestantes=golpesPermitidos;
            GetComponent<JefeSpiderTank>()?.InterrumpirPorImpacto();
            GetComponent<EstadoImpactoEnemigo>()?.Aturdir(duracionVentana);
            EfectosCombate.Pulso(transform.position,4,new Color(1,.65f,.1f));AudioManager.Reproducir(SonidoJuego.Nucleo,transform.position);
            EfectosImpacto.Emitir("Ruptura",GetComponent<Collider>().bounds.center,Vector3.up,1.5f);
            EfectosImpacto.Acentuar(transform.position,.1f);
        }
    }
    void Update()
    {
        if(vida==null||!vida.EstaVivo())return;
        if(Actual<=0&&Time.time>=finVentana){Actual=resistenciaMaxima;recuperarDesde=Time.time+2;GetComponent<EstadoImpactoEnemigo>()?.TerminarSuspension();}
        else if(Actual>0&&Time.time-ultimoImpacto>5)Actual=Mathf.MoveTowards(Actual,resistenciaMaxima,Time.deltaTime*5);
    }
}
