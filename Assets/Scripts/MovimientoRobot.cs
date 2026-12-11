using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody))]
public class MovimientoRobot : MonoBehaviour
{
    [SerializeField]
    private float velocidad = 6f;
    [SerializeField]
    private bool controlado;
    [Header("Salto del Robot")]
    [SerializeField, Min(0.1f)]
    private float alturaSalto = 2.4f;
    [SerializeField, Range(0.12f, 0.7f)]
    private float tiempoSubida = 0.28f;
    [SerializeField, Min(9.81f)]
    private float aceleracionCaida = 90f;
    [SerializeField, Min(10f)]
    private float velocidadMaximaCaida = 45f;
    [SerializeField]
    private LayerMask capaSuelo;
    [SerializeField]
    private float distanciaSuelo = 1.05f;
    [SerializeField, Range(0.02f, 0.15f)]
    private float toleranciaSuelo = 0.08f;
    [SerializeField, Range(0f, .2f), Tooltip("Permite saltar un instante despues de salir de un borde.")]
    private float margenSalto = .1f;
    [SerializeField, Range(0f, .25f), Tooltip("Conserva una pulsacion hecha justo antes de aterrizar.")]
    private float bufferSalto = .14f;
    [SerializeField]
    private PhysicsMaterial materialMovimiento;
    [SerializeField]
    private bool seguirCompaneroEnSuelo;
    [Header("Dash")]
    [SerializeField, HideInInspector]
    private float velocidadDash = 12f;
    [SerializeField, Min(0f)]
    private float distanciaDash;
    [SerializeField, Range(0.5f, 4f)]
    private float ritmoAnimacionDash = 2f;
    [SerializeField, Min(0.05f)]
    private float duracionDash = 0.15f;
    [SerializeField]
    private float distanciaSeguimiento = 2f;
    [SerializeField]
    private float velocidadSeguimiento = 10f;
    [SerializeField]
    private Animator animador;
    [SerializeField]
    private Transform modeloVisual;
    [Header("Movimiento durante golpes")]
    [SerializeField, Range(0f, 1f), Tooltip("Control manual durante el golpe. El paso automatico se configura en CombateRobot.")]
    private float avanceDuranteAtaque = 0.3f;
    [SerializeField, Range(0f, 1f)]
    private float controlAereoDuranteAtaque = 0.8f;
    [Header("Vuelo del dron")]
    [SerializeField]
    private bool puedeVolar;
    [SerializeField, Min(0.1f)]
    private float duracionVuelo = 4f;
    [SerializeField, Min(0.1f)]
    private float recargaEnSuelo = 2f;
    [SerializeField]
    private float velocidadAscenso = 3.5f;
    [SerializeField]
    private float velocidadDescenso = 2f;
    [SerializeField, Min(5f), Tooltip("Radio maximo del dron controlado alrededor del robot, incluyendo altura.")]
    private float distanciaMaximaAlRobot = 30f;
    public float DistanciaMaximaAlRobot => distanciaMaximaAlRobot;
    public float DistanciaAlRobot => companero != null ? Vector3.Distance(transform.position, companero.position) : 0f;
    public bool LimiteDronActivo => puedeVolar && companero!=null && companero.gameObject.activeInHierarchy && (!companero.TryGetComponent<VidaRobot>(out var v)||v.EstaVivo());
    public bool Inmovilizado { get; private set; }
    private Transform companero;
    private Transform camaraMovimiento;
    private float tiempoDash;
    private Rigidbody rb;
    private PhysicsScene fisica;
    private PlataformaMovil plataformaApoyo;
    private Vector3 velocidadApoyo, ultimaVelocidadApoyo;
    private float ultimoApoyo = -100f, saltoHasta = -100f;
    private float tiempoPasoAtaque, velocidadPasoAtaque;
    private Vector3 direccionPasoAtaque;
    private Collider contactoApoyo;
    private Vector3 puntoContactoLocal;
    private float instanteApoyoFisico = -10f;
    private InputAction accionMover;
    private InputAction accionSaltar;
    private InputAction accionDash;
    private bool saltoSolicitado;
    private bool dashSolicitado;
    private Vector2 entrada;
    private Vector3 ultimaDireccion = Vector3.forward;
    private Vector3 direccionDash;
    private float velocidadImpulso;
    private bool impulsoEspecial;
    private bool direccionFijada;
    private float energiaVuelo;
    private bool vueloAgotado;
    private bool tieneRitmoDash;
    private bool tieneVelocidadVertical;
    private float ignorarSueloHasta;
    private Collider colisionCuerpo;
    private readonly List<Vector3> normalesLaterales = new List<Vector3>();
    private float instanteContactos = -10f;
    [Header("Giro visual")]
    [SerializeField,Range(.03f,.3f)] private float tiempoGiro=.12f;
    private float anguloVisual,velocidadGiro;
    private Transform objetivoAereo;private float gravedadCombateHasta,sostenerHasta;
    public bool EnComboAereo=>objetivoAereo!=null&&Time.time<gravedadCombateHasta&&!EnSuelo;
    public bool EnSuelo { get; private set; }
    public Transform ModeloVisual=>modeloVisual;
    Vector3 direccionEmpuje;float finEmpuje,rapidezEmpuje;
    public void RecibirEmpuje(Vector3 direccion,float rapidez=13,float segundos=.28f)
    {
        if(Inmovilizado||rb==null||rb.isKinematic)return;
        CancelarImpulso();CancelarPasoAtaque();GetComponent<CombateRobot>()?.Interrumpir();direccionEmpuje=Vector3.ProjectOnPlane(direccion,Vector3.up).normalized;rapidezEmpuje=rapidez;finEmpuje=Time.time+segundos;
        rb.linearVelocity=direccionEmpuje*rapidez+Vector3.up*3;ignorarSueloHasta=Time.time+.1f;EnSuelo=false;
    }

