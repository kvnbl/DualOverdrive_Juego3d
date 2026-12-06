using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemigoEmbestida : MonoBehaviour, IRespuestaMuerteEnemigo
{
    [SerializeField]
    private ControlPersonajes controlPersonajes;
    [SerializeField]
    private float distanciaDeteccion = 6f;
    [SerializeField]
    private LayerMask capasVision;
    [SerializeField]
    private LayerMask capaJugador;
    [Header("Acercamiento y seguridad")]
    [SerializeField, Min(0f)]
    private float velocidadAcercamiento = 4f;
    [SerializeField, Min(0.1f)]
    private float distanciaEmbestida = 4.5f;
    [SerializeField]
    private LayerMask capasEscenario = CapasJuego.Escenario;
    [SerializeField, Min(0.01f)]
    private float margenObstaculos = 0.1f;
    [SerializeField, Min(0.05f)]
    private float profundidadSuelo = 0.5f;
    [Header("Embestida")]
    [SerializeField]
    private float velocidadEmbestida = 22f;
    [SerializeField]
    private float duracionPreparacion = 0.5f;
    [SerializeField]
    private float duracionEmbestida = 0.3f;
    [SerializeField]
    private float duracionRecuperacion = 0.8f;
    [SerializeField]
    private float radioImpacto = 0.7f;
    [SerializeField]
    private int danio = 3;
    [SerializeField]
    private float velocidadRetroceso = 5f;
    [SerializeField]
    private float duracionRetroceso = 0.15f;
    [Header("Animaciones del modelo enemigo")]
    [SerializeField]
    private Animator animador;
    [SerializeField]
    private float longitudAnimacionAtaque = 1f;
    [SerializeField]
    private float longitudAnimacionMuerte = 0f;
    private enum Estado
    {
        Buscando,
        Persiguiendo,
        Preparando,
        Embistiendo,
        Recuperando,
        Retrocediendo
    }

    private Estado estadoActual = Estado.Buscando;
    private Rigidbody rb;
    private Collider colision;
    private Vector3 Centro => colision != null ? colision.bounds.center : transform.position + Vector3.up;
    private Vector3 direccionEmbestida;
    private float tiempoRestante;
    private bool golpeAplicado, muerto;
    private string animacionActual;
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colision = GetComponent<Collider>();
        if (animador == null)
            animador = GetComponentInChildren<Animator>();
        if (animador != null)
            animador.applyRootMotion = false;
        if (controlPersonajes == null)
            controlPersonajes = FindFirstObjectByType<ControlPersonajes>();
    }

    private void Start() => Reproducir("Idle");
    private void FixedUpdate()
    {
        if(EstadoImpactoEnemigo.ImpideActuar(this)){EstadoImpactoEnemigo.FrenarSiLibre(this);if(EstadoImpactoEnemigo.ComboEnCurso){golpeAplicado=true;estadoActual=Estado.Recuperando;tiempoRestante=Mathf.Max(tiempoRestante,.4f);}return;}
        if (muerto)
            return;
        switch (estadoActual)
        {
            case Estado.Buscando:
            case Estado.Persiguiendo:
                BuscarJugador();
                break;
            case Estado.Preparando:
                Frenar();
                SeguirObjetivo(300);
                tiempoRestante -= Time.fixedDeltaTime;
                if (tiempoRestante <= 0f)
                {
                    estadoActual = Estado.Embistiendo;
                    tiempoRestante = duracionEmbestida;
                    // Continuar el ataque desde la pose de anticipacion.
                    Reproducir("Embestir", longitudAnimacionAtaque * 0.75f / Mathf.Max(0.01f, duracionEmbestida), 0.25f);
                }

                break;
            case Estado.Embistiendo:
                SeguirObjetivo(100);
                if (!PuedeAvanzar(direccionEmbestida, velocidadEmbestida))
                {
                    Recuperar();
                    break;
                }
                rb.linearVelocity = new Vector3(direccionEmbestida.x * velocidadEmbestida, rb.linearVelocity.y, direccionEmbestida.z * velocidadEmbestida);
                ComprobarImpacto();
                tiempoRestante -= Time.fixedDeltaTime;
                if (tiempoRestante <= 0f)
                    Recuperar();

                break;
            case Estado.Recuperando:
            case Estado.Retrocediendo:
                if (estadoActual == Estado.Recuperando)
                    Frenar();
                tiempoRestante -= Time.fixedDeltaTime;
                if (tiempoRestante <= 0f)
                {
                    Frenar();
                    estadoActual = Estado.Buscando;
                    Reproducir("Idle");
                }

                break;
        }
    }

    private void BuscarJugador()
    {
        // Se consulta cada paso para seguir siempre al personaje controlado.
        Frenar();
        if (controlPersonajes == null)
        {
            Esperar();
            return;
        }
        Transform objetivo = controlPersonajes.ObtenerPersonajeActual();
        if (objetivo == null || !objetivo.gameObject.activeInHierarchy)
        {
            Esperar();
            return;
        }
        var objetivoCol = objetivo.GetComponent<Collider>();
        Vector3 haciaJugador = (objetivoCol != null ? objetivoCol.bounds.center : objetivo.position) - Centro;
        if (haciaJugador.sqrMagnitude > distanciaDeteccion * distanciaDeteccion)
        {
            Esperar();
            return;
        }
        if (!VeObjetivo(objetivo, Centro, haciaJugador))
        {
            Esperar();
            return;
        }
        haciaJugador.y = 0f;
        if (haciaJugador.sqrMagnitude < 0.001f)
        {
            Esperar();
            return;
        }
        direccionEmbestida = haciaJugador.normalized;
        // Girar el objeto fisico conserva exactamente el ajuste local del modelo.
        rb.MoveRotation(Quaternion.LookRotation(direccionEmbestida));
        if (haciaJugador.sqrMagnitude > distanciaEmbestida * distanciaEmbestida)
        {
            if (velocidadAcercamiento <= 0f || !PuedeAvanzar(direccionEmbestida, velocidadAcercamiento))
            {
                Esperar();
                return;
            }
            estadoActual = Estado.Persiguiendo;
            rb.linearVelocity = direccionEmbestida * velocidadAcercamiento + Vector3.up * rb.linearVelocity.y;
            Reproducir("Run");
            return;
        }
        if (!PuedeAvanzar(direccionEmbestida, velocidadEmbestida))
        {
            Esperar();
            return;
        }
        Frenar();
        golpeAplicado = false;
        estadoActual = Estado.Preparando;
        tiempoRestante = duracionPreparacion;
        Reproducir("Preparar", longitudAnimacionAtaque * 0.25f / Mathf.Max(0.01f, duracionPreparacion));
    }
    private void SeguirObjetivo(float grados)
    {
        if(controlPersonajes==null)return;var t=controlPersonajes.ObtenerPersonajeActual();if(t==null||!t.gameObject.activeInHierarchy)return;
        Vector3 hacia=Vector3.ProjectOnPlane(t.position-transform.position,Vector3.up);
        if(hacia.sqrMagnitude<.01f||hacia.magnitude>distanciaDeteccion)return;
        direccionEmbestida=Vector3.RotateTowards(direccionEmbestida,hacia.normalized,grados*Mathf.Deg2Rad*Time.fixedDeltaTime,0).normalized;rb.MoveRotation(Quaternion.LookRotation(direccionEmbestida));
    }

    private void Esperar()
    {
        estadoActual = Estado.Buscando;
        Reproducir("Idle");
    }

    private void Recuperar()
    {
        Frenar();
        estadoActual = Estado.Recuperando;
        tiempoRestante = duracionRecuperacion;
        Reproducir("Idle");
    }

    private bool PuedeAvanzar(Vector3 direccion, float velocidad)
    {
        if (colision == null)
            return false;
        Bounds limites = colision.bounds;
        float paso = Mathf.Max(0f, velocidad) * Time.fixedDeltaTime + margenObstaculos;
        // Barrer el cuerpo completo evita cruzar paredes incluso durante la carga.
        foreach (RaycastHit hit in rb.SweepTestAll(direccion, paso, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform))
                continue;
            if ((capasEscenario.value & (1 << hit.collider.gameObject.layer)) != 0 &&
                Vector3.Dot(hit.normal, direccion) < -0.1f)
                return false;
        }

        // Comprobar el apoyo actual y el frente de ambos lados, no el pivote del modelo.
        float frente = Mathf.Abs(direccion.x) * limites.extents.x + Mathf.Abs(direccion.z) * limites.extents.z;
        Vector3 lateral = Vector3.Cross(Vector3.up, direccion);
        float ancho = Mathf.Abs(lateral.x) * limites.extents.x + Mathf.Abs(lateral.z) * limites.extents.z;
        Vector3 pies = new Vector3(limites.center.x, limites.min.y, limites.center.z);
        Vector3 adelante = pies + direccion * (frente + paso);
        return HaySuelo(pies) && HaySuelo(adelante) &&
            HaySuelo(adelante + lateral * ancho * 0.8f) &&
            HaySuelo(adelante - lateral * ancho * 0.8f);
    }

    private bool HaySuelo(Vector3 pies)
    {
        foreach (RaycastHit hit in Physics.RaycastAll(pies + Vector3.up * 0.1f, Vector3.down,
            profundidadSuelo + 0.1f, capasEscenario, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(transform) && hit.normal.y >= 0.5f)
                return true;
        }
        return false;
    }

    private void ComprobarImpacto()
    {
        if(EstadoImpactoEnemigo.ComboEnCurso)return;
        if (golpeAplicado)
            return;
        Vector3 extension = colision != null ? colision.bounds.extents : Vector3.one * radioImpacto;
        extension += Vector3.one * 0.22f;
        Vector3 centro = Centro + direccionEmbestida * 0.25f;
        foreach (Collider alcanzado in Physics.OverlapBox(centro, extension, Quaternion.identity, capaJugador, QueryTriggerInteraction.Ignore))
        {
            VidaRobot vida = alcanzado.GetComponentInParent<VidaRobot>();
            MovimientoRobot movimiento = alcanzado.GetComponentInParent<MovimientoRobot>();
            if (vida == null || movimiento == null || !movimiento.EstaControlado() || !vida.EstaVivo())
                continue;
            if (!VeObjetivo(movimiento.transform, Centro, alcanzado.bounds.center - Centro))
                continue;
            vida.RecibirDanio(danio);
            golpeAplicado = true;
            break;
        }
    }

    private bool VeObjetivo(Transform objetivo, Vector3 origen, Vector3 rumbo)
    {
        var hits = Physics.RaycastAll(origen, rumbo.normalized, rumbo.magnitude + 0.05f, capasVision, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform))
                continue;
            var actor = hit.collider.GetComponentInParent<MovimientoRobot>();
            if (actor != null && !actor.EstaControlado())
                continue;
            return hit.collider.transform == objetivo || hit.collider.transform.IsChildOf(objetivo);
        }

        return false;
    }

    private void Frenar() => rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
    public void RecibirEmpuje(Vector3 direccion)
    {
        if (muerto)
            return;
        direccion.y = 0f;
        direccion = direccion.normalized;
        rb.linearVelocity = new Vector3(direccion.x * velocidadRetroceso, rb.linearVelocity.y, direccion.z * velocidadRetroceso);
        estadoActual = Estado.Retrocediendo;
        tiempoRestante = duracionRetroceso;
        Reproducir("Idle");
    }

    public float Morir()
    {
        if (muerto)
            return 0f;
        muerto = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false;
        bool tieneMuerte = Reproducir("Muerte");
        enabled = false;
        return tieneMuerte ? Mathf.Max(0f, longitudAnimacionMuerte) : 0f;
    }

    public void RecibirLanzamiento(Vector3 direccion,float horizontal,float vertical)
    {
        if(muerto)return;
        estadoActual=Estado.Retrocediendo;tiempoRestante=Mathf.Max(.75f,vertical/Mathf.Max(1,Mathf.Abs(Physics.gravity.y))*2);
        rb.linearVelocity=Vector3.ProjectOnPlane(direccion,Vector3.up).normalized*horizontal+Vector3.up*vertical;Reproducir("Idle");
    }

    private bool Reproducir(string estado, float velocidad = 1f, float inicio = 0f)
    {
        if (animador == null || animador.runtimeAnimatorController == null)
            return false;
        int hash = Animator.StringToHash("Base Layer." + estado);
        if (!animador.HasState(0, hash))
            return false;
        if (animacionActual == estado)
            return true;
        animacionActual = estado;
        animador.SetFloat("VelocidadAccion", velocidad);
        animador.Play(hash, 0, inicio);
        return true;
    }
}
