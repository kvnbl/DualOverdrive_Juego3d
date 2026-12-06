using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo))]
public class EnemigoTirador : MonoBehaviour, IRespuestaMuerteEnemigo
{
    [SerializeField]
    private ControlPersonajes controlPersonajes;
    [SerializeField]
    private Animator animador;
    [SerializeField]
    private Transform puntoDisparo;
    [SerializeField]
    private GameObject prefabProyectil;
    [SerializeField]
    private LayerMask capasVision = CapasJuego.DisparoEnemigo;
    [SerializeField]
    private float alcance = 15f;
    [SerializeField]
    private float preparacion = 0.7f;
    [SerializeField]
    private int disparosRafaga = 3;
    [SerializeField]
    private float intervaloRafaga = 0.2f;
    [SerializeField]
    private float recarga = 1.8f;
    [SerializeField]
    private float velocidadBala = 11f;
    [SerializeField]
    private float duracionMuerte = 0.6f;
    [Header("Desplazamiento lateral")]
    [SerializeField, Min(0)]
    private float velocidadLateral = 2.4f;
    [SerializeField, Min(1)]
    private float radioPatrulla = 3.5f;
    [SerializeField, Min(1)]
    private float distanciaSegura = 7f;
    [SerializeField, Min(1)]
    private int danio = 2;
    private Vector3 puntoInicial;
    private int lado = 1;
    private float siguienteCambio;
    private Collider colision;
    private bool caminando;
    private float finEmpuje;
    private enum Estado
    {
        Buscando,
        Apuntando,
        Disparando,
        Recargando
    }

