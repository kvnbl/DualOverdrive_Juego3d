using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(VidaEnemigo))]
public class JefeSpiderTank : MonoBehaviour, IRespuestaMuerteEnemigo
{
    [SerializeField]
    private ControlPersonajes control;
    [SerializeField]
    private PuertaIndustrial puertaEntrada;
    [SerializeField]
    private GameObject prefabBala;
    [SerializeField]
    private Transform visual, puntoDisparo;
    [SerializeField]
    private float radioActivacion = 21f;
    [SerializeField]
    private float alturaSuelo = 4f;
    [SerializeField, Min(0.2f)]
    private float recuperacion = 1.8f;
    [Header("Movimiento y embestida")]
    [SerializeField, Min(0)]
    private float velocidadMovimiento = 1.5f;
    [SerializeField, Min(1)]
    private float velocidadEmbestida = 12f;
    [SerializeField, Min(0.1f)]
    private float anticipacionEmbestida = 1.1f;
    [SerializeField, Min(1)]
    private int danioDisparo = 2, danioEmbestida = 3;
    [SerializeField]
    private Vector2 tamanoZona = new Vector2(26f, 26f);
    private Vector2 limiteX, limiteZ;
    private Rigidbody cuerpo;
    private Collider colision;
    private bool embistiendo, preparandoCarga, puedeCaminar;
    private Vector3 direccionCarga;
    private readonly HashSet<VidaRobot> alcanzados = new HashSet<VidaRobot>();
    private VidaEnemigo vida;
    private int patron;
    private bool rutinaActiva;
    private Vector3 posicionVisual;
    private BoxCollider limitesSala;
    private readonly List<GameObject> balas = new List<GameObject>();
    public bool Activo { get; private set; }

    public bool Derrotado { get; private set; }

