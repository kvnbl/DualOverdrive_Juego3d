using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CinematicaVictoria : MonoBehaviour
{
    [Header("Tiempos de salida")]
    [SerializeField,Min(.1f)] float tiempoEnfoque=.8f;
    [SerializeField,Min(0)] float pausaAntesTeletransporte=.5f;
    [SerializeField,Min(.1f)] float duracionTeletransporte=1.4f;
    [SerializeField,Min(0)] float alturaSalida=18;
    [SerializeField,Min(0)] float retrasoFundido=.55f;
    [SerializeField,Min(.1f)] float duracionFundido=.7f;
    public bool EnCurso {get;private set;}
    public bool Completada {get;private set;}
    public bool Teletransportando {get;private set;}

    public void Iniciar(MovimientoRobot personaje)
    {
        if(EnCurso||Completada||personaje==null)return;
        EnCurso=true;Time.timeScale=1;StartCoroutine(Secuencia(personaje));
    }

    IEnumerator Secuencia(MovimientoRobot personaje)
    {
        var estado=FindFirstObjectByType<EstadoFabrica>();estado?.PrepararVictoria();
        var control=FindFirstObjectByType<ControlPersonajes>();
        var coop=control!=null?control.GetComponent<CombateCooperativo>():null;
        if(coop!=null){coop.CancelarEntradas();coop.CancelarConjunto();coop.enabled=false;}
        control?.SuspenderPartida();
        var actores=new List<MovimientoRobot>();
        foreach(var actor in FindObjectsByType<MovimientoRobot>(FindObjectsSortMode.None))
        {
            if(actor.TryGetComponent<VidaRobot>(out var vida)&&!vida.EstaVivo())continue;
            actores.Add(actor);EfectosImpacto.LiberarActor(actor.transform);actor.EstablecerInmovilizado(true);actor.enabled=false;
            if(vida!=null)vida.Protegido=true;
            if(actor.TryGetComponent<Rigidbody>(out var cuerpo)){if(!cuerpo.isKinematic){cuerpo.linearVelocity=Vector3.zero;cuerpo.angularVelocity=Vector3.zero;}cuerpo.isKinematic=true;}
            foreach(var c in actor.GetComponentsInChildren<Collider>())c.enabled=false;
            if(actor.TryGetComponent<CombateRobot>(out var combate))combate.enabled=false;
            if(actor.TryGetComponent<CombateDron>(out var disparo))disparo.enabled=false;
            if(actor.TryGetComponent<EscudoDron>(out var escudo))escudo.enabled=false;
            var anim=actor.GetComponentInChildren<Animator>();
            if(anim!=null&&anim.runtimeAnimatorController!=null)
            {
                anim.enabled=true;anim.speed=1;anim.SetBool("Moviendo",false);anim.SetBool("HaciendoDash",false);anim.SetBool("EnSuelo",true);anim.ResetTrigger("Atacar");anim.ResetTrigger("Saltar");
            }
        }
        foreach(var lienzo in FindObjectsByType<Canvas>(FindObjectsSortMode.None))lienzo.enabled=false;
        var heroe=control!=null&&actores.Contains(control.Robot)?control.Robot:personaje;
        var animador=heroe.GetComponent<CombateRobot>()?.Animador;
        if(animador==null)animador=heroe.GetComponentInChildren<Animator>();
        if(animador!=null&&animador.runtimeAnimatorController!=null&&animador.HasState(0,Animator.StringToHash("Base Layer.Victoria")))animador.CrossFade("Base Layer.Victoria",.12f);

        var posiciones=new Vector3[actores.Count];var escalas=new Vector3[actores.Count];Vector3 centro=Vector3.zero;
        for(int i=0;i<actores.Count;i++){posiciones[i]=actores[i].transform.position;escalas[i]=actores[i].transform.localScale;centro+=posiciones[i]+Vector3.up*.5f;}
        centro/=Mathf.Max(1,actores.Count);float radio=1.4f;foreach(var p in posiciones)radio=Mathf.Max(radio,Vector3.Distance(centro,p)+1.2f);
        var camara=Camera.main;var seguimiento=camara!=null?camara.GetComponent<CamaraRobot>():null;if(seguimiento!=null)seguimiento.enabled=false;
        if(camara!=null)
        {
            Vector3 frente=Vector3.ProjectOnPlane(heroe.ModeloVisual!=null?heroe.ModeloVisual.forward:heroe.ObtenerDireccion(),Vector3.up).normalized;if(frente.sqrMagnitude<.01f)frente=Vector3.forward;
            Vector3 lado=Vector3.Cross(Vector3.up,frente);float distancia=Mathf.Clamp(radio/Mathf.Tan(camara.fieldOfView*.5f*Mathf.Deg2Rad)+1.5f,6,40);
            Vector3 desde=camara.transform.position,hacia=centro+(frente+lado*.55f+Vector3.up*.35f).normalized*distancia;Quaternion giro=camara.transform.rotation,final=Quaternion.LookRotation(centro-hacia);
            for(float t=0;t<tiempoEnfoque;t+=Time.deltaTime){float f=Mathf.SmoothStep(0,1,t/tiempoEnfoque);camara.transform.SetPositionAndRotation(Vector3.Lerp(desde,hacia,f),Quaternion.Slerp(giro,final,f));yield return null;}
            camara.transform.SetPositionAndRotation(hacia,final);
        }
        yield return new WaitForSeconds(pausaAntesTeletransporte);
        Teletransportando=true;foreach(var actor in actores)EfectoTeletransporte.Emitir(actor.transform,duracionTeletransporte);
        var negro=new GameObject("Fundido final",typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));var canvas=negro.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;var grupo=negro.GetComponent<CanvasGroup>();grupo.alpha=0;
        var pantalla=new GameObject("Pantalla negra",typeof(RectTransform),typeof(Image)).GetComponent<Image>();pantalla.transform.SetParent(negro.transform,false);pantalla.color=Color.black;var rect=pantalla.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        for(float t=0;t<duracionTeletransporte;t+=Time.deltaTime)
        {
            float f=Mathf.Clamp01(t/Mathf.Max(.1f,duracionTeletransporte*.8f));
            for(int i=0;i<actores.Count;i++)if(actores[i]!=null)
            {
                actores[i].transform.position=posiciones[i]+Vector3.up*(f*f*alturaSalida);
                actores[i].transform.localScale=Vector3.Scale(escalas[i],new Vector3(Mathf.Lerp(1,.08f,f),Mathf.Lerp(1,1.6f,f),Mathf.Lerp(1,.08f,f)));
            }
            grupo.alpha=Mathf.Clamp01((t-retrasoFundido)/duracionFundido);yield return null;
        }
        for(int i=0;i<actores.Count;i++)if(actores[i]!=null){actores[i].transform.position=posiciones[i]+Vector3.up*alturaSalida;actores[i].transform.localScale=Vector3.Scale(escalas[i],new Vector3(.08f,1.6f,.08f));}
        grupo.alpha=1;Teletransportando=false;Completada=true;EnCurso=false;estado?.CompletarVictoria();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        if(MenuJuego.Instancia!=null){canvas.enabled=false;Destroy(negro);MenuJuego.Instancia.MostrarVictoria();}
        Time.timeScale=0;
    }

    void OnDestroy(){if(Completada)Cursor.visible=true;}
}