    private Estado estado;
    private Rigidbody cuerpo;
    private VidaEnemigo vida;
    private float tiempo;
    private int disparos;
    private Vector3 direccion;
    private bool muerto;
    private Vector3 Origen => puntoDisparo != null ? puntoDisparo.position : transform.position + Vector3.up * 0.25f;
    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        vida = GetComponent<VidaEnemigo>();
        colision = GetComponent<Collider>();
        puntoInicial = transform.position;
        lado = Random.value < 0.5f ? -1 : 1;
        siguienteCambio = Time.time + Random.Range(1.5f, 3f);
        if (controlPersonajes == null)
            controlPersonajes = FindFirstObjectByType<ControlPersonajes>();
        if (animador == null)
            animador = GetComponentInChildren<Animator>();
        if (animador != null)
            animador.applyRootMotion = false;
    }

    private void Start()
    {
        puntoInicial = transform.position;
        Animar("Idle");
    }

    private Transform Objetivo()
    {
        if (controlPersonajes == null)
            return null;
        var t = controlPersonajes.ObtenerPersonajeActual();
        return t != null && t.gameObject.activeInHierarchy ? t : null;
    }

    private bool Visible(Transform objetivo)
    {
        if (objetivo == null || (objetivo.position - Origen).sqrMagnitude > alcance * alcance)
            return false;
        var objetivoCol = objetivo.GetComponent<Collider>();
        Vector3 hacia = (objetivoCol != null ? objetivoCol.bounds.center : objetivo.position) - Origen;
        var impactos = Physics.RaycastAll(Origen, hacia.normalized, hacia.magnitude, capasVision, QueryTriggerInteraction.Ignore);
        System.Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in impactos)
        {
            var companero = hit.collider.GetComponentInParent<MovimientoRobot>();
            if (companero != null && !companero.EstaControlado())
                continue;
            return hit.collider.transform == objetivo || hit.collider.transform.IsChildOf(objetivo);
        }

        return false;
    }

    private void FixedUpdate()
    {
        if(EstadoImpactoEnemigo.ImpideActuar(this)){EstadoImpactoEnemigo.FrenarSiLibre(this);return;}
        if (muerto || !vida.EstaVivo())
            return;
        if (Time.time < finEmpuje)
            return;
        var objetivo = Objetivo();
        tiempo -= Time.fixedDeltaTime;
        if (estado == Estado.Buscando || estado == Estado.Recargando)
            MoverLateral(objetivo);
        else
        {
            cuerpo.linearVelocity = new Vector3(0, cuerpo.linearVelocity.y, 0);
            Locomocion(false);
        }

        if (estado == Estado.Buscando)
        {
            if (!Visible(objetivo))
                return;
            estado = Estado.Apuntando;
            tiempo = preparacion;
            Locomocion(false);
            Animar("Idle");
            cuerpo.linearVelocity = new Vector3(0, cuerpo.linearVelocity.y, 0);
        }

        if (estado == Estado.Apuntando)
        {
            if (!Visible(objetivo))
            {
                Cancelar();
                return;
            }

            var objetivoCol = objetivo.GetComponent<Collider>();
            direccion = ((objetivoCol != null ? objetivoCol.bounds.center : objetivo.position) - Origen).normalized;
            Vector3 horizontal = Vector3.ProjectOnPlane(direccion, Vector3.up);
            if (horizontal.sqrMagnitude > 0.01f)
                cuerpo.MoveRotation(Quaternion.LookRotation(horizontal));
            if (tiempo > 0)
                return;
            estado = Estado.Disparando;
            disparos = 0;
            tiempo = 0;
        }

        if (estado == Estado.Disparando && tiempo <= 0)
        {
            if (objetivo == null)
            {
                Cancelar();
                return;
            }

            Animar("Shoot");
            AudioManager.Reproducir(SonidoJuego.DisparoEnemigo, Origen);
            // Mantener la direccion elegida al terminar de apuntar deja una oportunidad de esquivar.
            var bala = new GameObject("BalaEnemigo");
            bala.transform.position = Origen;
            float abanico = (disparos - (disparosRafaga - 1) * 0.5f) * 4f;
            bala.AddComponent<ProyectilEnemigo>().Preparar(prefabProyectil, Quaternion.AngleAxis(abanico, Vector3.up) * direccion, velocidadBala, alcance, danio, capasVision);
            disparos++;
            tiempo = intervaloRafaga;
            if (disparos >= disparosRafaga)
            {
                estado = Estado.Recargando;
                tiempo = recarga;
            }
        }

        if (estado == Estado.Recargando && tiempo <= 0)
        {
            estado = Estado.Buscando;
            if (!caminando)
                Animar("Idle");
        }
    }

    private void MoverLateral(Transform objetivo)
    {
        if (objetivo == null)
        {
            cuerpo.linearVelocity = new Vector3(0, cuerpo.linearVelocity.y, 0);
            Locomocion(false);
            return;
        }

        Vector3 hacia = Vector3.ProjectOnPlane(objetivo.position - transform.position, Vector3.up);
        Vector3 rumbo = Vector3.Cross(Vector3.up, hacia.normalized) * lado;
        if (hacia.magnitude < distanciaSegura)
            rumbo = (rumbo - hacia.normalized * 0.65f).normalized;
        if (Time.time >= siguienteCambio)
        {
            lado = -lado;
            siguienteCambio = Time.time + Random.Range(2f, 3.5f);
        }

        Vector3 siguiente = transform.position + rumbo * 0.6f;
        Vector3 centro = colision != null ? colision.bounds.center : transform.position + Vector3.up;
        bool fuera = Vector3.ProjectOnPlane(siguiente - puntoInicial, Vector3.up).sqrMagnitude > radioPatrulla * radioPatrulla;
        if (fuera && Vector3.Dot(rumbo, puntoInicial - transform.position) > 0)
            fuera = false;
        bool pared = Physics.SphereCast(centro, 0.28f, rumbo, out _, 0.8f, CapasJuego.Escenario, QueryTriggerInteraction.Ignore);
        bool suelo = Physics.Raycast(siguiente + Vector3.up * 1.5f, Vector3.down, out _, 3f, CapasJuego.Escenario, QueryTriggerInteraction.Ignore);
        if (fuera || pared || !suelo)
        {
            lado = -lado;
            cuerpo.linearVelocity = new Vector3(0, cuerpo.linearVelocity.y, 0);
            Locomocion(false);
            return;
        }

        cuerpo.linearVelocity = rumbo * velocidadLateral + Vector3.up * cuerpo.linearVelocity.y;
        if (rumbo.sqrMagnitude > 0.01f)
            cuerpo.MoveRotation(Quaternion.RotateTowards(cuerpo.rotation, Quaternion.LookRotation(rumbo), 360 * Time.fixedDeltaTime));
        Locomocion(velocidadLateral > 0);
    }

    private void Locomocion(bool mover)
    {
        if (caminando == mover)
            return;
        caminando = mover;
        Animar(mover ? "Walk" : "Idle");
    }

    private void Cancelar()
    {
        estado = Estado.Buscando;
        Animar("Idle");
    }

    public void RecibirEmpuje(Vector3 rumbo)
    {
        if (muerto)
            return;
        estado = Estado.Recargando;
        tiempo = 0.4f;
        finEmpuje = Time.time + 0.18f;
        Locomocion(false);
        cuerpo.linearVelocity = Vector3.ProjectOnPlane(rumbo, Vector3.up).normalized * 3f + Vector3.up * cuerpo.linearVelocity.y;
        Animar("Idle");
    }

    public float Morir()
    {
        if (muerto)
            return 0;
        muerto = true;
        cuerpo.linearVelocity = Vector3.zero;
        cuerpo.angularVelocity = Vector3.zero;
        cuerpo.isKinematic = true;
        foreach (var c in GetComponentsInChildren<Collider>())
            c.enabled = false;
        bool animacion = Animar("Muerte");
        enabled = false;
        return animacion ? duracionMuerte : 0;
    }

    public void RecibirLanzamiento(Vector3 rumbo,float horizontal,float vertical)
    {
        if(muerto)return;
        estado=Estado.Recargando;tiempo=.4f;finEmpuje=Time.time+Mathf.Max(.75f,vertical/Mathf.Max(1,Mathf.Abs(Physics.gravity.y))*2);
        Locomocion(false);cuerpo.linearVelocity=Vector3.ProjectOnPlane(rumbo,Vector3.up).normalized*horizontal+Vector3.up*vertical;Animar("Idle");
    }

    private bool Animar(string nombre)
    {
        if (animador == null || animador.runtimeAnimatorController == null)
            return false;
        int hash = Animator.StringToHash("Base Layer." + nombre);
        if (!animador.HasState(0, hash))
            return false;
        animador.Play(hash, 0, 0);
        return true;
    }
}
