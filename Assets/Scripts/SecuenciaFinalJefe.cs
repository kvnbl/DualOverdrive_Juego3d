using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-250)]
public sealed class SecuenciaFinalJefe : MonoBehaviour
{
    public enum Etapa { Esperando, Averia, Ruptura, Salto, CargaJefe, Overdrive, Choque, Destruccion, Retorno, Exploracion, Derrota, Completada, TrasladoNucleo }
    [Header("Activacion")]
    [SerializeField,Range(.01f,.4f)] float vidaRestante=.12f;
    [SerializeField] bool recuperarCompaneroCaido=true;
    [SerializeField] ControlPersonajes control;
    [Header("Posiciones: mover estos objetos en Scene")]
    [SerializeField] Transform destinoJefe,posicionRobot,posicionDron,destinoNucleo,puntoReintento;
    [Header("Camara y tomas")]
    [SerializeField] Camera camaraCinematica;
    [SerializeField] TomaCinematica tomaJefe,tomaSalto,tomaCargaJefe,tomaEquipo,tomaChoque,tomaRetorno;
    [Header("Llegada del nucleo")]
    [SerializeField] Transform origenNucleo;
    [SerializeField] TomaCinematica tomaNucleo;
    [SerializeField] bool seguirNucleo=true;
    [SerializeField,Min(.3f)] float tiempoVueloNucleo=3.2f;
    [SerializeField,Min(0)] float alturaVueloNucleo=12,pausaLlegadaNucleo=.6f;
    [SerializeField] Transform referenciaJefe;
    [SerializeField] InterfazFinalJefe interfaz;
    [Header("Paredes y techo")]
    [SerializeField] GameObject[] piezasSala=Array.Empty<GameObject>();
    [SerializeField] GameObject[] detallesOcultar=Array.Empty<GameObject>();
    [Tooltip("Colliders sin Renderer que cierran los bordes cuando desaparece la sala.")]
    [SerializeField] GameObject limitesSeguridad;
    [SerializeField,Range(1,50)] int maximoEscombros=24;
    [SerializeField,Min(0)] float fuerzaEscombros=13,elevacionEscombros=10;
    [SerializeField,Min(.5f)] float vidaEscombros=4;
    [SerializeField,Min(0),Tooltip("Velocidad de giro en grados por segundo.")] float giroEscombros=70;
    [Header("Ritmo")]
    [SerializeField,Min(.1f)] float tiempoAveria=1.8f,tiempoRuptura=1.5f,tiempoSalto=2.2f,alturaSalto=13,tiempoAterrizaje=.8f;
    [SerializeField,Min(.1f)] float tiempoCargaJefe=3,tiempoOverdrive=2.5f,tiempoBlanco=2.5f,tiempoRetorno=1.4f,esperaDerrota=3;
    [Header("QTE: WASD y espacio")]
    [SerializeField] RondaSincronizacion[] rondas={new RondaSincronizacion(),new RondaSincronizacion{cantidad=4,segundosPorTecla=1.5f},new RondaSincronizacion{cantidad=5,segundosPorTecla=1.4f},new RondaSincronizacion{cantidad=5,segundosPorTecla=1.3f},new RondaSincronizacion{cantidad=5,segundosPorTecla=1.2f}};
    [SerializeField,Range(.01f,.15f)] float avancePorAcierto=.024f;
    [SerializeField,Min(0)] float pausaEntreRondas=.7f;
    [SerializeField,Range(.02f,.4f)] float retrocesoPorError=.12f;
    [SerializeField,Range(0,.04f)] float perdidaPorSegundo=.004f;
    [Header("Energia")]
    [SerializeField,ColorUsage(true,true)] Color colorJefe=new Color(2.5f,.025f,.015f,1),colorDron=new Color(1.5f,.06f,3,1);
    [SerializeField,Min(.2f)] float anchoLaser=1.6f,tamanoChoque=2.2f;
    [Header("Efectos: prefabs intercambiables")]
    [SerializeField] GameObject chispas,humo,polvo,electricidad,explosion,prefabNucleo;
    [SerializeField,Min(.01f)] float escalaHumoJefe=2,escalaChispasJefe=2.5f;
    [SerializeField] Vector3 posicionHumoJefe=new Vector3(0,2,0),posicionChispasJefe=new Vector3(0,2,0);
    [SerializeField] Vector3 rotacionHumoJefe,rotacionChispasJefe;
    [SerializeField,Min(.2f)] float escalaExplosionFinal=6;
    [Header("Sonidos")]
    [SerializeField] AudioClip sonidoRuptura,sonidoSalto,sonidoCargaJefe,sonidoOverdrive,sonidoLaserJefe,sonidoLaserDron,sonidoChoque,sonidoAcierto,sonidoError,sonidoExplosion;
    [SerializeField,Range(0,1)] float volumenEfectos=.85f;
    public static SecuenciaFinalJefe Activa {get;private set;}
    public Etapa Actual {get;private set;}
    public bool BloqueaControl {get;private set;}
    public RetoSincronizacion Reto {get;private set;}
    public float VentajaVisual {get;private set;}=.5f;
    public bool Disponible=>control!=null&&destinoJefe!=null&&posicionRobot!=null&&posicionDron!=null&&destinoNucleo!=null&&camaraCinematica!=null;
    JefeSpiderTank jefe;Camera camaraJuego;CamaraRobot seguimiento;AudioListener oyenteJuego,oyenteCine;bool camaraJuegoActiva,seguimientoActivo;
    readonly Dictionary<Canvas,bool> lienzos=new Dictionary<Canvas,bool>();
    readonly Dictionary<Behaviour,bool> comportamientos=new Dictionary<Behaviour,bool>();
    readonly Dictionary<Rigidbody,bool> cuerpos=new Dictionary<Rigidbody,bool>();
    readonly Dictionary<VidaRobot,bool> protecciones=new Dictionary<VidaRobot,bool>();
    readonly Dictionary<Animator,float> animadores=new Dictionary<Animator,float>();
    readonly Dictionary<Animator,AnimatorCullingMode> modosAnimacion=new Dictionary<Animator,AnimatorCullingMode>();
    readonly List<GameObject> efectosActivos=new List<GameObject>();readonly List<AudioSource> bucles=new List<AudioSource>();
    Transform emisorJefe,emisorDron,esferaJefe,esferaDron,contacto;
    RayoEnergiaFinal rayoJefe,rayoDron,transferencia;GameObject contenedor;NucleoVictoria nucleo;
    const string ProgresoFinal="cierre-jefe";
    bool rayosActivos;float escalaJefe,escalaDron,siguienteRonda;
    Vector3 inicioSeguimientoNucleo,camaraInicioNucleo;
    void Awake(){Activa=this;if(control==null)control=FindFirstObjectByType<ControlPersonajes>();if(interfaz==null){var g=new GameObject("Interfaz final");g.transform.SetParent(transform,false);interfaz=g.AddComponent<InterfazFinalJefe>();interfaz.Construir();}camaraCinematica?.gameObject.SetActive(true);if(camaraCinematica!=null)camaraCinematica.enabled=false;}
    void Start()
    {
        if(limitesSeguridad!=null)limitesSeguridad.SetActive(false);
        var progreso=ProgresoNivelFabrica.ObtenerParaEscena(gameObject.scene);
        if(!Disponible||!progreso.MecanismoResuelto(ProgresoFinal))return;
        // La sala ganada y el nucleo pendiente se restauran juntos tras una muerte.
        referenciaJefe?.GetComponentInParent<SpawnerSala>()?.RestaurarCompletada();
        foreach(var g in piezasSala)if(g!=null)g.SetActive(false);
        foreach(var g in detallesOcultar)if(g!=null)g.SetActive(false);
        if(limitesSeguridad!=null)limitesSeguridad.SetActive(true);
        Actual=Etapa.Exploracion;CrearNucleo(true);AudioManager.DesvanecerMusicaFinal(.2f);
    }
    public void RegistrarJefe(JefeSpiderTank nuevo){if(Actual==Etapa.Esperando&&nuevo!=null&&nuevo.gameObject.scene==gameObject.scene)jefe=nuevo;}
    public bool IntentarIniciar(JefeSpiderTank candidato,float vidaDespues)
    {
        if(Actual!=Etapa.Esperando||!Disponible||candidato==null||!candidato.Activo||candidato.Derrotado||vidaDespues>candidato.GetComponent<VidaEnemigo>().ObtenerVidaMaxima()*vidaRestante)return false;
        if(!recuperarCompaneroCaido&&(!control.Robot.GetComponent<VidaRobot>().EstaVivo()||!control.Dron.GetComponent<VidaRobot>().EstaVivo()))return false;
        jefe=candidato;Actual=Etapa.Averia;BloqueaControl=true;StartCoroutine(Secuencia());return true;
    }
    IEnumerator Secuencia()
    {
        Preparar();yield return MoverCamara(tomaJefe);
        Efecto(chispas,jefe.transform.position+jefe.transform.rotation*posicionChispasJefe,escalaChispasJefe,jefe.transform,jefe.transform.rotation*Quaternion.Euler(rotacionChispasJefe));Efecto(humo,jefe.transform.position+jefe.transform.rotation*posicionHumoJefe,escalaHumoJefe,jefe.transform,jefe.transform.rotation*Quaternion.Euler(rotacionHumoJefe));
        yield return new WaitForSeconds(tiempoAveria);
        Actual=Etapa.Ruptura;Sonar(sonidoRuptura,jefe.transform.position);EscombrosFinal.Expulsar(piezasSala,jefe.transform.position,contenedor.transform,maximoEscombros,fuerzaEscombros,elevacionEscombros,vidaEscombros,polvo,giroEscombros);foreach(var g in detallesOcultar)if(g!=null)g.SetActive(false);
        if(limitesSeguridad!=null)limitesSeguridad.SetActive(true);
        yield return new WaitForSeconds(tiempoRuptura);yield return MoverCamara(tomaSalto);Actual=Etapa.Salto;
        Vector3 inicio=jefe.transform.position;Quaternion rotacion=jefe.transform.rotation;
        for(float t=0;t<tiempoSalto;t+=Time.deltaTime){float f=Mathf.Clamp01(t/tiempoSalto);jefe.transform.position=Vector3.Lerp(inicio,destinoJefe.position,f)+Vector3.up*Mathf.Sin(f*Mathf.PI)*alturaSalto;jefe.transform.rotation=Quaternion.Slerp(rotacion,destinoJefe.rotation,Mathf.SmoothStep(0,1,f));yield return null;}
        jefe.transform.SetPositionAndRotation(destinoJefe.position,destinoJefe.rotation);Sonar(sonidoSalto,destinoJefe.position);Efecto(polvo,destinoJefe.position,5);yield return new WaitForSeconds(tiempoAterrizaje);
        Actual=Etapa.CargaJefe;yield return MoverCamara(tomaCargaJefe);PrepararRayos();Sonar(sonidoCargaJefe,emisorJefe.position);
        for(float t=0;t<tiempoCargaJefe;t+=Time.deltaTime){escalaJefe=Mathf.Lerp(.1f,3.2f,t/tiempoCargaJefe);yield return null;}escalaJefe=3.2f;
        Actual=Etapa.Overdrive;yield return MoverCamara(tomaEquipo);interfaz.Titulo("MODO OVERDRIVE");Sonar(sonidoOverdrive,control.Dron.transform.position);
        Efecto(electricidad,control.Robot.transform.position,.95f,control.Robot.transform);Efecto(electricidad,control.Dron.transform.position,.65f,control.Dron.transform);PrepararPose();
        for(float t=0;t<tiempoOverdrive;t+=Time.deltaTime){escalaDron=Mathf.Lerp(.1f,2.6f,t/tiempoOverdrive);yield return null;}escalaDron=2.6f;
        yield return MoverCamara(tomaChoque);Sonar(sonidoLaserJefe,emisorJefe.position);Sonar(sonidoLaserDron,emisorDron.position);var bucle=AudioManager.CrearBucle(sonidoChoque,transform,.65f);if(bucle!=null)bucles.Add(bucle);
        rayosActivos=true;Actual=Etapa.Choque;Reto=new RetoSincronizacion(rondas,avancePorAcierto,retrocesoPorError,perdidaPorSegundo);VentajaVisual=.5f;
        while(!Reto.Terminado)
        {
            if(Time.timeScale>0)
            {
                bool esperando=Time.time<siguienteRonda;
                if(!esperando)Resolver(Reto.Actualizar(Time.deltaTime));var k=Keyboard.current;
                if(!esperando&&k!=null&&!Reto.Terminado){int n=0;Key tecla=Key.None;foreach(var a in new[]{Key.W,Key.A,Key.S,Key.D,Key.Space})if(k[a].wasPressedThisFrame){n++;tecla=a;}if(n>1){Key incorrecta=Reto.Secuencia[Reto.Paso]==Key.W?Key.A:Key.W;ProcesarTeclaQte(incorrecta);}else if(n==1)ProcesarTeclaQte(tecla);}
                VentajaVisual=Mathf.MoveTowards(VentajaVisual,Reto.Ventaja,Time.deltaTime*.55f);interfaz.ActualizarReto(Reto);
                if(Time.time<siguienteRonda){interfaz.Titulo("SINCRONIZADO");interfaz.Ayuda("PREPARATE PARA LA SIGUIENTE SECUENCIA");}
            }
            yield return null;
        }
        interfaz.OcultarReto();interfaz.Ayuda("");
        float desde=VentajaVisual;for(float t=0;t<.8f;t+=Time.deltaTime){VentajaVisual=Mathf.Lerp(desde,Reto.Ganado?1:0,t/.8f);yield return null;}VentajaVisual=Reto.Ganado?1:0;
        DetenerBucles();rayosActivos=false;rayoJefe.Mostrar(false);rayoDron.Mostrar(false);transferencia.Mostrar(false);contacto.gameObject.SetActive(false);esferaJefe.gameObject.SetActive(false);esferaDron.gameObject.SetActive(false);
        if(Reto.Ganado)yield return Ganar();else yield return Perder();
    }
    void Preparar()
    {
        Time.timeScale=1;contenedor=new GameObject("Efectos finales");
        control.GetComponent<CombateCooperativo>()?.CancelarConjunto();control.GetComponent<CombateCooperativo>()?.CancelarEntradas();jefe.PrepararFaseFinal();control.EstablecerRobotAtrapado(false);
        control.SeleccionarRobot(true);
        foreach(var a in new[]{control.Robot,control.Dron})
        {
            var vida=a.GetComponent<VidaRobot>();if(!vida.EstaVivo())vida.Reanimar();protecciones[vida]=vida.Protegido;vida.Protegido=true;EfectosImpacto.LiberarActor(a.transform);a.EstablecerInmovilizado(true);
            foreach(var b in a.GetComponents<Behaviour>())if(b is MovimientoRobot||b is CombateRobot||b is CombateDron||b is EscudoDron){comportamientos[b]=b.enabled;b.enabled=false;}
            var rb=a.GetComponent<Rigidbody>();cuerpos[rb]=rb.isKinematic;if(!rb.isKinematic){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}rb.isKinematic=true;
            foreach(var anim in a.GetComponentsInChildren<Animator>(true))if(anim.runtimeAnimatorController!=null)
            {
                animadores[anim]=anim.speed;modosAnimacion[anim]=anim.cullingMode;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                anim.Rebind();anim.Update(0);anim.speed=0;
            }
        }
        control.OcultarIndicadores();comportamientos[control]=control.enabled;control.enabled=false;
        var coop=control.GetComponent<CombateCooperativo>();if(coop!=null){comportamientos[coop]=coop.enabled;coop.enabled=false;}
        Colocar(control.Robot,posicionRobot);Colocar(control.Dron,posicionDron);
        foreach(var enemigo in FindObjectsByType<VidaEnemigo>(FindObjectsSortMode.None))if(enemigo.gameObject!=jefe.gameObject){if(enemigo.TryGetComponent<Rigidbody>(out var rb)){cuerpos[rb]=rb.isKinematic;if(!rb.isKinematic)rb.linearVelocity=Vector3.zero;rb.isKinematic=true;}foreach(var b in enemigo.GetComponents<Behaviour>())if(b is EnemigoTirador||b is EnemigoVolador||b is EnemigoEmbestida){comportamientos[b]=b.enabled;b.enabled=false;}}
        foreach(var p in FindObjectsByType<ProyectilEnemigo>(FindObjectsSortMode.None))Destroy(p.gameObject);foreach(var p in FindObjectsByType<ProyectilDron>(FindObjectsSortMode.None))Destroy(p.gameObject);foreach(var p in FindObjectsByType<ProyectilApoyo>(FindObjectsSortMode.None))Destroy(p.gameObject);
        OcultarHud();interfaz.Mostrar(true);interfaz.Bandas(true);camaraJuego=Camera.main;seguimiento=camaraJuego!=null?camaraJuego.GetComponent<CamaraRobot>():null;
        if(camaraJuego!=null){camaraJuegoActiva=camaraJuego.enabled;camaraCinematica.transform.SetPositionAndRotation(camaraJuego.transform.position,camaraJuego.transform.rotation);camaraCinematica.fieldOfView=camaraJuego.fieldOfView;oyenteJuego=camaraJuego.GetComponent<AudioListener>();if(oyenteJuego!=null)oyenteJuego.enabled=false;camaraJuego.enabled=false;camaraJuego.tag="Untagged";}
        if(seguimiento!=null){seguimientoActivo=seguimiento.enabled;seguimiento.enabled=false;}
        oyenteCine=camaraCinematica.GetComponent<AudioListener>();if(oyenteCine!=null)oyenteCine.enabled=true;camaraCinematica.tag="MainCamera";camaraCinematica.enabled=true;Cursor.visible=false;
    }
    static void Colocar(MovimientoRobot a,Transform punto){a.transform.SetPositionAndRotation(punto.position,punto.rotation);var rb=a.GetComponent<Rigidbody>();rb.position=punto.position;rb.rotation=punto.rotation;a.FijarDireccion(punto.forward);if(a.ModeloVisual!=null)a.ModeloVisual.rotation=punto.rotation;}
    void PrepararRayos()
    {
        emisorJefe=jefe.BocaCanon;if(emisorJefe==null)emisorJefe=jefe.transform;
        var origen=new GameObject("Emisor dron").transform;origen.SetParent(control.Dron.transform,false);origen.localPosition=Vector3.forward*.7f;emisorDron=origen;
        esferaJefe=CrearEsfera("Carga roja",emisorJefe,colorJefe);esferaDron=CrearEsfera("Carga morada",emisorDron,colorDron);
        contacto=CrearEsfera("Contacto",contenedor.transform,Color.Lerp(colorJefe,colorDron,.5f));contacto.gameObject.SetActive(false);
        if(electricidad!=null){var fx=Instantiate(electricidad,contacto,false);fx.transform.localScale=Vector3.one*.55f;}
        rayoJefe=RayoEnergiaFinal.Crear(contenedor.transform,colorJefe,anchoLaser);rayoDron=RayoEnergiaFinal.Crear(contenedor.transform,colorDron,anchoLaser);
        transferencia=RayoEnergiaFinal.Crear(contenedor.transform,colorDron,.18f);
    }
    Transform CrearEsfera(string nombre,Transform padre,Color color)
    {
        var raiz=new GameObject(nombre).transform;raiz.SetParent(padre,false);var n=RayoEnergiaFinal.Pieza(raiz,"Nucleo",PrimitiveType.Sphere,"FaseFinal/NucleoEnergia",new Color(3,3,3));n.localScale=Vector3.one*.5f;
        var e=RayoEnergiaFinal.Pieza(raiz,"Energia",PrimitiveType.Sphere,"FaseFinal/Energia",color);e.localScale=Vector3.one;
        var h=RayoEnergiaFinal.Pieza(raiz,"Resplandor",PrimitiveType.Quad,"FaseFinal/Resplandor",color);h.localScale=Vector3.one*2.3f;raiz.localScale=Vector3.one*.05f;return raiz;
    }
    void LateUpdate()
    {
        if(Actual==Etapa.TrasladoNucleo&&seguirNucleo&&nucleo!=null&&nucleo.EnVuelo)camaraCinematica.transform.position=camaraInicioNucleo+nucleo.transform.position-inicioSeguimientoNucleo;
        if(Actual==Etapa.Overdrive||Actual==Etapa.Choque)PrepararPose();
        if(esferaJefe!=null){esferaJefe.localScale=Vector3.one*Mathf.Max(.05f,escalaJefe);OrientarHalo(esferaJefe);}
        if(esferaDron!=null){esferaDron.localScale=Vector3.one*Mathf.Max(.05f,escalaDron);OrientarHalo(esferaDron);}
        if(transferencia!=null&&(Actual==Etapa.Overdrive||Actual==Etapa.Choque))transferencia.Actualizar(control.Robot.GetComponent<Collider>().bounds.center+Vector3.up*.3f,control.Dron.GetComponent<Collider>().bounds.center);
        if(!rayosActivos||emisorJefe==null||emisorDron==null)return;
        Vector3 punto=Vector3.Lerp(emisorDron.position,emisorJefe.position,VentajaVisual);contacto.gameObject.SetActive(true);contacto.position=punto;contacto.localScale=Vector3.one*tamanoChoque*(1+Mathf.Sin(Time.time*36)*.06f);OrientarHalo(contacto);
        rayoJefe.Actualizar(emisorJefe.position,punto);rayoDron.Actualizar(emisorDron.position,punto);
    }
    void OrientarHalo(Transform esfera){var h=esfera.Find("Resplandor");if(h!=null&&camaraCinematica!=null)h.rotation=camaraCinematica.transform.rotation;}
    void PrepararPose()
    {
        var anim=control.Robot.GetComponentInChildren<Animator>();if(anim==null)return;Vector3 objetivo=control.Dron.transform.position;
        foreach(var h in anim.GetComponentsInChildren<Transform>())if(h.name=="DEF_Arm1.L"||h.name=="DEF_Arm1.R"||h.name=="upperarm.l"||h.name=="upperarm.r")if(h.childCount>0){Vector3 dir=h.GetChild(0).position-h.position;if(dir.sqrMagnitude>.001f)h.rotation=Quaternion.FromToRotation(dir,objetivo-h.position)*h.rotation;}
    }
    void Resolver(RetoSincronizacion.Resultado r)
    {
        if(r==RetoSincronizacion.Resultado.RondaCompletada)siguienteRonda=Time.time+pausaEntreRondas;
        if(r==RetoSincronizacion.Resultado.Error||r==RetoSincronizacion.Resultado.Perdido){interfaz.Error();Sonar(sonidoError,control.Dron.transform.position);}
        else if(r!=RetoSincronizacion.Resultado.Ninguno)Sonar(sonidoAcierto,control.Dron.transform.position);
    }
    public void ProcesarTeclaQte(Key tecla){if(Actual==Etapa.Choque&&Reto!=null&&!Reto.Terminado&&Time.timeScale>0&&Time.time>=siguienteRonda)Resolver(Reto.Pulsar(tecla));}
    IEnumerator Ganar()
    {
        Actual=Etapa.Destruccion;var progreso=ProgresoNivelFabrica.ObtenerParaEscena(gameObject.scene);progreso.RegistrarMecanismo(ProgresoFinal);progreso.GuardarCheckpointEn(puntoReintento);jefe.CompletarFaseFinal();AudioManager.DesvanecerMusicaFinal(tiempoBlanco);Sonar(sonidoExplosion,jefe.transform.position);
        for(int i=0;i<4;i++){Efecto(explosion,jefe.transform.position+Vector3.up*2+UnityEngine.Random.insideUnitSphere*2,2.2f);yield return new WaitForSeconds(.16f);}
        Efecto(explosion,jefe.transform.position+Vector3.up*2,escalaExplosionFinal);if(jefe.Visual!=null)DespieceJefe.Crear(jefe.Visual);foreach(var r in jefe.GetComponentsInChildren<Renderer>())r.enabled=false;
        CrearNucleo(false);
        for(float t=0;t<tiempoBlanco;t+=Time.deltaTime){interfaz.FijarBlanco(t/tiempoBlanco);yield return null;}interfaz.FijarBlanco(1);
        if(nucleo!=null)
        {
            Actual=Etapa.TrasladoNucleo;yield return MoverCamara(tomaNucleo!=null?tomaNucleo:tomaChoque);nucleo.gameObject.SetActive(true);
            for(float t=0;t<tiempoRetorno;t+=Time.deltaTime){interfaz.FijarBlanco(1-t/tiempoRetorno);yield return null;}interfaz.FijarBlanco(0);
            inicioSeguimientoNucleo=nucleo.transform.position;camaraInicioNucleo=camaraCinematica.transform.position;
            nucleo.PrepararLlegada(destinoNucleo.position,tiempoVueloNucleo,alturaVueloNucleo,RecogerNucleo);
            while(nucleo!=null&&nucleo.EnVuelo)yield return null;
            yield return new WaitForSeconds(pausaLlegadaNucleo);
        }
        Actual=Etapa.Retorno;yield return MoverCamara(tomaRetorno);interfaz.Bandas(false);
        if(interfaz.Blanco>0)for(float t=0;t<tiempoRetorno;t+=Time.deltaTime){interfaz.FijarBlanco(1-t/tiempoRetorno);yield return null;}
        interfaz.FijarBlanco(0);RestaurarControl();interfaz.Mostrar(false);Actual=Etapa.Exploracion;BloqueaControl=false;if(nucleo!=null)nucleo.PermitirRecogida(true);
    }
    void CrearNucleo(bool restaurado)
    {
        if(prefabNucleo==null)prefabNucleo=Resources.Load<GameObject>("Robot/NucleoVictoria");if(prefabNucleo==null)return;
        Vector3 origen=restaurado?destinoNucleo.position:origenNucleo!=null?origenNucleo.position:jefe.transform.position+Vector3.up*3;
        nucleo=Instantiate(prefabNucleo,origen,Quaternion.identity).GetComponent<NucleoVictoria>();
        if(restaurado){nucleo.PrepararLlegada(destinoNucleo.position,.1f,0,RecogerNucleo);nucleo.PermitirRecogida(true);}
        else{nucleo.PrepararEnEspera(RecogerNucleo);nucleo.gameObject.SetActive(false);}
    }
    IEnumerator Perder()
    {
        Actual=Etapa.Derrota;Sonar(sonidoExplosion,posicionRobot.position);Efecto(explosion,(posicionRobot.position+posicionDron.position)*.5f,escalaExplosionFinal);
        yield return new WaitForSeconds(.65f);interfaz.Mostrar(false);control.SuspenderPartida();MenuJuego.Instancia?.MostrarDerrota();
        if(MenuJuego.Instancia==null){interfaz.Mostrar(true);interfaz.Bandas(false);interfaz.Titulo("DERROTA");}
        yield return new WaitForSecondsRealtime(esperaDerrota);
        var progreso=ProgresoNivelFabrica.ObtenerParaEscena(gameObject.scene);if(puntoReintento!=null)progreso.GuardarCheckpointEn(puntoReintento);
        if(MenuJuego.Instancia!=null)MenuJuego.Instancia.Reintentar();else{Time.timeScale=1;SceneManager.LoadScene(gameObject.scene.name);}
    }
    void RecogerNucleo(MovimientoRobot actor)
    {
        if(Actual!=Etapa.Exploracion)return;Actual=Etapa.Completada;BloqueaControl=true;
        var salida=FindFirstObjectByType<CinematicaVictoria>();
        if(salida==null)salida=new GameObject("Cinematica de victoria").AddComponent<CinematicaVictoria>();
        salida.Iniciar(actor);
    }
    IEnumerator MoverCamara(TomaCinematica toma)
    {
        if(toma==null)yield break;var p=camaraCinematica.transform.position;var q=camaraCinematica.transform.rotation;float fov=camaraCinematica.fieldOfView;
        Vector3 destino=toma.transform.position;if(toma==tomaJefe&&referenciaJefe!=null&&jefe!=null)destino+=jefe.transform.position-referenciaJefe.position;
        for(float t=0;t<toma.transicion;t+=Time.deltaTime){float f=Mathf.SmoothStep(0,1,t/Mathf.Max(.01f,toma.transicion));camaraCinematica.transform.SetPositionAndRotation(Vector3.Lerp(p,destino,f),Quaternion.Slerp(q,toma.transform.rotation,f));camaraCinematica.fieldOfView=Mathf.Lerp(fov,toma.campoVision,f);yield return null;}camaraCinematica.transform.SetPositionAndRotation(destino,toma.transform.rotation);camaraCinematica.fieldOfView=toma.campoVision;
    }
    void OcultarHud(){foreach(var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(c!=interfaz.Lienzo){if(!lienzos.ContainsKey(c))lienzos[c]=c.enabled;c.enabled=false;}}
    void RestaurarControl()
    {
        foreach(var a in new[]{control.Robot,control.Dron})if(a!=null)a.EstablecerInmovilizado(false);
        foreach(var par in cuerpos)if(par.Key!=null)par.Key.isKinematic=par.Value;
        foreach(var par in protecciones)if(par.Key!=null)par.Key.Protegido=par.Value;
        foreach(var par in comportamientos)if(par.Key!=null)par.Key.enabled=par.Value;
        foreach(var a in new[]{control.Robot,control.Dron})if(a!=null)EfectosImpacto.LiberarActor(a.transform);
        foreach(var par in animadores)if(par.Key!=null)
        {
            var anim=par.Key;anim.enabled=true;anim.speed=par.Value>0?par.Value:1;anim.Rebind();
            for(int capa=0;capa<anim.layerCount;capa++)anim.Play(0,capa,0);
            anim.Update(0);if(modosAnimacion.TryGetValue(anim,out var modo))anim.cullingMode=modo;
        }
        foreach(var par in lienzos)if(par.Key!=null)par.Key.enabled=par.Value;
        if(camaraCinematica!=null){camaraCinematica.enabled=false;camaraCinematica.tag="Untagged";}if(oyenteCine!=null)oyenteCine.enabled=false;
        if(camaraJuego!=null){camaraJuego.tag="MainCamera";camaraJuego.transform.SetPositionAndRotation(camaraCinematica.transform.position,camaraCinematica.transform.rotation);camaraJuego.enabled=camaraJuegoActiva;}if(oyenteJuego!=null)oyenteJuego.enabled=true;
        if(control!=null)control.SeleccionarRobot(true);if(seguimiento!=null){seguimiento.enabled=seguimientoActivo;seguimiento.EstablecerObjetivo(control.Robot.transform);seguimiento.AdoptarEncuadreActual();seguimiento.RestaurarCursorJuego();}
        foreach(var g in efectosActivos)if(g!=null)Destroy(g);efectosActivos.Clear();DetenerBucles();
    }
    void Efecto(GameObject prefab,Vector3 posicion,float escala,Transform seguir=null,Quaternion? rotacion=null)
    {
        if(prefab==null)return;var g=Instantiate(prefab,posicion,rotacion??Quaternion.identity);g.transform.localScale*=escala;g.transform.SetParent(seguir!=null?seguir:contenedor.transform,true);efectosActivos.Add(g);if(seguir==null)Destroy(g,6);
    }
    void Sonar(AudioClip clip,Vector3 p)=>AudioManager.ReproducirClip(clip,p,volumenEfectos);
    void DetenerBucles(){foreach(var b in bucles)if(b!=null){b.Stop();Destroy(b.gameObject);}bucles.Clear();}
    void OnDisable(){DetenerBucles();if(Activa==this)Activa=null;}
    void OnDrawGizmosSelected(){if(destinoJefe==null||posicionDron==null)return;Gizmos.color=Color.magenta;Gizmos.DrawLine(posicionDron.position+Vector3.up,destinoJefe.position+Vector3.up*2);Gizmos.DrawWireSphere(destinoJefe.position,3);if(destinoNucleo!=null){Gizmos.color=Color.yellow;Gizmos.DrawWireSphere(destinoNucleo.position,1.25f);}}
}
