using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class MovimientoRobot : MonoBehaviour
{
    [SerializeField]
    private float velocidad = 6f;
    [SerializeField]
    private bool controlado;
    [SerializeField]
    private float velocidadSalto = 6f;
    [Header("Gravedad del salto")]
    [SerializeField, Range(1f, 5f)]
    private float gravedadSubida = 1.8f;
    [SerializeField, Range(1f, 5f)]
    private float gravedadCaida = 2.6f;
    [SerializeField]
    private LayerMask capaSuelo;
    [SerializeField]
    private float distanciaSuelo = 1.05f;
    [SerializeField, Range(0.02f, 0.15f)]
    private float toleranciaSuelo = 0.08f;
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
    [SerializeField, Range(0f, 1f)]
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
    private Transform companero;
    private Transform camaraMovimiento;
    private float tiempoDash;
    private Rigidbody rb;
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
    public bool EnSuelo { get; private set; }

    public bool EnImpulso => tiempoDash > 0f;
    public float EnergiaVuelo => energiaVuelo / Mathf.Max(0.1f, duracionVuelo);
    public bool PuedeVolar => puedeVolar;
    public event System.Action SaltoIniciado;
    public event System.Action DashIniciado;
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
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
        entrada = controlado ? Vector2.ClampMagnitude(accionMover.ReadValue<Vector2>(), 1f) : Vector2.zero;
        if (controlado && accionSaltar.WasPressedThisFrame())
            saltoSolicitado = true;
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
        if (modeloVisual != null)
            modeloVisual.rotation = Quaternion.LookRotation(ultimaDireccion);
    }

    private void FixedUpdate()
    {
        // La sonda comienza junto a los pies, usando el collider real del personaje.
        EnSuelo = Time.time >= ignorarSueloHasta && ComprobarApoyo();
        if (animador != null)
        {
            animador.SetBool("EnSuelo", EnSuelo);
            if (tieneVelocidadVertical)
                animador.SetFloat("VelocidadVertical", rb.linearVelocity.y);
        }
        if (!puedeVolar && !EnSuelo && rb.useGravity && !rb.isKinematic)
        {
            float multiplicador = rb.linearVelocity.y > 0f ? gravedadSubida : gravedadCaida;
            rb.AddForce(Physics.gravity * (multiplicador - 1f), ForceMode.Acceleration);
        }
        bool ascender = controlado && accionSaltar.IsPressed();
        if (EnSuelo && puedeVolar && !ascender && rb.linearVelocity.y <= 0.5f)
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

        Vector3 direccionMovimiento = ObtenerMovimiento();
        if (direccionMovimiento.sqrMagnitude > 0.001f && !EnImpulso && !direccionFijada)
            ultimaDireccion = direccionMovimiento.normalized;
        if (dashSolicitado && !EnImpulso)
        {
            IniciarImpulso(ObtenerDireccionDeseada(), distanciaDash > 0f ? distanciaDash / Mathf.Max(0.05f, duracionDash) : velocidadDash, duracionDash);
        }

        dashSolicitado = false;
        // Un corte en suelo permite avanzar un poco; evita patinar de costado mirando a otro lado.
        if (direccionFijada && !EnImpulso)
            direccionMovimiento = EnSuelo ? ultimaDireccion * Mathf.Max(0f, Vector3.Dot(direccionMovimiento, ultimaDireccion)) * avanceDuranteAtaque : direccionMovimiento * controlAereoDuranteAtaque;
        Vector3 velocidadDeseada = direccionMovimiento * velocidad;
        velocidadDeseada.y = rb.linearVelocity.y;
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

        if (saltoSolicitado && EnSuelo && !puedeVolar)
        {
            // Compensar la gravedad de subida mantiene aproximadamente la altura anterior.
            velocidadDeseada.y = velocidadSalto * Mathf.Sqrt(gravedadSubida);
            EnSuelo = false;
            ignorarSueloHasta = Time.time + 0.16f;
            SaltoIniciado?.Invoke();
            if (animador != null)
            {
                animador.SetBool("EnSuelo", false);
                animador.SetTrigger("Saltar");
            }
        }

        saltoSolicitado = false;
        QuitarEmpujeContraPared(ref velocidadDeseada);
        FrenarAntesDelSuelo(ref velocidadDeseada);
        rb.linearVelocity = velocidadDeseada;
        if (animador != null)
        {
            animador.SetBool("EnSuelo", EnSuelo);
            if (tieneVelocidadVertical)
                animador.SetFloat("VelocidadVertical", velocidadDeseada.y);
        }
    }

    private bool ComprobarApoyo()
    {
        if (colisionCuerpo == null)
            return false;
        Bounds b = colisionCuerpo.bounds;
        Vector3 origen = new Vector3(b.center.x, b.min.y + 0.12f, b.center.z);
        if (rb.linearVelocity.y > 0.5f || !Physics.Raycast(origen, Vector3.down, out RaycastHit apoyo,
            0.12f + toleranciaSuelo, capaSuelo, QueryTriggerInteraction.Ignore) || apoyo.normal.y < 0.55f)
            return false;
        float margenContacto = colisionCuerpo.contactOffset + apoyo.collider.contactOffset + 0.005f;
        return apoyo.distance - 0.12f <= Mathf.Min(toleranciaSuelo, margenContacto);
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
        Vector3 adelante = Vector3.ProjectOnPlane(camaraMovimiento.forward, Vector3.up).normalized;
        if (adelante.sqrMagnitude < 0.01f)
            adelante = Vector3.forward;
        Vector3 derecha = Vector3.Cross(Vector3.up, adelante);
        return derecha * entrada.x + adelante * entrada.y;
    }

    public bool IniciarImpulso(Vector3 direccion, float rapidez, float duracion, bool especial = false)
    {
        if (!controlado || EnImpulso || rapidez <= 0f || duracion <= 0f)
            return false;
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.001f)
            return false;
        direccionFijada = false;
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
        dashSolicitado = false;
        entrada = Vector2.zero;
        direccionFijada = false;
        CancelarImpulso();
        normalesLaterales.Clear();
        instanteContactos = -10f;
    }

    public void FijarDireccion(Vector3 direccion)
    {
        direccion.y = 0f;
        if (direccion.sqrMagnitude < 0.001f)
            return;
        ultimaDireccion = direccion.normalized;
        direccionFijada = true;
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

        rb.linearVelocity = new Vector3(velocidadDeseada.x, rb.linearVelocity.y, velocidadDeseada.z);
    }

    private void FrenarAntesDelSuelo(ref Vector3 velocidadActual)
    {
        if (velocidadActual.y > 0f || colisionCuerpo == null)
            return;
        float pie = Mathf.Max(0.1f, rb.position.y - colisionCuerpo.bounds.min.y);
        float tramo = pie + 0.3f + Mathf.Abs(velocidadActual.y) * Time.fixedDeltaTime;
        if (!Physics.Raycast(rb.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, tramo, capaSuelo, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.55f)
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