    public string EstadoMovimiento { get; private set; } = "Inactivo";
    public float PorcentajeVida => vida != null ? (float)vida.ObtenerVidaActual() / Mathf.Max(1, vida.ObtenerVidaMaxima()) : 1;
    private bool FaseDos => PorcentajeVida <= 0.5f;
    private Transform Objetivo => control != null ? control.ObtenerPersonajeActual() : null;
    private void Awake()
    {
        vida = GetComponent<VidaEnemigo>();
        if (control == null)
            control = FindFirstObjectByType<ControlPersonajes>();
        cuerpo = GetComponent<Rigidbody>();
        colision = GetComponent<Collider>();
        limiteX = new Vector2(transform.position.x - tamanoZona.x * 0.5f, transform.position.x + tamanoZona.x * 0.5f);
        limiteZ = new Vector2(transform.position.z - tamanoZona.y * 0.5f, transform.position.z + tamanoZona.y * 0.5f);
        if (Physics.Raycast(transform.position + Vector3.up * 5f, Vector3.down, out RaycastHit suelo,
            20f, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
            alturaSuelo = suelo.point.y;
        else alturaSuelo = transform.position.y;
        if (visual != null)
            posicionVisual = visual.localPosition;
    }

    private void Update()
    {
        if (Derrotado || Objetivo == null || !Objetivo.gameObject.activeInHierarchy)
            return;
        if (!Activo)
        {
            if (Vector3.ProjectOnPlane(Objetivo.position - transform.position, Vector3.up).sqrMagnitude > radioActivacion * radioActivacion)
                return;
            Activar();
        }

        if (visual != null)
            visual.localPosition = posicionVisual + Vector3.up * Mathf.Sin(Time.time * 3) * 0.035f;
        if (!rutinaActiva)
            StartCoroutine(Atacar());
    }

    private void FixedUpdate()
    {
        if (!Activo || Derrotado || Objetivo == null || cuerpo == null)
            return;
        EstadoMovimiento = "Esperando";
        Vector3 mirada = Vector3.ProjectOnPlane(Objetivo.position - cuerpo.position, Vector3.up);
        if (!embistiendo && !preparandoCarga && mirada.sqrMagnitude > 0.01f)
            cuerpo.MoveRotation(Quaternion.RotateTowards(cuerpo.rotation, Quaternion.LookRotation(mirada), 45 * Time.fixedDeltaTime));
        Vector3 rumbo = embistiendo ? direccionCarga : Vector3.zero;
        if (!embistiendo && puedeCaminar)
        {
            Vector3 hacia = Vector3.ProjectOnPlane(Objetivo.position - transform.position, Vector3.up);
            rumbo = Vector3.Cross(Vector3.up, hacia.normalized) * Mathf.Sign(Mathf.Sin(Time.time * 0.35f));
            if (hacia.magnitude < 9)
                rumbo = (rumbo - hacia.normalized * 0.6f).normalized;
        }

        float paso = (embistiendo ? velocidadEmbestida * (FaseDos ? 1.15f : 1) : velocidadMovimiento) * Time.fixedDeltaTime;
        Vector3 destino = cuerpo.position + rumbo * paso;
        if (limitesSala != null)
        {
            Vector3 local = limitesSala.transform.InverseTransformPoint(destino);
            Vector3 centroZona = limitesSala.center;
            Vector3 mitad = limitesSala.size * 0.5f;
            Vector3 escalaZona = limitesSala.transform.lossyScale;
            float radio = colision != null ? Mathf.Max(colision.bounds.extents.x, colision.bounds.extents.z) : 1f;
            float margenX = Mathf.Min(mitad.x, radio / Mathf.Max(0.01f, Mathf.Abs(escalaZona.x)));
            float margenZ = Mathf.Min(mitad.z, radio / Mathf.Max(0.01f, Mathf.Abs(escalaZona.z)));
            local.x = Mathf.Clamp(local.x, centroZona.x - mitad.x + margenX, centroZona.x + mitad.x - margenX);
            local.z = Mathf.Clamp(local.z, centroZona.z - mitad.z + margenZ, centroZona.z + mitad.z - margenZ);
            destino = limitesSala.transform.TransformPoint(local);
        }
        else
        {
            destino.x = Mathf.Clamp(destino.x, limiteX.x, limiteX.y);
            destino.z = Mathf.Clamp(destino.z, limiteZ.x, limiteZ.y);
        }
        Vector3 desplazamiento = destino - cuerpo.position;
        if (colision != null && desplazamiento.sqrMagnitude > 0.00001f)
        {
            Bounds b = colision.bounds;
            Vector3 centro = new Vector3(b.center.x, alturaSuelo + 1.2f, b.center.z);
            Vector3 extension = new Vector3(b.extents.x * 0.92f, 0.55f, b.extents.z * 0.92f);
            var impactos = Physics.BoxCastAll(centro, extension, desplazamiento.normalized, Quaternion.identity, desplazamiento.magnitude + 0.08f, CapasJuego.Escenario, QueryTriggerInteraction.Ignore);
            foreach (var hit in impactos)
            {
                if (hit.collider.transform.IsChildOf(transform) || hit.collider.bounds.max.y <= alturaSuelo + 0.3f)
                    continue;
                EstadoMovimiento = "Bloqueado: " + hit.collider.name;
                if (embistiendo)
                    embistiendo = false;
                return;
            }
        }

        cuerpo.MovePosition(destino);
        if (desplazamiento.sqrMagnitude > 0.00001f)
            EstadoMovimiento = embistiendo ? "Embestida" : "Patrulla";
        if (embistiendo && colision != null)
        {
            Bounds b = colision.bounds;
            foreach (var c in Physics.OverlapBox(b.center + direccionCarga * 0.4f, b.extents + Vector3.one * 0.3f, Quaternion.identity, 1 << 3, QueryTriggerInteraction.Ignore))
            {
                var v = c.GetComponentInParent<VidaRobot>();
                var mover = c.GetComponentInParent<MovimientoRobot>();
                if (v == null || mover == null || !mover.EstaControlado() || !v.EstaVivo() || alcanzados.Contains(v))
                    continue;
                if (Physics.Linecast(b.center, c.bounds.center, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
                    continue;
                v.RecibirDanio(danioEmbestida);
                alcanzados.Add(v);
            }

            if (desplazamiento.sqrMagnitude < 0.00001f)
                embistiendo = false;
        }
    }

    public void ConfigurarSala(BoxCollider zona) => limitesSala = zona;

    public void Activar()
    {
        if (Activo || Derrotado) return;
        Activo = true;
        if (puertaEntrada != null) puertaEntrada.Bloquear(true);
    }

    private IEnumerator Atacar()
    {
        rutinaActiva = true;
        puedeCaminar = false;
        AudioManager.Reproducir(SonidoJuego.AlertaJefe, transform.position);
        if (patron == 0)
        {
            yield return new WaitForSeconds(FaseDos ? 0.75f : 1f);
            for (int rafaga = 0; rafaga < (FaseDos ? 3 : 2); rafaga++)
            {
                if (Objetivo == null)
                    break;
                Vector3 direccion = (Objetivo.position - puntoDisparo.position).normalized;
                int cantidad = FaseDos ? 7 : 5;
                for (int i = 0; i < cantidad; i++)
                    Disparar(Quaternion.AngleAxis((i - (cantidad - 1) * 0.5f) * 10, Vector3.up) * direccion, puntoDisparo.position);
                yield return new WaitForSeconds(FaseDos ? 0.5f : 0.7f);
            }
        }
        else if (patron == 1)
        {
            for (int i = 0; i < (FaseDos ? 4 : 2); i++)
            {
                if (Objetivo == null)
                    break;
                Vector3 destino = Objetivo.position;
                if (Objetivo.TryGetComponent(out Rigidbody cuerpo))
                    destino += Vector3.ProjectOnPlane(cuerpo.linearVelocity, Vector3.up) * 0.25f;
                if (Physics.Raycast(destino + Vector3.up * 5, Vector3.down, out RaycastHit piso, 30, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
                    destino = piso.point;
                else
                    destino.y = alturaSuelo;
                float radio = FaseDos ? 3.2f : 2.7f;
                yield return new WaitForSeconds(FaseDos ? 0.3f : 0.45f);
                MisilAreaJefe.Lanzar(puntoDisparo.position, destino, radio, FaseDos ? 0.85f : 1.05f);
                yield return new WaitForSeconds(0.35f);
            }
        }
        else if (patron == 2)
        {
            yield return new WaitForSeconds(1f);
            for (int anillo = 0; anillo < (FaseDos ? 3 : 2); anillo++)
            {
                int cantidad = FaseDos ? 14 : 12;
                for (int i = 0; i < cantidad; i++)
                    Disparar(Quaternion.Euler(0, (i + anillo * 0.5f) * 360f / cantidad, 0) * Vector3.forward, transform.position + Vector3.up * 1.05f);
                yield return new WaitForSeconds(FaseDos ? 0.5f : 0.75f);
            }
        }
        else
        {
            if (Objetivo != null)
            {
                preparandoCarga = true;
                direccionCarga = Vector3.ProjectOnPlane(Objetivo.position - transform.position, Vector3.up).normalized;
                if (direccionCarga.sqrMagnitude < 0.01f)
                    direccionCarga = transform.forward;
                if (cuerpo != null)
                    cuerpo.rotation = Quaternion.LookRotation(direccionCarga);
                else
                    transform.rotation = Quaternion.LookRotation(direccionCarga);
                yield return new WaitForSeconds(FaseDos ? anticipacionEmbestida * 0.8f : anticipacionEmbestida);
                preparandoCarga = false;
                alcanzados.Clear();
                embistiendo = true;
                float fin = Time.time + 1.1f;
                AudioManager.Reproducir(SonidoJuego.DashDron, transform.position);
                while (embistiendo && Time.time < fin)
                    yield return new WaitForFixedUpdate();
                embistiendo = false;
            }
        }

        // Ventana segura para acercarse con el sable.
        puedeCaminar = true;
        yield return new WaitForSeconds(FaseDos ? recuperacion * 0.8f : recuperacion);
        patron = (patron + 1) % 4;
        rutinaActiva = false;
    }

    private void Disparar(Vector3 direccion, Vector3 origen)
    {
        var bala = new GameObject("Bala_SpiderTank");
        bala.transform.position = origen;
        bala.AddComponent<ProyectilEnemigo>().Preparar(prefabBala, direccion, FaseDos ? 12f : 9f, 40, danioDisparo, CapasJuego.DisparoEnemigo);
        balas.RemoveAll(b => b == null);
        balas.Add(bala);
        AudioManager.Reproducir(SonidoJuego.DisparoEnemigo, origen, 0.65f);
    }

    public float Morir()
    {
        if (Derrotado)
            return -1;
        Derrotado = true;
        embistiendo = preparandoCarga = puedeCaminar = false;
        StopAllCoroutines();
        foreach (var bala in balas)
            if (bala != null)
                Destroy(bala);
        foreach (var misil in FindObjectsByType<MisilAreaJefe>(FindObjectsSortMode.None))
            Destroy(misil.gameObject);
        foreach (var c in GetComponentsInChildren<Collider>())
            c.enabled = false;
        if (puertaEntrada != null)
        {
            puertaEntrada.Bloquear(false);
            puertaEntrada.Abrir();
        }

        StartCoroutine(Destruccion());
        return -1;
    }

    private IEnumerator Destruccion()
    {
        for (int i = 0; i < 4; i++)
        {
            AudioManager.Reproducir(SonidoJuego.ExplosionJefe, transform.position, 0.7f);
            yield return new WaitForSeconds(0.2f);
        }

        try
        {
            DespieceJefe.Crear(visual);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e, this);
        }

        foreach (var r in GetComponentsInChildren<Renderer>())
            r.enabled = false;
        AudioManager.Reproducir(SonidoJuego.ExplosionJefe, transform.position);
        yield return new WaitForSeconds(0.5f);
        Vector3 p = transform.position;
        if (Physics.Raycast(p + Vector3.up * 4, Vector3.down, out RaycastHit suelo, 20, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
            p = suelo.point;
        var prefab = Resources.Load<GameObject>("Robot/NucleoVictoria");
        if (prefab != null)
            Instantiate(prefab, p + Vector3.up * 0.65f, Quaternion.identity);
        enabled = false;
    }
}
