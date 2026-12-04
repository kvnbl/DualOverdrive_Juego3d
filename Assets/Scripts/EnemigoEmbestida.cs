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
        if (muerto)
            return;
        switch (estadoActual)
        {
            case Estado.Buscando:
                Frenar();
                BuscarJugador();
                break;
            case Estado.Preparando:
                Frenar();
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
                rb.linearVelocity = new Vector3(direccionEmbestida.x * velocidadEmbestida, rb.linearVelocity.y, direccionEmbestida.z * velocidadEmbestida);
                ComprobarImpacto();
                tiempoRestante -= Time.fixedDeltaTime;
                if (tiempoRestante <= 0f)
                {
                    Frenar();
                    estadoActual = Estado.Recuperando;
                    tiempoRestante = duracionRecuperacion;
                    Reproducir("Idle");
                }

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
        if (controlPersonajes == null)
            return;
        Transform objetivo = controlPersonajes.ObtenerPersonajeActual();
        if (objetivo == null || !objetivo.gameObject.activeInHierarchy)
            return;
        var objetivoCol = objetivo.GetComponent<Collider>();
        Vector3 haciaJugador = (objetivoCol != null ? objetivoCol.bounds.center : objetivo.position) - Centro;
        if (haciaJugador.sqrMagnitude > distanciaDeteccion * distanciaDeteccion)
            return;
        if (!VeObjetivo(objetivo, Centro, haciaJugador))
            return;
        haciaJugador.y = 0f;
        if (haciaJugador.sqrMagnitude < 0.001f)
            return;
        direccionEmbestida = haciaJugador.normalized;
        // Girar el objeto fisico conserva exactamente el ajuste local del modelo.
        rb.MoveRotation(Quaternion.LookRotation(direccionEmbestida));
        golpeAplicado = false;
        estadoActual = Estado.Preparando;
        tiempoRestante = duracionPreparacion;
        Reproducir("Preparar", longitudAnimacionAtaque * 0.25f / Mathf.Max(0.01f, duracionPreparacion));
    }

    private void ComprobarImpacto()
    {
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

    private bool Reproducir(string estado, float velocidad = 1f, float inicio = 0f)
    {
        if (animador == null || animador.runtimeAnimatorController == null)
            return false;
        int hash = Animator.StringToHash("Base Layer." + estado);
        if (!animador.HasState(0, hash))
            return false;
        animador.SetFloat("VelocidadAccion", velocidad);
        animador.Play(hash, 0, inicio);
        return true;
    }
}