    public bool EnImpulso => tiempoDash > 0f;
    public float EnergiaVuelo => energiaVuelo / Mathf.Max(0.1f, duracionVuelo);
    public bool PuedeVolar => puedeVolar;
    public event System.Action SaltoIniciado;
    public event System.Action DashIniciado;
    private void Awake()
    {
        // Cada personaje escribe solo en su propio modelo.
        if(animador!=null&&!animador.transform.IsChildOf(transform))animador=GetComponentInChildren<Animator>(true);
        anguloVisual=modeloVisual!=null?modeloVisual.eulerAngles.y:transform.eulerAngles.y;
        rb = GetComponent<Rigidbody>();
        fisica = gameObject.scene.GetPhysicsScene();
        foreach (var c in GetComponents<Collider>())
            if (!c.isTrigger)
            {
                colisionCuerpo = c;
                break;
            }

        if (materialMovimiento == null)
            materialMovimiento = Resources.Load<PhysicsMaterial>("Robot/MovimientoSinFriccion");
        if (colisionCuerpo != null && materialMovimiento != null)
            colisionCuerpo.sharedMaterial = materialMovimiento;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        energiaVuelo = duracionVuelo;
        if (animador != null)
            foreach (var parametro in animador.parameters)
            {
                if (parametro.name == "RitmoDash" && parametro.type == AnimatorControllerParameterType.Float)
                    tieneRitmoDash = true;
                if (parametro.name == "VelocidadVertical" && parametro.type == AnimatorControllerParameterType.Float)
                    tieneVelocidadVertical = true;
            }
        camaraMovimiento = Camera.main != null ? Camera.main.transform : null;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        accionMover = InputSystem.actions.FindAction("Player/Move", true);
        accionSaltar = InputSystem.actions.FindAction("Player/Jump", true);
        accionDash = InputSystem.actions.FindAction("Player/Dash", true);
    }

