using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(600)]
[RequireComponent(typeof(VidaEnemigo))]
public class EstadoImpactoEnemigo : MonoBehaviour
{
    public enum Estado { Libre, Aturdido, Aire, Lanzado, Recuperando }
    [SerializeField] float gravedad=26,velocidadMinimaChoque=7,danioMaximoChoque=12;
    [SerializeField] GameObject explosionImpacto;
    [SerializeField,Min(.5f)] float ventanaSuspension=1.15f;
    [SerializeField,Min(1)] float alturaMaximaJefe=6.5f;
    public Estado Actual {get;private set;}
    public bool Bloqueado=>Actual!=Estado.Libre;
    public bool EnAire=>Actual==Estado.Aire;
    public bool Suspendido=>EnAire&&llegoALaAltura;
    public float AlturaElevacion {get;private set;}
    public bool PuedeLanzarse=>resistencia==null||resistencia.Desprotegido;
    public bool PuedeElevarse=>PuedeLanzarse&&!EnAire&&Actual!=Estado.Lanzado&&Actual!=Estado.Recuperando&&Time.time>=proximaElevacion;
    float proximaElevacion;
    VidaEnemigo vida;Rigidbody cuerpo;Collider colision;ResistenciaJefe resistencia;
    Transform modelo;Animator animador;float ritmoAnimacion;Quaternion rotacionModelo;bool guardado,cinematico,gravedadOriginal,impactoGastado;
    RigidbodyConstraints restricciones;float inicio,fin,suspension,velocidadPrevia,girarHasta,anguloGiro;Vector3 ejeGiro=Vector3.right;
    bool llegoALaAltura;
    readonly List<Collider> jugadoresIgnorados=new List<Collider>();
    void SepararDelJugador()
    {
        if(resistencia==null||colision==null)return;
        foreach(var actor in FindObjectsByType<MovimientoRobot>(FindObjectsSortMode.None))foreach(var c in actor.GetComponentsInChildren<Collider>())if(!c.isTrigger&&!jugadoresIgnorados.Contains(c)){Physics.IgnoreCollision(colision,c,true);jugadoresIgnorados.Add(c);}
    }
    void RestaurarColisiones(bool forzar=false)
    {
        if(!forzar&&Bloqueado)return;
        for(int i=jugadoresIgnorados.Count-1;i>=0;i--){var c=jugadoresIgnorados[i];if(c==null||colision==null){jugadoresIgnorados.RemoveAt(i);continue;}if(forzar||!colision.bounds.Intersects(c.bounds)){Physics.IgnoreCollision(colision,c,false);jugadoresIgnorados.RemoveAt(i);}}
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ConfigurarColisiones()=>Physics.IgnoreLayerCollision(6,6,true);
    void Awake(){vida=GetComponent<VidaEnemigo>();cuerpo=GetComponent<Rigidbody>();colision=GetComponent<Collider>();resistencia=GetComponent<ResistenciaJefe>();}
    public static bool ComboEnCurso=>CombateCooperativo.Activa!=null&&CombateCooperativo.Activa.ComboAereoActivo;
    public static bool ImpideActuar(Component actor)=>(actor.TryGetComponent<EstadoImpactoEnemigo>(out var r)&&r.Bloqueado)||ComboEnCurso;
    public static void FrenarSiLibre(Component actor){if(actor.TryGetComponent<EstadoImpactoEnemigo>(out var r)&&r.Bloqueado)return;if(actor.TryGetComponent<Rigidbody>(out var rb)&&!rb.isKinematic)rb.linearVelocity=Vector3.up*rb.linearVelocity.y;}
    void Guardar()
    {
        if(guardado)return;if(cuerpo==null)cuerpo=GetComponent<Rigidbody>();if(resistencia==null)resistencia=GetComponent<ResistenciaJefe>();
        SepararDelJugador();
        guardado=true;inicio=Time.time;
        if(cuerpo!=null){cinematico=cuerpo.isKinematic;gravedadOriginal=cuerpo.useGravity;restricciones=cuerpo.constraints;cuerpo.isKinematic=false;cuerpo.constraints=RigidbodyConstraints.FreezeRotation;cuerpo.useGravity=true;}
        var anim=GetComponentInChildren<Animator>();modelo=anim!=null?anim.transform:null;animador=anim;if(animador!=null){ritmoAnimacion=animador.speed;animador.speed=0;}
        if(modelo==null)foreach(var t in GetComponentsInChildren<Transform>())if(t.name=="SpiderTankVisual"||t.name=="Visual"){modelo=t;break;}
        if(modelo==null){var r=GetComponentInChildren<MeshRenderer>();if(r!=null&&r.transform!=transform)modelo=r.transform;}
        if(modelo!=null)rotacionModelo=modelo.localRotation;
        GetComponent<JefeSpiderTank>()?.InterrumpirPorImpacto();
    }
    public bool Elevar(Vector3 direccion,float altura=4)
    {
        if(cuerpo==null)cuerpo=GetComponent<Rigidbody>();
        if(resistencia==null)resistencia=GetComponent<ResistenciaJefe>();
        if(!vida.EstaVivo()||vida.Protegido||!PuedeElevarse||cuerpo==null)return false;
        Guardar();Actual=Estado.Aire;impactoGastado=false;fin=Time.time+8;llegoALaAltura=false;girarHasta=0;anguloGiro=0;cuerpo.useGravity=true;
        if(resistencia!=null)altura=Mathf.Min(altura,alturaMaximaJefe);
        if(colision!=null&&Physics.BoxCast(colision.bounds.center,colision.bounds.extents*.85f,Vector3.up,out var techo,Quaternion.identity,altura,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))altura=Mathf.Max(.3f,techo.distance-.2f);
        AlturaElevacion=altura;suspension=Time.time+Mathf.Sqrt(2*altura/gravedad)+ventanaSuspension;
        cuerpo.linearVelocity=Vector3.ProjectOnPlane(direccion,Vector3.up).normalized*1.5f+Vector3.up*Mathf.Sqrt(2*gravedad*altura);
        ejeGiro=Vector3.Cross(Vector3.up,direccion).normalized;return true;
    }
    public void RecibirGolpe(bool fuerte=false)
    {
        if(!vida.EstaVivo()||!EnAire)return;
        suspension=Mathf.Max(suspension,Time.time+ventanaSuspension);girarHasta=Time.time+.25f;
        if(cuerpo!=null)cuerpo.linearVelocity=new Vector3(0,llegoALaAltura?0:Mathf.Max(0,cuerpo.linearVelocity.y),0);
    }
    public bool Lanzar(Vector3 direccion,float fuerza=16,float elevacion=3)
    {
        if(cuerpo==null)cuerpo=GetComponent<Rigidbody>();
        if(resistencia==null)resistencia=GetComponent<ResistenciaJefe>();
        if(!vida.EstaVivo()||vida.Protegido||!PuedeLanzarse||cuerpo==null)return false;
        Guardar();Actual=Estado.Lanzado;impactoGastado=false;fin=Time.time+3;suspension=0;girarHasta=0;cuerpo.useGravity=true;if(modelo!=null)modelo.localRotation=rotacionModelo;
        if(resistencia!=null)fuerza*=.65f;
        cuerpo.linearVelocity=Vector3.ProjectOnPlane(direccion,Vector3.up).normalized*fuerza+Vector3.up*elevacion;
        ejeGiro=Vector3.Cross(Vector3.up,direccion).normalized;return true;
    }
    public bool Aturdir(float segundos)
    {
        if(resistencia==null)resistencia=GetComponent<ResistenciaJefe>();
        if(!vida.EstaVivo()||vida.Protegido||(resistencia!=null&&!resistencia.Desprotegido))return false;
        if(EnAire){RecibirGolpe(true);return true;}
        Guardar();Actual=Estado.Aturdido;fin=Time.time+segundos;if(cuerpo!=null)cuerpo.linearVelocity=Vector3.zero;return true;
    }
    void FixedUpdate()
    {
        RestaurarColisiones();
        if(!Bloqueado||cuerpo==null||!vida.EstaVivo())return;
        velocidadPrevia=cuerpo.linearVelocity.magnitude;
        if(Actual==Estado.Aire)
        {
            if(!llegoALaAltura&&cuerpo.linearVelocity.y<=gravedad*Time.fixedDeltaTime){llegoALaAltura=true;cuerpo.useGravity=false;cuerpo.linearVelocity=Vector3.zero;}
            if(llegoALaAltura){cuerpo.linearVelocity=Vector3.zero;if(Time.time>=suspension)TerminarSuspension();}
            else cuerpo.AddForce(Vector3.down*Mathf.Max(0,gravedad-Mathf.Abs(Physics.gravity.y)),ForceMode.Acceleration);
        }
        else if(Actual==Estado.Lanzado)cuerpo.AddForce(Vector3.down*Mathf.Max(0,gravedad-Mathf.Abs(Physics.gravity.y)),ForceMode.Acceleration);
        if(Time.time>=fin)
        {
            if(Actual==Estado.Aire)TerminarSuspension();
            else if(Actual==Estado.Lanzado){if(EnSuelo())Recuperar();else fin=Time.time+.3f;}
            else if(Actual==Estado.Recuperando&&!EnSuelo()&&GetComponent<EnemigoVolador>()==null)fin=Time.time+.1f;
            else Restaurar();
        }
        if((Actual==Estado.Aire||Actual==Estado.Lanzado)&&Time.time-inicio>.3f&&cuerpo.linearVelocity.y<=0&&EnSuelo())Recuperar();
    }
    bool EnSuelo()=>colision!=null&&Physics.Raycast(colision.bounds.center,Vector3.down,colision.bounds.extents.y+.15f,CapasJuego.Escenario,QueryTriggerInteraction.Ignore);
    void LateUpdate()
    {
        if(modelo==null||!Bloqueado)return;
        if(EnSuelo()){girarHasta=0;anguloGiro=0;modelo.localRotation=rotacionModelo;return;}
        if(EnAire&&Time.time<girarHasta){anguloGiro+=Time.deltaTime*1440;modelo.localRotation=Quaternion.AngleAxis(anguloGiro,ejeGiro)*rotacionModelo;}
    }
    public void TerminarSuspension(){if(EnAire){Actual=Estado.Lanzado;impactoGastado=true;fin=Time.time+3;suspension=0;girarHasta=0;llegoALaAltura=false;if(cuerpo!=null){cuerpo.useGravity=true;cuerpo.linearVelocity=Vector3.zero;}if(modelo!=null)modelo.localRotation=rotacionModelo;}}
    void OnCollisionEnter(Collision c)
    {
        if(!vida.EstaVivo()||!Bloqueado)return;
        float rapidez=Mathf.Max(velocidadPrevia,c.relativeVelocity.magnitude);
        bool escenario=(CapasJuego.Escenario&(1<<c.gameObject.layer))!=0;
        var otro=c.collider.GetComponentInParent<VidaEnemigo>();
        if(Actual==Estado.Lanzado&&!impactoGastado&&Time.time-inicio>.08f&&rapidez>=velocidadMinimaChoque&&(escenario||otro!=null))
        {
            var p=c.contactCount>0?c.GetContact(0).point:transform.position;
            ResolverChoque(p,rapidez,otro);
        }
        else if((Actual==Estado.Aire||Actual==Estado.Lanzado)&&Time.time-inicio>.3f&&escenario&&cuerpo.linearVelocity.y<=.2f)
            foreach(var contacto in c.contacts)if(contacto.normal.y>.55f){Recuperar();break;}
    }
    void ResolverChoque(Vector3 p,float rapidez,VidaEnemigo otro=null)
    {
        if(Actual!=Estado.Lanzado||impactoGastado||rapidez<velocidadMinimaChoque)return;
        impactoGastado=true;float dano=Mathf.Clamp((rapidez-velocidadMinimaChoque)*.9f+3,3,danioMaximoChoque);
        if(otro!=null&&otro!=vida){DanioCombate.Golpear(otro,dano,cuerpo.linearVelocity.normalized);otro.Impacto?.Lanzar(cuerpo.linearVelocity.normalized,5,2);}vida.RecibirDanio(dano);EfectosCombate.Explosion(p,explosionImpacto,.65f);AudioManager.Reproducir(SonidoJuego.Explosion,p,.65f);if(vida.EstaVivo())Recuperar();
    }
    void Recuperar(){if(!vida.EstaVivo())return;proximaElevacion=Time.time+.7f;Actual=Estado.Recuperando;fin=Time.time+.4f;if(cuerpo!=null)cuerpo.linearVelocity=new Vector3(0,Mathf.Min(0,cuerpo.linearVelocity.y),0);if(modelo!=null)modelo.localRotation=rotacionModelo;}
    public void Restaurar()
    {
        Actual=Estado.Libre;if(!guardado)return;guardado=false;
        if(modelo!=null)modelo.localRotation=rotacionModelo;
        if(animador!=null)animador.speed=ritmoAnimacion;
        if(cuerpo!=null&&vida!=null&&vida.EstaVivo()){if(!cuerpo.isKinematic)cuerpo.linearVelocity=Vector3.zero;cuerpo.constraints=restricciones;cuerpo.useGravity=gravedadOriginal;cuerpo.isKinematic=cinematico;}
    }
    void OnDisable(){Restaurar();RestaurarColisiones(true);}
}
