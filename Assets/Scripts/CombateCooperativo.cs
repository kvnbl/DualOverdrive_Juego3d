using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(400)]
[RequireComponent(typeof(ControlPersonajes))]
public class CombateCooperativo : MonoBehaviour
{
    [Header("Cargados")]
    [SerializeField,Min(.2f)] float tiempoCarga=1.1f;
    [Header("Asistencias")]
    [SerializeField,Min(1)] float recargaAsistencia=5;
    [SerializeField] bool asistenciaAutomatica=true;
    [SerializeField,Min(2)] float alcanceAsistenciaRobot=18;
    [Header("Ataque conjunto")]
    [SerializeField] GameObject prefabExplosionCooperativa;
    [SerializeField,Min(1)] float distanciaCooperativa=9;
    [SerializeField,Min(1)] int danioCooperativo=12;
    [SerializeField,Min(1)] float radioExplosion=6;
    [SerializeField,Min(.1f)] float escalaExplosionCooperativa=1.6f;
    [SerializeField,Tooltip("Ajuste en metros respecto del montaje calculado con los modelos. Y baja o sube al robot.")] Vector3 ajusteMontaje=new Vector3(0,-.65f,.25f);
    public static CombateCooperativo Activa {get;private set;}
    public bool EnAtaqueConjunto {get;private set;}
    public float EnergiaConjunta {get;private set;}
    public float RecargaRestante=>Mathf.Max(0,proximaAsistencia-Time.time);
    public float Carga=>cargando!=null?Mathf.Clamp01((Time.time-inicioCarga)/tiempoCarga):0;
    public int GolpesCombo {get;private set;}
    public float UltimoGolpe {get;private set;}
    public bool Cargando=>cargando!=null;
    public bool PreparandoAsistencia=>reservandoApoyo;
    public float CargaAsistencia=>reservandoApoyo?Mathf.Clamp01((Time.time-inicioApoyo)/.55f):0;
    public float RecargaAsistenciaManual=>control.Robot.EstaControlado()?combateDron.TiempoRecargaApoyoCargado:RecargaRestante;
    public bool AsistenciaManualLista=>AmbosVivos()&&!control.RobotAtrapado&&!EnAtaqueConjunto&&RecargaAsistenciaManual<=0;
    public float DisponibilidadAsistenciaManual=>!AmbosVivos()||control.RobotAtrapado||EnAtaqueConjunto?0:control.Robot.EstaControlado()?combateDron.DisponibilidadApoyoCargado:1-Mathf.Clamp01(RecargaRestante/Mathf.Max(1,recargaAsistencia));
    public bool ComboAereoActivo=>control!=null&&control.Robot.EstaControlado()&&control.Robot.EnComboAereo;
    string avisoAsistencia;float avisoHasta;
    public string EstadoAsistenciaManual=>Time.time<avisoHasta?avisoAsistencia:!AmbosVivos()?"R: COMPANERO CAIDO":control.RobotAtrapado?"R: ROBOT CAPTURADO":EnAtaqueConjunto?"ASISTENCIA EN ESPERA":RecargaAsistenciaManual>0?(control.Robot.EstaControlado()?"ASISTENCIA CARGADA ":"ASISTENCIA DEL ROBOT ")+RecargaAsistenciaManual.ToString("0.0")+" s":reservandoApoyo?(CargaAsistencia>=1?"SOLTAR R: ASISTENCIA CARGADA LISTA":"R: PREPARANDO ASISTENCIA CARGADA"):control.Dron.EstaControlado()?"R: ASISTENCIA DEL ROBOT LISTA":"MANTENER R: ASISTENCIA CARGADA LISTA";
    bool AvisarAsistencia(string texto){avisoAsistencia=texto;avisoHasta=Time.time+1.5f;return false;}
    ControlPersonajes control;CombateRobot combateRobot;CombateDron combateDron;SableRobot sable;
    MovimientoRobot cargando;float inicioCarga,proximaAsistencia,ultimaAsistencia;
    bool avisoCarga;
    InputAction especial;MovimientoRobot pulsando;float inicioPulsacion,inicioApoyo;bool reservandoApoyo,ataqueRobotSolicitado;
    VidaEnemigo objetivo;InputAction carga,apoyo,arma,conjunto;
    