    private void Update()
    {
        if(MenuJuego.BloqueaEntrada){entrada=Vector2.zero;saltoSolicitado=dashSolicitado=false;return;}
        entrada = controlado ? Vector2.ClampMagnitude(accionMover.ReadValue<Vector2>(), 1f) : Vector2.zero;
        if (controlado && accionSaltar.WasPressedThisFrame())
            SolicitarSalto();
        if (controlado && accionDash.WasPressedThisFrame())
            dashSolicitado = true;
        if (animador != null)
        {
            bool moviendo = controlado ? entrada.sqrMagnitude > 0.01f : Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up).sqrMagnitude > 0.01f;
            animador.SetBool("Moviendo", moviendo);
            animador.SetBool("HaciendoDash", EnImpulso);
            if (tieneRitmoDash)
                animador.SetFloat("RitmoDash", ritmoAnimacionDash);
        }
    }

    // El Animator se evalua despues de Update; el movimiento conserva el giro
    // general del modelo al finalizar cada fotograma.
    private void LateUpdate()
    {
        if (modeloVisual != null){float meta=Mathf.Atan2(ultimaDireccion.x,ultimaDireccion.z)*Mathf.Rad2Deg;anguloVisual=Mathf.SmoothDampAngle(anguloVisual,meta,ref velocidadGiro,tiempoGiro,Mathf.Infinity,Time.deltaTime);modeloVisual.rotation=Quaternion.Euler(0,anguloVisual,0);}
    }

    private void FixedUpdate()
    {
        if(Inmovilizado) { if(!rb.isKinematic)rb.linearVelocity=new Vector3(0,rb.linearVelocity.y,0);return; }
        // La sonda comienza junto a los pies, usando el collider real del personaje.
        velocidadApoyo = Vector3.zero;
        plataformaApoyo = null;
        EnSuelo = Time.time >= ignorarSueloHasta && ComprobarApoyo();
        if (EnSuelo) { ultimoApoyo = Time.time; ultimaVelocidadApoyo = velocidadApoyo; }
        if (saltoSolicitado) { saltoHasta = Time.time + bufferSalto; saltoSolicitado = false; }
        if (animador != null)
        {
            animador.SetBool("EnSuelo", EnSuelo);
            if (tieneVelocidadVertical)
                animador.SetFloat("VelocidadVertical", rb.linearVelocity.y);
        }
        bool ascender = controlado && accionSaltar.IsPressed();
        if (EnSuelo && puedeVolar && !ascender && rb.linearVelocity.y - velocidadApoyo.y <= 0.5f)
        {
            energiaVuelo = Mathf.Min(duracionVuelo, energiaVuelo + recargaEnSuelo * Time.fixedDeltaTime);
            // El vuelo agotado solo vuelve despues de aterrizar y recuperar energia.
            if (energiaVuelo >= duracionVuelo * 0.25f)
                vueloAgotado = false;
        }

        if (!controlado)
        {
            SeguirCompanero();
            return;
        }

        if(Time.time<finEmpuje)
        {
            Vector3 forzada=direccionEmpuje*rapidezEmpuje*Mathf.Clamp01((finEmpuje-Time.time)/.28f);forzada.y=rb.linearVelocity.y;
            AplicarGravedadRobot(ref forzada);QuitarEmpujeContraPared(ref forzada);rb.linearVelocity=forzada;return;
        }
        Vector3 direccionMovimiento = ObtenerMovimiento();
        if (direccionMovimiento.sqrMagnitude > 0.001f && !EnImpulso && !direccionFijada)
            ultimaDireccion = direccionMovimiento.normalized;
        if (dashSolicitado && !EnImpulso && (!puedeVolar || GetComponent<CombateDron>()==null))
        {
            IniciarImpulso(ObtenerDireccionDeseada(), distanciaDash > 0f ? distanciaDash / Mathf.Max(0.05f, duracionDash) : velocidadDash, duracionDash);
        }

        dashSolicitado = false;
        // La mirada permanece orientada al golpe; el control lateral sigue disponible.
        if (direccionFijada && !EnImpulso)
            direccionMovimiento *= EnSuelo ? avanceDuranteAtaque : controlAereoDuranteAtaque;
        Vector3 velocidadDeseada = direccionMovimiento * velocidad;
        velocidadDeseada.y = EnSuelo ? velocidadApoyo.y : rb.linearVelocity.y;
        if (puedeVolar && !vueloAgotado && energiaVuelo > 0f && (!EnSuelo || ascender))
        {
            if (EnSuelo && ascender)
                ignorarSueloHasta = Time.time + 0.12f;
            energiaVuelo = Mathf.Max(0f, energiaVuelo - Time.fixedDeltaTime);
            vueloAgotado = energiaVuelo <= 0f;
            velocidadDeseada.y = ascender ? velocidadAscenso : -velocidadDescenso;
            // La gravedad sigue activa al agotarse el propulsor.
            velocidadDeseada.y -= Physics.gravity.y * Time.fixedDeltaTime;
        }

        if (EnImpulso)
        {
            float fraccionPaso = Mathf.Min(1f, tiempoDash / Time.fixedDeltaTime);
            velocidadDeseada.x = direccionDash.x * velocidadImpulso * fraccionPaso;
            velocidadDeseada.z = direccionDash.z * velocidadImpulso * fraccionPaso;
            if (impulsoEspecial && puedeVolar && !vueloAgotado && energiaVuelo > 0f)
                velocidadDeseada.y = -Physics.gravity.y * Time.fixedDeltaTime;
            tiempoDash = Mathf.Max(0f, tiempoDash - Time.fixedDeltaTime);
        }

        if (saltoHasta >= Time.time && (EnSuelo || Time.time - ultimoApoyo <= margenSalto) && !puedeVolar)
        {
            // Altura y duracion independientes. La correccion de medio paso reduce
            // la perdida de altura por la integracion discreta de la fisica.
            float salidaSalto = 2f * alturaSalto / tiempoSubida + GravedadSubida * Time.fixedDeltaTime * 0.5f;
            velocidadDeseada.y = Mathf.Max(salidaSalto, ultimaVelocidadApoyo.y + salidaSalto * .5f);
            EnSuelo = false;
            ultimoApoyo = saltoHasta = -100f;
            CancelarPasoAtaque();
            ignorarSueloHasta = Time.time + 0.16f;
            SaltoIniciado?.Invoke();
            if (animador != null)
            {
                animador.SetBool("EnSuelo", false);
                animador.SetTrigger("Saltar");
            }
        }

        saltoSolicitado = false;
        AplicarPasoAtaque(ref velocidadDeseada);
        if (EnSuelo)
        {
            velocidadDeseada.x += velocidadApoyo.x;
            velocidadDeseada.z += velocidadApoyo.z;
        }
        AplicarGravedadRobot(ref velocidadDeseada);
        if(EnComboAereo&&Time.time<sostenerHasta&&objetivoAereo.TryGetComponent<EstadoImpactoEnemigo>(out var impactoAereo)&&impactoAereo.Suspendido)
        {
            Vector3 meta=objetivoAereo.position-ultimaDireccion*1.3f;
            if(objetivoAereo.TryGetComponent<Collider>(out var objetivoCollider)){meta=objetivoCollider.ClosestPoint(rb.position)-ultimaDireccion*.9f;meta.y=Mathf.Clamp(rb.position.y,objetivoCollider.bounds.min.y+.4f,objetivoCollider.bounds.max.y-.25f);}
            Vector3 ajuste=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(meta-rb.position,Vector3.up)*7,6);
            if(!Physics.SphereCast(rb.position,.4f,ajuste.normalized,out _,ajuste.magnitude*Time.fixedDeltaTime+.1f,capaSuelo,QueryTriggerInteraction.Ignore)){velocidadDeseada.x=ajuste.x;velocidadDeseada.z=ajuste.z;}
            velocidadDeseada.y=Mathf.Clamp((meta.y-rb.position.y)*7,-3,4)-Physics.gravity.y*Time.fixedDeltaTime;
        }
        QuitarEmpujeContraPared(ref velocidadDeseada);
        FrenarAntesDelSuelo(ref velocidadDeseada);
        if (puedeVolar) velocidadDeseada = LimitarDesplazamientoDron(velocidadDeseada, Time.fixedDeltaTime);
        rb.linearVelocity = velocidadDeseada;
        if (animador != null)
        {
            animador.SetBool("EnSuelo", EnSuelo);
            if (tieneVelocidadVertical)
                animador.SetFloat("VelocidadVertical", velocidadDeseada.y);
        }
    }

    private float GravedadSubida => 2f * Mathf.Max(0.1f, alturaSalto) / Mathf.Pow(Mathf.Max(0.12f, tiempoSubida), 2f);

    private void AplicarGravedadRobot(ref Vector3 velocidadActual)
    {
        if (puedeVolar || EnSuelo || !rb.useGravity || rb.isKinematic) return;
        float aceleracion = Time.time<gravedadCombateHasta?26:velocidadActual.y > 0f ? GravedadSubida : aceleracionCaida;
        float gravedadFisica = Mathf.Abs(Physics.gravity.y);
        // Unity aplica su gravedad al simular. Aqui se completa la aceleracion
        // deseada, sin acumular fuerzas que luego sobrescriba el movimiento.
        velocidadActual.y -= (aceleracion - gravedadFisica) * Time.fixedDeltaTime;
        velocidadActual.y = Mathf.Max(-velocidadMaximaCaida + gravedadFisica * Time.fixedDeltaTime, velocidadActual.y);
    }

    public Vector3 LimitarDesplazamientoDron(Vector3 velocidadDeseada, float paso)
    {
        if (!LimiteDronActivo || !controlado || paso <= 0f) return velocidadDeseada;
        Vector3 separacion = rb.position - companero.position;
        float radio = Mathf.Max(5f, distanciaMaximaAlRobot);
        // Limitar la velocidad antes de simular conserva las colisiones, sin teletransportar.
        if (separacion.magnitude > radio + .05f)
        {
            Vector3 normal = separacion.normalized;
            velocidadDeseada -= normal * Mathf.Max(0f, Vector3.Dot(velocidadDeseada, normal));
            velocidadDeseada -= normal * Mathf.Min(velocidad, (separacion.magnitude - radio) / paso);
            return velocidadDeseada;
        }
        Vector3 siguiente = separacion + velocidadDeseada * paso;
        if (siguiente.sqrMagnitude > radio * radio)
            velocidadDeseada = (siguiente.normalized * radio - separacion) / paso;
        return velocidadDeseada;
    }

    public void SolicitarSalto() => saltoSolicitado = true;
    public bool IniciarElevacionCombate(Transform objetivo,float altura)
    {
        if(!controlado||puedeVolar||Inmovilizado||EnImpulso||!EnSuelo||rb.isKinematic)return false;
        objetivoAereo=objetivo;gravedadCombateHasta=Time.time+3;sostenerHasta=Time.time+3;CancelarPasoAtaque();saltoHasta=ultimoApoyo=-100;saltoSolicitado=false;EnSuelo=false;contactoApoyo=null;ignorarSueloHasta=Time.time+.2f;
        rb.linearVelocity=Vector3.up*Mathf.Sqrt(52*Mathf.Max(.2f,altura));SaltoIniciado?.Invoke();return true;
    }
    public void SostenerCombo(Transform objetivo){if(EnSuelo||puedeVolar)return;objetivoAereo=objetivo;gravedadCombateHasta=Mathf.Max(gravedadCombateHasta,Time.time+1.5f);sostenerHasta=gravedadCombateHasta;}
    public void TerminarComboAereo(){bool estaba=objetivoAereo!=null;if(estaba&&objetivoAereo.TryGetComponent<EstadoImpactoEnemigo>(out var impacto))impacto.TerminarSuspension();objetivoAereo=null;sostenerHasta=0;gravedadCombateHasta=estaba?Time.time+.35f:0;}

    public bool ImpulsarUppercut(float altura)
    {
        if(!controlado||puedeVolar||!EnSuelo||Inmovilizado||EnImpulso||rb.isKinematic)return false;
        CancelarPasoAtaque();saltoSolicitado=false;saltoHasta=ultimoApoyo=-100;
        EnSuelo=false;contactoApoyo=null;ignorarSueloHasta=Time.time+.18f;
        rb.linearVelocity=new Vector3(rb.linearVelocity.x,Mathf.Sqrt(2*GravedadSubida*Mathf.Max(.1f,altura))+GravedadSubida*Time.fixedDeltaTime*.5f,rb.linearVelocity.z);
        SaltoIniciado?.Invoke();return true;
    }

    public void IniciarPasoAtaque(Vector3 direccion, float distancia, float duracion)
    {
        if (!controlado || puedeVolar || !EnSuelo || EnImpulso || distancia <= 0f) return;
        direccion.y = 0f;
        if (direccion.sqrMagnitude < .001f) return;
        direccionPasoAtaque = direccion.normalized;
        tiempoPasoAtaque = Mathf.Max(.05f, duracion);
        velocidadPasoAtaque = distancia / tiempoPasoAtaque;
    }

    public void CancelarPasoAtaque() => tiempoPasoAtaque = 0f;

    private void AplicarPasoAtaque(ref Vector3 velocidadDeseada)
    {
        if (tiempoPasoAtaque <= 0f) return;
        if (!EnSuelo || EnImpulso) { CancelarPasoAtaque(); return; }
        float paso = Mathf.Min(tiempoPasoAtaque, Time.fixedDeltaTime);
        float avance = velocidadPasoAtaque * paso;
        Vector3 frente = rb.position + direccionPasoAtaque * (avance + .25f);
        float pie = colisionCuerpo != null ? rb.position.y - colisionCuerpo.bounds.min.y : 1f;
        if (!fisica.Raycast(frente + Vector3.up * .25f, Vector3.down, out RaycastHit suelo, pie + .6f, capaSuelo, QueryTriggerInteraction.Ignore) || suelo.normal.y < .55f)
        { CancelarPasoAtaque(); return; }
        velocidadDeseada += direccionPasoAtaque * (avance / Time.fixedDeltaTime);
        tiempoPasoAtaque -= paso;
    }

    private bool ComprobarApoyo()
    {
        if (colisionCuerpo == null)
            return false;
        Bounds b = colisionCuerpo.bounds;
        float radio = Mathf.Max(.05f, Mathf.Min(b.extents.x, b.extents.z) * .7f);
        // Una plataforma ascendente puede solapar la sonda al mover su Rigidbody.
        // El contacto del ultimo paso fisico conserva el apoyo tambien en ese caso.
        if (contactoApoyo != null && contactoApoyo.enabled && contactoApoyo.gameObject.activeInHierarchy && Time.fixedTime - instanteApoyoFisico <= Time.fixedDeltaTime * 1.5f)
        {
            Vector3 punto = contactoApoyo.transform.TransformPoint(puntoContactoLocal);
            Bounds baseContacto = contactoApoyo.bounds;
            var cuerpoBase = contactoApoyo.attachedRigidbody;
            var movil = cuerpoBase != null ? cuerpoBase.GetComponent<PlataformaMovil>() : null;
            float margenMovimiento = movil != null ? Mathf.Abs(movil.VelocidadActual.y) * Time.fixedDeltaTime : 0f;
            if (b.center.x >= baseContacto.min.x - radio && b.center.x <= baseContacto.max.x + radio &&
                b.center.z >= baseContacto.min.z - radio && b.center.z <= baseContacto.max.z + radio &&
                Mathf.Abs(b.min.y - punto.y) <= toleranciaSuelo + margenMovimiento + .02f && ResolverApoyo(contactoApoyo, punto)) return true;
        }
        Vector3 origen = new Vector3(b.center.x, b.min.y + .12f + radio, b.center.z);
        if (!fisica.SphereCast(origen, radio, Vector3.down, out RaycastHit apoyo,
            .12f + toleranciaSuelo, capaSuelo, QueryTriggerInteraction.Ignore) || apoyo.normal.y < .55f)
            return false;
        return apoyo.distance - .12f <= toleranciaSuelo && ResolverApoyo(apoyo.collider, apoyo.point);
    }

    private bool ResolverApoyo(Collider colision, Vector3 punto)
    {
        var rigido = colision.attachedRigidbody;
        var plataforma = rigido != null ? rigido.GetComponent<PlataformaMovil>() : null;
        Vector3 velocidadBase = plataforma != null ? plataforma.VelocidadActual : rigido != null ? rigido.GetPointVelocity(punto) : Vector3.zero;
        float verticalReferencia = plataforma != null && EnSuelo ? plataforma.VelocidadAnterior.y : velocidadBase.y;
        if (rb.linearVelocity.y - verticalReferencia > .7f) return false;
        velocidadApoyo = velocidadBase;
        plataformaApoyo = plataforma;
        return true;
    }

    private void OnCollisionEnter(Collision colision) => RegistrarParedes(colision);
    private void OnCollisionStay(Collision colision) => RegistrarParedes(colision);
    private void RegistrarParedes(Collision colision)
    {
        if (instanteContactos != Time.fixedTime)
        {
            normalesLaterales.Clear();
            instanteContactos = Time.fixedTime;
        }

        for (int i = 0; i < colision.contactCount; i++)
        {
            Vector3 normal = colision.GetContact(i).normal;
            if (normal.y >= .55f && (capaSuelo.value & (1 << colision.collider.gameObject.layer)) != 0)
            {
                contactoApoyo = colision.collider;
                puntoContactoLocal = contactoApoyo.transform.InverseTransformPoint(colision.GetContact(i).point);
                instanteApoyoFisico = Time.fixedTime;
            }
            if (Mathf.Abs(normal.y) < 0.55f)
                normalesLaterales.Add(Vector3.ProjectOnPlane(normal, Vector3.up).normalized);
        }
    }

    private void QuitarEmpujeContraPared(ref Vector3 velocidadActual)
    {
        if (Time.fixedTime - instanteContactos > Time.fixedDeltaTime * 1.5f)
            return;
        Vector3 horizontal = Vector3.ProjectOnPlane(velocidadActual, Vector3.up);
        foreach (var normal in normalesLaterales)
        {
            float empuje = Vector3.Dot(horizontal, normal);
            if (empuje < 0f)
                horizontal -= normal * empuje;
        }

        velocidadActual.x = horizontal.x;
        velocidadActual.z = horizontal.z;
    }

    private Vector3 ObtenerMovimiento()
    {
        if (camaraMovimiento == null)
            return new Vector3(entrada.x, 0f, entrada.y);
        Vector3 adelante=camaraMovimiento.TryGetComponent<CamaraRobot>(out var cam)?cam.FrenteHorizontal:Vector3.ProjectOnPlane(camaraMovimiento.forward,Vector3.up).normalized;
        if (adelante.sqrMagnitude < 0.01f)
            adelante = Vector3.forward;
        Vector3 derecha = Vector3.Cross(Vector3.up, adelante);
        return derecha * entrada.x + adelante * entrada.y;
    }

    public bool IniciarImpulso(Vector3 direccion, float rapidez, float duracion, bool especial = false)
    {
        if (Inmovilizado || !controlado || EnImpulso || rapidez <= 0f || duracion <= 0f)
            return false;
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.001f)
            return false;
        direccionFijada = false;
        CancelarPasoAtaque();
        direccionDash = direccion.normalized;
        ultimaDireccion = direccionDash;
        velocidadImpulso = rapidez;
        tiempoDash = duracion;
        impulsoEspecial = especial;
        AudioManager.Reproducir(puedeVolar ? SonidoJuego.DashDron : SonidoJuego.DashRobot, transform.position);
        DashIniciado?.Invoke();
        return true;
    }

    public void CancelarImpulso()
    {
        tiempoDash = 0f;
        impulsoEspecial = false;
    }
    public void EstablecerInmovilizado(bool estado)
    {
        Inmovilizado=estado;TerminarComboAereo();CancelarImpulso();CancelarPasoAtaque();saltoSolicitado=dashSolicitado=false;entrada=Vector2.zero;
        if(rb!=null&&!rb.isKinematic)rb.linearVelocity=Vector3.zero;
    }
    public void PrepararReaparicion(Vector3 posicion)
    {
        finEmpuje=0;
        EstablecerInmovilizado(false);energiaVuelo=duracionVuelo;vueloAgotado=false;
        transform.position=posicion;if(rb!=null){rb.position=posicion;if(!rb.isKinematic)rb.linearVelocity=Vector3.zero;}
        contactoApoyo=null;saltoHasta=ultimoApoyo=-100f;ignorarSueloHasta=0;EnSuelo=false;
    }

    public void EstablecerControl(bool nuevoEstado)
    {
        controlado = nuevoEstado;
        if (rb != null)
        {
            rb.useGravity = nuevoEstado || !puedeVolar;
            if (nuevoEstado)
            {
                rb.isKinematic = false;
                rb.detectCollisions = true;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                RecuperarColisionSuelo();
            }
        }

        saltoSolicitado = false;
        saltoHasta = ultimoApoyo = -100f;
        velocidadApoyo = ultimaVelocidadApoyo = Vector3.zero;
        contactoApoyo = null;
        dashSolicitado = false;
        entrada = Vector2.zero;
        direccionFijada = false;
        CancelarImpulso();
        normalesLaterales.Clear();
        instanteContactos = -10f;
    }

    public void FijarDireccion(Vector3 direccion,bool instantaneo=true)
    {
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.001f)
            return;
        ultimaDireccion = direccion.normalized;
        direccionFijada = true;
        if(instantaneo){anguloVisual=Mathf.Atan2(ultimaDireccion.x,ultimaDireccion.z)*Mathf.Rad2Deg;velocidadGiro=0;
        if(modeloVisual!=null)modeloVisual.rotation=Quaternion.LookRotation(ultimaDireccion);}
    }

    public Vector3 ObtenerDireccionDeseada()
    {
        Vector3 direccion = controlado ? ObtenerMovimiento() : Vector3.zero;
        return direccion.sqrMagnitude > 0.001f ? direccion.normalized : ultimaDireccion;
    }

    public void LiberarDireccion()
    {
        direccionFijada = false;
        if (controlado && !EnImpulso)
            ultimaDireccion = ObtenerDireccionDeseada();
    }

    public bool EstaControlado() => controlado;
    public Vector3 ObtenerDireccion() => ultimaDireccion;
    public void EstablecerCompanero(Transform nuevoCompanero) => companero = nuevoCompanero;
    private void SeguirCompanero()
    {
        Vector3 velocidadDeseada = Vector3.zero;
        if (companero != null && companero.gameObject.activeInHierarchy)
        {
            Vector3 haciaCompanero = companero.position - transform.position;
            if (puedeVolar)
            {
                // El dron acompana los saltos y las pasarelas sin consumir el vuelo del jugador.
                Vector3 detras = companero.TryGetComponent(out MovimientoRobot otro) ? -otro.ObtenerDireccion() * 1.5f : Vector3.back;
                Vector3 meta = companero.position + detras + Vector3.up * 1.2f;
                velocidadDeseada = Vector3.ClampMagnitude((meta - transform.position) * 3f, velocidadSeguimiento);
                Vector3 horizontal = Vector3.ProjectOnPlane(velocidadDeseada, Vector3.up);
                if (horizontal.sqrMagnitude > 0.01f && Physics.SphereCast(transform.position, 0.35f, horizontal.normalized, out RaycastHit obstaculo, horizontal.magnitude * Time.fixedDeltaTime + 0.3f, capaSuelo, QueryTriggerInteraction.Ignore))
                {
                    horizontal = Vector3.ProjectOnPlane(horizontal, obstaculo.normal);
                    velocidadDeseada.x = horizontal.x;
                    velocidadDeseada.z = horizontal.z;
                }

                if (velocidadDeseada.y > 0 && Physics.SphereCast(transform.position, 0.35f, Vector3.up, out _, velocidadDeseada.y * Time.fixedDeltaTime + 0.25f, capaSuelo, QueryTriggerInteraction.Ignore))
                    velocidadDeseada.y = 0;
                if (horizontal.sqrMagnitude > 0.02f)
                    ultimaDireccion = horizontal.normalized;
                FrenarAntesDelSuelo(ref velocidadDeseada);
                rb.useGravity = false;
                rb.linearVelocity = velocidadDeseada;
                return;
            }

            haciaCompanero.y = 0f;
            if (seguirCompaneroEnSuelo && haciaCompanero.magnitude > distanciaSeguimiento)
            {
                ultimaDireccion = haciaCompanero.normalized;
                bool sueloDelante = Physics.Raycast(transform.position + ultimaDireccion * 0.8f + Vector3.up * 0.4f, Vector3.down, distanciaSuelo + 1.3f, capaSuelo, QueryTriggerInteraction.Ignore);
                if (sueloDelante)
                    velocidadDeseada = ultimaDireccion * velocidadSeguimiento;
            }
        }

        velocidadDeseada.y = EnSuelo ? velocidadApoyo.y : rb.linearVelocity.y;
        if (EnSuelo) { velocidadDeseada.x += velocidadApoyo.x; velocidadDeseada.z += velocidadApoyo.z; }
        AplicarGravedadRobot(ref velocidadDeseada);
        FrenarAntesDelSuelo(ref velocidadDeseada);
        rb.linearVelocity = velocidadDeseada;
    }

    private void FrenarAntesDelSuelo(ref Vector3 velocidadActual)
    {
        if (EnSuelo && plataformaApoyo != null) return;
        if (velocidadActual.y > 0f || colisionCuerpo == null)
            return;
        float pie = Mathf.Max(0.1f, rb.position.y - colisionCuerpo.bounds.min.y);
        float tramo = pie + 0.3f + Mathf.Abs(velocidadActual.y) * Time.fixedDeltaTime;
        if (!fisica.Raycast(rb.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, tramo, capaSuelo, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.55f)
            return;
        float minimo = hit.point.y + pie + 0.015f;
        if (rb.position.y + velocidadActual.y * Time.fixedDeltaTime < minimo)
        {
            rb.position = new Vector3(rb.position.x, minimo, rb.position.z);
            velocidadActual.y = 0f;
            if (Time.time >= ignorarSueloHasta)
                EnSuelo = true;
        }
    }

    private void RecuperarColisionSuelo()
    {
        if (colisionCuerpo == null)
            return;
        colisionCuerpo.enabled = true;
        Bounds b = colisionCuerpo.bounds;
        foreach (var obstaculo in Physics.OverlapBox(b.center, b.extents * 0.95f, Quaternion.identity, capaSuelo, QueryTriggerInteraction.Ignore))
        {
            if (obstaculo == colisionCuerpo || obstaculo.transform.IsChildOf(transform))
                continue;
            var rayo = new Ray(new Vector3(b.center.x, b.max.y + 0.3f, b.center.z), Vector3.down);
            if (obstaculo.Raycast(rayo, out RaycastHit hit, b.size.y + 0.6f) && hit.normal.y > 0.55f && b.min.y < hit.point.y)
            {
                rb.position += Vector3.up * (hit.point.y - b.min.y + 0.02f);
                rb.linearVelocity = new Vector3(rb.linearVelocity.x, Mathf.Max(0, rb.linearVelocity.y), rb.linearVelocity.z);
                break;
            }
        }
    }

    private void OnDisable()
    {
        saltoHasta = ultimoApoyo = -100f;
        CancelarPasoAtaque();
        contactoApoyo = null;
        saltoSolicitado = false;
        dashSolicitado = false;
        direccionFijada = false;
        CancelarImpulso();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, Vector3.down * distanciaSuelo);
    }
}