    Rigidbody rbRobot,rbDron;bool proteccionRobot,proteccionDron;bool controlAnteriorRobot;
    Transform[] huesosMontaje;Quaternion[] rotacionesMontaje;
    void Awake()
    {
        Activa=this;control=GetComponent<ControlPersonajes>();
        combateRobot=control.Robot.GetComponent<CombateRobot>();combateDron=control.Dron.GetComponent<CombateDron>();sable=control.Robot.GetComponent<SableRobot>();
        carga=InputSystem.actions.FindAction("Player/Attack",true);especial=InputSystem.actions.FindAction("Player/Special",true);apoyo=new InputAction("Asistencia",InputActionType.Button,"<Keyboard>/r");
        arma=new InputAction("Arma",InputActionType.Button,"<Keyboard>/f");conjunto=new InputAction("Conjunto",InputActionType.Button,"<Keyboard>/x");
        rbRobot=control.Robot.GetComponent<Rigidbody>();rbDron=control.Dron.GetComponent<Rigidbody>();proximaAsistencia=Time.time+1;
    }
    void OnEnable(){arma?.Enable();conjunto?.Enable();apoyo?.Enable();Activa=this;}
    bool AmbosVivos()=>control.Robot.gameObject.activeInHierarchy&&control.Dron.gameObject.activeInHierarchy&&control.Robot.GetComponent<VidaRobot>().EstaVivo()&&control.Dron.GetComponent<VidaRobot>().EstaVivo();
    public bool BloqueaNormal(MovimientoRobot actor)=>EnAtaqueConjunto||cargando==actor;
    public bool ConsumirAtaqueRobot(){bool p=ataqueRobotSolicitado;ataqueRobotSolicitado=false;return p;}
    void Update()
    {
        if(control.PartidaTerminada||Time.timeScale<=0||MenuJuego.BloqueaEntrada){CancelarCarga();reservandoApoyo=false;ataqueRobotSolicitado=false;return;}
        if(EnAtaqueConjunto){if(!AmbosVivos()||control.RobotAtrapado)CancelarConjunto();return;}
        var actual=control.ObtenerPersonajeActual().GetComponent<MovimientoRobot>();
        if(actual!=control.Robot)reservandoApoyo=false;
        if((pulsando!=null&&(pulsando!=actual||pulsando.Inmovilizado||pulsando.EnImpulso))||(cargando!=null&&(cargando!=actual||!cargando.gameObject.activeInHierarchy||cargando.Inmovilizado||cargando.EnImpulso)))CancelarCarga();
        if(arma.WasPressedThisFrame()&&actual==control.Robot&&!control.RobotAtrapado&&!Cargando&&!combateRobot.Atacando)sable?.AlternarArma();
        if(carga.WasPressedThisFrame()&&!actual.EnImpulso&&!actual.Inmovilizado){pulsando=actual;inicioPulsacion=Time.time;if(actual==control.Dron)combateDron.SolicitarDisparoNormal();}
        if(pulsando!=null&&cargando==null&&carga.IsPressed()&&Time.time-inicioPulsacion>=.22f){cargando=pulsando;inicioCarga=inicioPulsacion;avisoCarga=false;if(actual==control.Robot)combateRobot.Interrumpir();}
        if(cargando!=null&&!avisoCarga&&Carga>=1){avisoCarga=true;AudioManager.Reproducir(SonidoJuego.CargaCompleta,cargando.transform.position);}
        if(cargando!=null)EfectosImpacto.Cargar(cargando.transform,Carga);
        if(pulsando!=null&&carga.WasReleasedThisFrame())
        {
            float valor=Carga;bool esCarga=cargando!=null;var actor=pulsando;CancelarCarga();
            if(esCarga){if(actor==control.Robot)combateRobot.IniciarCargado(valor);else combateDron.DispararCargado(valor);}
            else if(actor==control.Robot)ataqueRobotSolicitado=true;
        }
        var escudo=control.Dron.GetComponent<EscudoDron>();if(escudo!=null)escudo.Solicitar(actual==control.Dron&&especial.IsPressed());
        if(actual==control.Robot&&especial.WasPressedThisFrame()){CancelarCarga();combateRobot.SolicitarLanzamiento();}
        if(apoyo.WasPressedThisFrame()){if(actual==control.Dron){reservandoApoyo=false;IntentarAsistencia(false);}else{reservandoApoyo=true;inicioApoyo=Time.time;}}
        if(reservandoApoyo&&apoyo.WasReleasedThisFrame()){reservandoApoyo=false;IntentarAsistencia(Time.time-inicioApoyo>=.55f);}
        if(conjunto.WasPressedThisFrame())IntentarAtaqueConjunto();
        if(asistenciaAutomatica&&actual==control.Robot&&!reservandoApoyo&&!Cargando&&!combateRobot.Atacando&&Time.time>=proximaAsistencia&&Time.time-UltimoGolpe>.5f)IntentarAsistencia();
        if(GolpesCombo>0&&Time.time-UltimoGolpe>3)GolpesCombo=0;
    }
    public void RegistrarImpacto(VidaEnemigo enemigo)
    {
        objetivo=enemigo;GolpesCombo++;UltimoGolpe=Time.time;
        EnergiaConjunta=Mathf.Clamp01(EnergiaConjunta+(EnAtaqueConjunto?0:.055f));
    }
    public void VentanaCombo()
    {
        if(asistenciaAutomatica&&!reservandoApoyo&&Time.time-ultimaAsistencia>=recargaAsistencia)IntentarAsistencia();
    }
    public bool IntentarAsistencia()=>IntentarAsistencia(false,false);
    public bool IntentarAsistencia(bool fuerte)=>IntentarAsistencia(fuerte,true);
    bool IntentarAsistencia(bool fuerte,bool mostrarAviso)
    {
        bool Fallar(string mensaje)=>mostrarAviso&&AvisarAsistencia(mensaje);
        if(!AmbosVivos())return Fallar("R: COMPANERO CAIDO");
        if(control.RobotAtrapado)return Fallar("R: ROBOT CAPTURADO");
        if(EnAtaqueConjunto)return false;
        bool esCarga=fuerte&&control.Robot.EstaControlado();
        if(esCarga?combateDron.TiempoRecargaApoyoCargado>0:Time.time<proximaAsistencia)return Fallar(esCarga?"R: ASISTENCIA CARGADA RECARGANDO":"R: RECARGANDO");
        if(control.Robot.EstaControlado())
        {
            var blanco=BuscarObjetivo(control.Robot.transform.position,control.Robot.ObtenerDireccion(),20);
            if(esCarga){if(blanco==null||!combateDron.LanzarApoyoCargado(blanco))return Fallar("R: SIN OBJETIVO VISIBLE");}
            else if(!combateDron.IntentarApoyo(blanco))return false;
        }
        else
        {
            var enemigo=BuscarObjetivo(control.Dron.transform.position,Camera.main!=null?Camera.main.transform.forward:control.Dron.ObtenerDireccion(),20);
            if(enemigo==null)return Fallar("R: SIN ENEMIGOS CERCA");
            Vector3 centro=enemigo.GetComponent<Collider>().bounds.center,origen=control.Robot.GetComponent<Collider>().bounds.center;
            Vector3 punto=enemigo.GetComponent<Collider>().ClosestPoint(origen);
            if(Vector3.Distance(origen,punto)>alcanceAsistenciaRobot)return Fallar("R: ACERCA EL ROBOT");
            if(Physics.Linecast(origen,punto,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))return Fallar("R: ROBOT SIN LINEA DE TIRO");
            var golpeados=new System.Collections.Generic.HashSet<VidaEnemigo>();
            foreach(var c in Physics.OverlapSphere(centro,4,1<<6,QueryTriggerInteraction.Ignore))
            {
                var v=c.GetComponentInParent<VidaEnemigo>();if(v==null||!golpeados.Add(v)||Physics.Linecast(centro,c.bounds.center,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))continue;
                if(DanioCombate.Golpear(v,2,(c.bounds.center-origen).normalized,false,false,false)){var resistencia=v.GetComponent<ResistenciaJefe>();if(resistencia!=null)resistencia.RecibirImpacto(8,false);v.Impacto.Aturdir(1.8f);}
            }
            EfectosCombate.Pulso(centro,4,Color.cyan);var rayo=EfectosCombate.Linea(null,"Discharge",Color.cyan,.12f);rayo.useWorldSpace=true;rayo.positionCount=7;
            for(int i=0;i<7;i++)rayo.SetPosition(i,Vector3.Lerp(origen,centro,i/6f)+(i>0&&i<6?Random.insideUnitSphere*.25f:Vector3.zero));Destroy(rayo.gameObject,.3f);AudioManager.Reproducir(SonidoJuego.Energia,origen);
        }
        if(mostrarAviso)avisoHasta=0;proximaAsistencia=Time.time+recargaAsistencia;ultimaAsistencia=Time.time;return true;
    }
    static bool SueloDelante(Vector3 posicion,Vector3 dir,float distancia)=>Physics.Raycast(posicion+dir*distancia+Vector3.up*.3f,Vector3.down,2,CapasJuego.Escenario,QueryTriggerInteraction.Ignore);
    public VidaEnemigo BuscarObjetivo(Vector3 p,Vector3 frente,float alcance)
    {
        if(objetivo!=null&&objetivo.EstaVivo()&&Time.time-UltimoGolpe<1&&Vector3.Distance(objetivo.transform.position,p)<alcance&&!Physics.Linecast(p,objetivo.transform.position,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))return objetivo;
        VidaEnemigo mejor=null;float d=alcance*alcance;
        foreach(var c in Physics.OverlapSphere(p,alcance,1<<6,QueryTriggerInteraction.Ignore))
        {
            var v=c.GetComponentInParent<VidaEnemigo>();if(v==null||!v.EstaVivo())continue;Vector3 dir=c.bounds.center-p;
            if(dir.sqrMagnitude>=d||Physics.Linecast(p,c.bounds.center,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))continue;
            d=dir.sqrMagnitude;mejor=v;
        }return mejor;
    }
    public void CancelarCarga(){if(cargando!=null)EfectosImpacto.DetenerCarga(cargando.transform);cargando=null;pulsando=null;}
    public void CancelarEntradas(){CancelarCarga();reservandoApoyo=false;ataqueRobotSolicitado=false;if(control!=null)control.Dron.GetComponent<EscudoDron>()?.Solicitar(false);}
    public bool IntentarAtaqueConjunto()
    {
        if(EnergiaConjunta<.999f||EnAtaqueConjunto||!AmbosVivos()||control.RobotAtrapado||!control.Robot.EnSuelo||Vector3.Distance(rbRobot.position,rbDron.position)>5)return false;
        CancelarCarga();EnergiaConjunta=0;StartCoroutine(AtaqueConjunto());return true;
    }
    IEnumerator AtaqueConjunto()
    {
        EnAtaqueConjunto=true;controlAnteriorRobot=control.Robot.EstaControlado();control.BloqueoCambio=true;control.SeleccionarRobot(false);control.Robot.EstablecerInmovilizado(true);control.Dron.EstablecerInmovilizado(true);
        combateRobot.Interrumpir();combateDron.CancelarApoyo();proteccionRobot=control.Robot.GetComponent<VidaRobot>().Protegido;proteccionDron=control.Dron.GetComponent<VidaRobot>().Protegido;
        control.Robot.GetComponent<VidaRobot>().Protegido=control.Dron.GetComponent<VidaRobot>().Protegido=true;
        Vector3 dir=Camera.main!=null?Vector3.ProjectOnPlane(Camera.main.transform.forward,Vector3.up).normalized:control.Robot.ObtenerDireccion();
        Vector3 origen=rbRobot.position+Vector3.up*.15f;float montaje=AlturaMontaje();rbDron.isKinematic=true;rbRobot.isKinematic=true;float distancia=0;
        AudioManager.Reproducir(SonidoJuego.AtaqueCooperativo,origen);
        var huesos=new System.Collections.Generic.List<Transform>();foreach(var h in control.Robot.GetComponentsInChildren<Transform>())if(h.name.StartsWith("DEF_Arm1")||h.name.StartsWith("DEF_Arm2")||h.name.StartsWith("DEF_Leg1")||h.name.StartsWith("DEF_Leg2")||h.name.StartsWith("upperarm.")||h.name.StartsWith("lowerarm.")||h.name.StartsWith("upperleg.")||h.name.StartsWith("lowerleg."))huesos.Add(h);
        huesosMontaje=huesos.ToArray();rotacionesMontaje=new Quaternion[huesosMontaje.Length];for(int i=0;i<huesosMontaje.Length;i++)rotacionesMontaje[i]=huesosMontaje[i].localRotation;
        var arrollados=new System.Collections.Generic.HashSet<VidaEnemigo>();float proximoDisparo=0;
        for(float t=0;t<.65f&&EnAtaqueConjunto;t+=Time.fixedDeltaTime)
        {
            float paso=Mathf.Min(distanciaCooperativa-distancia,distanciaCooperativa/.65f*Time.fixedDeltaTime);
            Vector3 p=origen+dir*distancia;
            if(paso<=0||Physics.SphereCast(p,.65f,dir,out _,paso+.2f,CapasJuego.Escenario,QueryTriggerInteraction.Ignore)||!SueloDelante(p,dir,paso+1))break;
            distancia+=paso;rbDron.MovePosition(origen+dir*distancia);rbRobot.MovePosition(origen+dir*distancia+Vector3.up*montaje+Quaternion.LookRotation(dir)*ajusteMontaje);control.Robot.FijarDireccion(dir);control.Dron.FijarDireccion(dir);
            if(t>=proximoDisparo){combateDron.DispararDuranteConjunto();proximoDisparo=t+.09f;}
            foreach(var c in Physics.OverlapSphere(origen+dir*distancia,1.5f,1<<6,QueryTriggerInteraction.Ignore)){var v=c.GetComponentInParent<VidaEnemigo>();if(v!=null&&arrollados.Add(v)&&!Physics.Linecast(origen+dir*distancia,c.bounds.center,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))DanioCombate.Golpear(v,4,dir);}
            yield return new WaitForFixedUpdate();
        }
        Vector3 impacto=origen+dir*distancia+Vector3.up*.2f;
        if(EnAtaqueConjunto){DanioCombate.Area(impacto,radioExplosion,danioCooperativo,dir,false,18,5);if(prefabExplosionCooperativa!=null){var fx=Instantiate(prefabExplosionCooperativa,impacto,Quaternion.identity);fx.transform.localScale*=escalaExplosionCooperativa;Destroy(fx,5);}AudioManager.Reproducir(SonidoJuego.Explosion,impacto);}
        TerminarConjunto();
    }
    float AlturaMontaje()
    {
        Bounds Limites(MovimientoRobot actor)
        {
            var modelo=actor.ModeloVisual;
            var rs=modelo!=null?modelo.GetComponentsInChildren<Renderer>():System.Array.Empty<Renderer>();
            bool tiene=false;Bounds b=default;
            foreach(var r in rs)if(r is MeshRenderer||r is SkinnedMeshRenderer){if(!tiene){b=r.bounds;tiene=true;}else b.Encapsulate(r.bounds);}
            return tiene?b:actor.GetComponent<Collider>().bounds;
        }
        var personajes=control!=null?control:GetComponent<ControlPersonajes>();
        var robot=Limites(personajes.Robot);var dron=Limites(personajes.Dron);
        return Mathf.Max(.1f,dron.max.y-personajes.Dron.transform.position.y+personajes.Robot.transform.position.y-robot.min.y);
    }
    void TerminarConjunto()
    {
        if(!EnAtaqueConjunto)return;EnAtaqueConjunto=false;if(control==null)return;control.BloqueoCambio=false;
        if(huesosMontaje!=null)for(int i=0;i<huesosMontaje.Length;i++)if(huesosMontaje[i]!=null)huesosMontaje[i].localRotation=rotacionesMontaje[i];
        if(rbRobot!=null)rbRobot.isKinematic=false;if(rbDron!=null)rbDron.isKinematic=false;
        if(control.Robot!=null){control.Robot.EstablecerInmovilizado(false);control.Robot.GetComponent<VidaRobot>().Protegido=proteccionRobot;}
        if(control.Dron!=null){control.Dron.EstablecerInmovilizado(false);control.Dron.GetComponent<VidaRobot>().Protegido=proteccionDron;}
        if(control.Robot!=null&&control.Dron!=null&&AmbosVivos()&&!control.PartidaTerminada)control.SeleccionarRobot(controlAnteriorRobot);
    }
    public void CancelarConjunto(){StopAllCoroutines();TerminarConjunto();}
    void LateUpdate()
    {
        if(!EnAtaqueConjunto||huesosMontaje==null)return;
        for(int i=0;i<huesosMontaje.Length;i++)if(huesosMontaje[i]!=null){string n=huesosMontaje[i].name;float angulo=n.Contains("Leg1")||n.StartsWith("upperleg.")?22:n.Contains("Leg2")||n.StartsWith("lowerleg.")?-35:n.Contains("Arm1")||n.StartsWith("upperarm.")?-30:-35;huesosMontaje[i].localRotation=rotacionesMontaje[i]*Quaternion.Euler(angulo,0,0);}
    }
    void OnDisable(){reservandoApoyo=false;ataqueRobotSolicitado=false;CancelarCarga();CancelarConjunto();arma?.Disable();conjunto?.Disable();apoyo?.Disable();if(Activa==this)Activa=null;}
    void OnDestroy(){arma?.Dispose();conjunto?.Dispose();apoyo?.Dispose();}
}
