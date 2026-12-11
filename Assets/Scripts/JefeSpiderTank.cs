using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(VidaEnemigo))]
public class JefeSpiderTank : MonoBehaviour, IRespuestaMuerteEnemigo
{
    [SerializeField]
    private ControlPersonajes control;
    [Header("Presentacion")]
    [SerializeField] bool esperarEntradaSala;
    [SerializeField] string nombreJefe="SPIDER TANK";
    [SerializeField,ColorUsage(false)] Color colorNombre=new Color(1,.08f,.04f);
    [SerializeField,Min(.1f)] float duracionNombre=3;
    [SerializeField]
    private PuertaIndustrial puertaEntrada;
    [SerializeField]
    private GameObject prefabBala;
    [SerializeField]
    private Transform visual, puntoDisparo;
    [SerializeField] private Transform[] puntosDisparo=System.Array.Empty<Transform>();
    [SerializeField,Min(.1f)] private float escalaBalas=1.8f;
    [SerializeField,Min(.05f)] private float radioBalas=.38f;
    private int siguienteArma;
    private bool estabaIncapacitado;
    public bool Incapacitado=>EstadoImpactoEnemigo.ImpideActuar(this)||(TryGetComponent<ResistenciaJefe>(out var r)&&r.Desprotegido);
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
    [SerializeField,Min(.2f)] float duracionEmbestida=.65f;
    AvisoAtaque avisoCarga;float restanteCarga;
    [SerializeField, Min(0.1f)]
    private float anticipacionEmbestida = 1.1f;
    [SerializeField, Min(1)]
    private int danioDisparo = 2, danioEmbestida = 3;
    [SerializeField, Min(1)] private int danioArea = 3;
    [SerializeField, Min(.5f)] private float ritmoAtaques = 1.2f;
    [SerializeField, Min(1f)] private float velocidadDisparo = 13f;
    [Header("Refuerzos dentro de la sala")]
    [SerializeField] private GameObject[] prefabsRefuerzos;
    [SerializeField, Min(1)] private int maximoRefuerzosVivos = 4;
    [SerializeField, Min(1)] private int refuerzosPorOleada = 2;
    [SerializeField, Min(1f)] private float primeraOleada = 6f;
    [SerializeField, Min(1f)] private float intervaloRefuerzos = 10f;
    [SerializeField, Min(1f)] private float distanciaSeguraRefuerzos = 6f;
    [Header("Destruccion")]
    [SerializeField] private GameObject prefabExplosion;
    [Header("Captura del robot")]
    [SerializeField] private JaulaEnergia prefabJaula;
    [SerializeField,Range(.1f,.9f)] private float umbralCaptura=.65f;
    private JaulaEnergia jaula;
    private bool capturaUsada,preparandoCaptura;
    private float reintentarCaptura;
    public bool RobotCapturado => jaula!=null&&!jaula.Liberada;
    private readonly List<VidaEnemigo> refuerzos = new List<VidaEnemigo>();
    private float proximaOleada;
    private Vector3 centroDestruccion;
    public int RefuerzosVivos { get { refuerzos.RemoveAll(e => e == null || !e.EstaVivo()); return refuerzos.Count; } }
    [SerializeField]
    private Vector2 tamanoZona = new Vector2(26f, 26f);
    private Vector2 limiteX, limiteZ;
    private Rigidbody cuerpo;
    private bool cinematicoEnCombate;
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
    public bool EnFaseFinal {get;private set;}
    public Transform Visual=>visual;
    public Transform BocaCanon=>puntosDisparo!=null&&puntosDisparo.Length>0&&puntosDisparo[0]!=null?puntosDisparo[0]:puntoDisparo;

    public string EstadoMovimiento { get; private set; } = "Inactivo";
    public float PorcentajeVida => vida != null ? vida.VidaActualExacta / Mathf.Max(1, vida.ObtenerVidaMaxima()) : 1;
    private bool FaseDos => PorcentajeVida <= 0.5f;
    private Transform Objetivo => control != null ? control.ObtenerPersonajeActual() : null;
    private void Awake()
    {
        vida = GetComponent<VidaEnemigo>();
        if (control == null)
            control = FindFirstObjectByType<ControlPersonajes>();
        cuerpo = GetComponent<Rigidbody>();
        cinematicoEnCombate=cuerpo!=null&&cuerpo.isKinematic;
        colision = GetComponent<Collider>();
        limiteX = new Vector2(transform.position.x - tamanoZona.x * 0.5f, transform.position.x + tamanoZona.x * 0.5f);
        limiteZ = new Vector2(transform.position.z - tamanoZona.y * 0.5f, transform.position.z + tamanoZona.y * 0.5f);
        if (Physics.Raycast(transform.position + Vector3.up * 5f, Vector3.down, out RaycastHit suelo,
            20f, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
            alturaSuelo = suelo.point.y;
        else alturaSuelo = transform.position.y;
        if (visual != null)
            posicionVisual = visual.localPosition;
        SecuenciaFinalJefe.Activa?.RegistrarJefe(this);
        if(esperarEntradaSala){vida.Protegido=true;if(cuerpo!=null){if(!cuerpo.isKinematic){cuerpo.linearVelocity=Vector3.zero;cuerpo.angularVelocity=Vector3.zero;}cuerpo.isKinematic=true;}}
    }

    private void Update()
    {
        if(EnFaseFinal)return;
        if(Incapacitado){if(!estabaIncapacitado)InterrumpirPorImpacto();estabaIncapacitado=true;return;}estabaIncapacitado=false;
        if (Derrotado || Objetivo == null || !Objetivo.gameObject.activeInHierarchy)
            return;
        if (!Activo)
        {
            if(esperarEntradaSala)return;
            if (Vector3.ProjectOnPlane(Objetivo.position - transform.position, Vector3.up).sqrMagnitude > radioActivacion * radioActivacion)
                return;
            Activar();
        }

        if (visual != null)
            visual.localPosition = posicionVisual + Vector3.up * Mathf.Sin(Time.time * 3) * 0.035f;
        if(RobotCapturado||preparandoCaptura)return;
        if(!capturaUsada&&Time.time>=reintentarCaptura&&PorcentajeVida<=umbralCaptura&&PuedeCapturar())
        {
            StopAllCoroutines();rutinaActiva=false;embistiendo=preparandoCarga=puedeCaminar=false;
            foreach(var b in balas)if(b!=null)Destroy(b);
            foreach(var m in FindObjectsByType<MisilAreaJefe>(FindObjectsSortMode.None))Destroy(m.gameObject);
            StartCoroutine(AvisarCaptura());return;
        }
        if (!rutinaActiva)
            StartCoroutine(Atacar());
        if (Time.time >= proximaOleada)
        {
            ConvocarRefuerzos();
            proximaOleada = Time.time + intervaloRefuerzos * (FaseDos ? .75f : 1f);
        }
    }

    private void FixedUpdate()
    {
        if(EnFaseFinal)return;
        if(Incapacitado)return;
        if (!Activo || Derrotado || Objetivo == null || cuerpo == null)
            return;
        if(preparandoCaptura){EstadoMovimiento="Preparando captura";return;}
        EstadoMovimiento = "Esperando";
        Vector3 mirada = Vector3.ProjectOnPlane(Objetivo.position - cuerpo.position, Vector3.up);
        if (!embistiendo && !preparandoCarga && mirada.sqrMagnitude > 0.01f)
            cuerpo.MoveRotation(Quaternion.RotateTowards(cuerpo.rotation, Quaternion.LookRotation(mirada), 45 * Time.fixedDeltaTime));
        Vector3 rumbo = embistiendo ? direccionCarga : Vector3.zero;
        if (!embistiendo && (puedeCaminar||RobotCapturado))
        {
            Vector3 hacia = Vector3.ProjectOnPlane(Objetivo.position - transform.position, Vector3.up);
            rumbo = Vector3.Cross(Vector3.up, hacia.normalized) * Mathf.Sign(Mathf.Sin(Time.time * 0.35f));
            if (hacia.magnitude < 9)
                rumbo = (rumbo - hacia.normalized * 0.6f).normalized;
        }

        float paso = (embistiendo ? velocidadEmbestida * (FaseDos ? 1.15f : 1) : velocidadMovimiento) * Time.fixedDeltaTime;
        if(embistiendo)paso=Mathf.Min(paso,restanteCarga);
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
            Vector3 extensionBarrido=b.extents+new Vector3(Mathf.Abs(desplazamiento.x),Mathf.Abs(desplazamiento.y),Mathf.Abs(desplazamiento.z))*.5f+Vector3.one*.15f;
            foreach (var c in Physics.OverlapBox(b.center+desplazamiento*.5f,extensionBarrido,Quaternion.identity,1<<3,QueryTriggerInteraction.Ignore))
            {
                var v = c.GetComponentInParent<VidaRobot>();
                var mover = c.GetComponentInParent<MovimientoRobot>();
                if (v == null || mover == null || !mover.EstaControlado() || !v.EstaVivo() || alcanzados.Contains(v))
                    continue;
                if (Physics.Linecast(b.center, c.bounds.center, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
                    continue;
                int antes=v.ObtenerVidaActual();v.RecibirDanio(danioEmbestida);
                if(v.EstaVivo()&&v.ObtenerVidaActual()<antes)mover.RecibirEmpuje(direccionCarga);
                alcanzados.Add(v);
            }

            if (desplazamiento.sqrMagnitude < 0.00001f)
                embistiendo = false;
            restanteCarga=Mathf.Max(0,restanteCarga-desplazamiento.magnitude);if(restanteCarga<.05f)embistiendo=false;
        }
    }

    public void ConfigurarSala(BoxCollider zona) => limitesSala = zona;
    private bool PuedeCapturar()=>prefabJaula!=null&&control!=null&&control.Robot!=null&&control.Dron!=null&&control.Robot.gameObject.activeInHierarchy&&control.Dron.gameObject.activeInHierarchy&&control.Robot.EnSuelo&&!control.RobotAtrapado;
    private IEnumerator AvisarCaptura()
    {
        preparandoCaptura=true;AudioManager.Reproducir(SonidoJuego.AlertaJefe,transform.position);
        yield return new WaitForSeconds(1);
        IntentarCapturaRobot();preparandoCaptura=false;reintentarCaptura=Time.time+4;
    }
    public bool IntentarCapturaRobot()
    {
        if(capturaUsada||Derrotado||Incapacitado||!PuedeCapturar())return false;
        var nueva=Instantiate(prefabJaula,control.Robot.transform.position,Quaternion.identity);
        if(!nueva.Capturar(control)){Destroy(nueva.gameObject);return false;}
        jaula=nueva;capturaUsada=true;rutinaActiva=false;vida.Protegido=true;
        nueva.AlLiberar+=()=>{if(vida!=null)vida.Protegido=false;};return true;
    }

    public void Activar()
    {
        if (Activo || Derrotado) return;
        Activo = true;
        if(esperarEntradaSala){vida.Protegido=false;if(cuerpo!=null)cuerpo.isKinematic=cinematicoEnCombate;}
        PresentacionJefe.Mostrar(nombreJefe,colorNombre,duracionNombre);
        proximaOleada = Time.time + primeraOleada;
        AudioManager.IniciarMusicaJefe();
        if (puertaEntrada != null) puertaEntrada.Bloquear(true);
    }

    private IEnumerator Atacar()
    {
        rutinaActiva = true;
        puedeCaminar = false;
        AudioManager.Reproducir(SonidoJuego.AlertaJefe, transform.position);
        if (patron == 0)
        {
            yield return PausaAtaque(FaseDos ? 0.75f : 1f);
            for (int rafaga = 0; rafaga < (FaseDos ? 3 : 2); rafaga++)
            {
                if (Objetivo == null)
                    break;
                Vector3 direccion = (Objetivo.position - puntoDisparo.position).normalized;
                int cantidad = FaseDos ? 7 : 5;
                for (int i = 0; i < cantidad; i++)
                    Disparar(Quaternion.AngleAxis((i - (cantidad - 1) * 0.5f) * 10, Vector3.up) * direccion, puntoDisparo.position);
                yield return PausaAtaque(FaseDos ? 0.5f : 0.7f);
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
                yield return PausaAtaque(FaseDos ? 0.3f : 0.45f);
                MisilAreaJefe.Lanzar(puntoDisparo.position, destino, radio, (FaseDos ? .85f : 1.05f) / ritmoAtaques, danioArea);
                yield return PausaAtaque(0.35f);
            }
        }
        else if (patron == 2)
        {
            yield return PausaAtaque(1f);
            for (int anillo = 0; anillo < (FaseDos ? 3 : 2); anillo++)
            {
                int cantidad = FaseDos ? 14 : 12;
                for (int i = 0; i < cantidad; i++)
                    Disparar(Quaternion.Euler(0, (i + anillo * 0.5f) * 360f / cantidad, 0) * Vector3.forward, transform.position + Vector3.up * 1.05f);
                yield return PausaAtaque(FaseDos ? 0.5f : 0.75f);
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
                restanteCarga=CalcularRecorridoCarga();
                float ancho=colision!=null?Vector3.Dot(new Vector3(Mathf.Abs(direccionCarga.z),0,Mathf.Abs(direccionCarga.x)),colision.bounds.extents)*2:3;
                avisoCarga=AvisoAtaque.Trayecto(new Vector3(transform.position.x,alturaSuelo,transform.position.z),direccionCarga,ancho,restanteCarga+Mathf.Max(1,colision!=null?colision.bounds.extents.z:1),Mathf.Max(.55f,anticipacionEmbestida/ritmoAtaques));
                yield return PausaAtaque(FaseDos ? anticipacionEmbestida * 0.8f : anticipacionEmbestida);
                LimpiarAvisoCarga();
                preparandoCarga = false;
                alcanzados.Clear();
                embistiendo = true;
                float fin=Time.time+duracionEmbestida;
                AudioManager.Reproducir(SonidoJuego.DashDron, transform.position);
                while (embistiendo && Time.time < fin)
                    yield return new WaitForFixedUpdate();
                embistiendo = false;
            }
        }

        // Ventana segura para acercarse con el sable.
        puedeCaminar = true;
        yield return PausaAtaque(FaseDos ? recuperacion * 0.8f : recuperacion);
        patron = (patron + 1) % 4;
        rutinaActiva = false;
    }

    private void Disparar(Vector3 direccion, Vector3 origen)
    {
        if(Incapacitado||Derrotado)return;
        if(puntosDisparo!=null&&puntosDisparo.Length>0){var arma=puntosDisparo[siguienteArma++%puntosDisparo.Length];if(arma!=null){Vector3 objetivo=origen+direccion*30;origen=arma.position;direccion=(objetivo-origen).normalized;}}
        GetComponent<AnimacionSpiderTank>()?.Retroceso();
        var bala = new GameObject("Bala_SpiderTank");
        bala.transform.position = origen;
        var proyectil=bala.AddComponent<ProyectilEnemigo>();proyectil.Preparar(prefabBala, direccion, velocidadDisparo * (FaseDos ? 1.2f : 1f), 40, danioDisparo, CapasJuego.DisparoEnemigo);proyectil.CambiarTamano(escalaBalas,radioBalas);
        EfectosCombate.Pulso(origen,.35f,new Color(1,.65f,.12f));
        balas.RemoveAll(b => b == null);
        balas.Add(bala);
        AudioManager.Reproducir(SonidoJuego.DisparoEnemigo, origen, 0.65f);
    }

    public float Morir()
    {
        LimpiarAvisoCarga();
        if (Derrotado)
            return -1;
        Derrotado = true;
        if(cuerpo!=null){if(!cuerpo.isKinematic){cuerpo.linearVelocity=Vector3.zero;cuerpo.angularVelocity=Vector3.zero;}cuerpo.isKinematic=true;}
        if(jaula!=null)jaula.Liberar();
        centroDestruccion = colision != null ? colision.bounds.center : transform.position + Vector3.up * 2f;
        AudioManager.IniciarMusicaNivel();
        embistiendo = preparandoCarga = puedeCaminar = false;
        StopAllCoroutines();
        LimpiarRefuerzos();
        foreach (var bala in balas)
            if (bala != null)
                Destroy(bala);
        foreach (var misil in FindObjectsByType<MisilAreaJefe>(FindObjectsSortMode.None))
            Destroy(misil.gameObject);
        foreach (var c in GetComponentsInChildren<Collider>())
            c.enabled = false;
        if (puertaEntrada != null) puertaEntrada.Sellar();
        if (limitesSala != null && limitesSala.TryGetComponent(out SpawnerSala sala)) sala.SellarPuertas();

        StartCoroutine(Destruccion());
        return -1;
    }

    private IEnumerator Destruccion()
    {
        for (int i = 0; i < 4; i++)
        {
            MostrarExplosion(false);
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
        MostrarExplosion(true);
        yield return new WaitForSeconds(0.5f);
        Vector3 p = transform.position;
        if (Physics.Raycast(p + Vector3.up * 4, Vector3.down, out RaycastHit suelo, 20, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
            p = suelo.point;
        var prefab = Resources.Load<GameObject>("Robot/NucleoVictoria");
        if (prefab != null)
            Instantiate(prefab, p + Vector3.up * 0.65f, Quaternion.identity);
        enabled = false;
    }

    private WaitForSeconds PausaAtaque(float segundos) => new WaitForSeconds(segundos / Mathf.Max(.5f, ritmoAtaques));

    public int ConvocarRefuerzos()
    {
        if (!Activo || Derrotado || Incapacitado || prefabsRefuerzos == null || prefabsRefuerzos.Length == 0) return 0;
        int cantidad = Mathf.Min(refuerzosPorOleada, maximoRefuerzosVivos - RefuerzosVivos), creados = 0;
        var actores = FindObjectsByType<MovimientoRobot>(FindObjectsSortMode.None);
        for (int i = 0; i < cantidad; i++)
        {
            var prefab = prefabsRefuerzos[Random.Range(0, prefabsRefuerzos.Length)];
            if (prefab == null || prefab.GetComponent<VidaEnemigo>() == null || !BuscarSueloRefuerzo(prefab, actores, out Vector3 p)) continue;
            var go = Instantiate(prefab, p + Vector3.up * 2f, Quaternion.identity);
            var col = go.GetComponent<Collider>();
            Physics.SyncTransforms();
            if (col != null) go.transform.position += Vector3.up * (p.y + .03f - col.bounds.min.y);
            if (go.TryGetComponent(out Rigidbody rb)) rb.position = go.transform.position;
            if (go.TryGetComponent(out SoltarEnergia energia)) energia.PermitirSoltar = false;
            refuerzos.Add(go.GetComponent<VidaEnemigo>()); creados++;
        }
        return creados;
    }
    private bool BuscarSueloRefuerzo(GameObject prefab, MovimientoRobot[] actores, out Vector3 punto)
    {
        punto = default;
        Vector3 extension = Vector3.one;
        if (prefab.TryGetComponent(out BoxCollider caja)) extension = Vector3.Scale(caja.size, prefab.transform.localScale) * .5f;
        extension = Vector3.Max(extension, Vector3.one * .4f);
        for (int i = 0; i < 20; i++)
        {
            Vector3 candidato;
            if (limitesSala != null)
            {
                Vector3 mitad = limitesSala.size * .5f, margen = extension + Vector3.one;
                float x = Mathf.Max(0, mitad.x - margen.x), z = Mathf.Max(0, mitad.z - margen.z);
                candidato = limitesSala.transform.TransformPoint(limitesSala.center + new Vector3(Random.Range(-x, x), 0, Random.Range(-z, z)));
            }
            else candidato = new Vector3(Random.Range(limiteX.x + 2, limiteX.y - 2), alturaSuelo, Random.Range(limiteZ.x + 2, limiteZ.y - 2));
            candidato.y = alturaSuelo + 5;
            if (!Physics.Raycast(candidato, Vector3.down, out var suelo, 8, CapasJuego.Escenario, QueryTriggerInteraction.Ignore) || suelo.normal.y < .7f || Mathf.Abs(suelo.point.y - alturaSuelo) > .6f) continue;
            candidato = suelo.point;
            bool cerca = false;
            foreach (var actor in actores) if (Vector3.ProjectOnPlane(actor.transform.position - candidato, Vector3.up).sqrMagnitude < distanciaSeguraRefuerzos * distanciaSeguraRefuerzos) { cerca = true; break; }
            if (cerca || Physics.CheckBox(candidato + Vector3.up * (extension.y + .04f), extension * .95f, Quaternion.identity, CapasJuego.Escenario | (1 << 6), QueryTriggerInteraction.Ignore)) continue;
            punto = candidato; return true;
        }
        return false;
    }
    private void LimpiarRefuerzos()
    {
        foreach (var enemigo in refuerzos) if (enemigo != null) { enemigo.gameObject.SetActive(false); Destroy(enemigo.gameObject); }
        refuerzos.Clear();
    }
    private void MostrarExplosion(bool final)
    {
        if (prefabExplosion == null) return;
        Vector3 centro = centroDestruccion;
        Vector3 p = final ? centro : centro + Random.insideUnitSphere * 2f;
        var efecto = Instantiate(prefabExplosion, p, Quaternion.identity);
        efecto.transform.localScale *= final ? 1.7f : 1f;
        Destroy(efecto, 3f);
    }
    private void OnDisable(){LimpiarAvisoCarga();LimpiarRefuerzos();if(jaula!=null)jaula.Liberar();}
    public void InterrumpirPorImpacto()
    {
        if(Derrotado||EnFaseFinal)return;LimpiarAvisoCarga();StopAllCoroutines();rutinaActiva=false;embistiendo=preparandoCarga=puedeCaminar=preparandoCaptura=false;
        foreach(var b in balas)if(b!=null)Destroy(b);balas.Clear();
        foreach(var m in FindObjectsByType<MisilAreaJefe>(FindObjectsSortMode.None))Destroy(m.gameObject);
        proximaOleada=Mathf.Max(proximaOleada,Time.time+4);reintentarCaptura=Time.time+2;
    }
    public bool IntentarFaseFinal(float vidaRestante)
    {
        var fase=SecuenciaFinalJefe.Activa;return fase!=null&&fase.gameObject.scene==gameObject.scene&&fase.IntentarIniciar(this,vidaRestante);
    }
    public void PrepararFaseFinal()
    {
        InterrumpirPorImpacto();EnFaseFinal=true;LimpiarRefuerzos();if(jaula!=null)jaula.Liberar();vida.Impacto?.Restaurar();vida.Protegido=true;
        if(cuerpo!=null){if(!cuerpo.isKinematic){cuerpo.linearVelocity=Vector3.zero;cuerpo.angularVelocity=Vector3.zero;}cuerpo.isKinematic=true;}
        // La toma inicial siempre parte del suelo, incluso si el ultimo golpe lo elevo.
        Physics.SyncTransforms();float pie=colision!=null?colision.bounds.min.y-transform.position.y:0;
        Vector3 posicion=transform.position;float piso=limitesSala!=null?limitesSala.bounds.min.y:alturaSuelo;
        if(Physics.Raycast(new Vector3(posicion.x,piso+.5f,posicion.z),Vector3.down,out var apoyo,3,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))piso=apoyo.point.y;
        posicion.y=piso-pie+.02f;transform.position=posicion;if(cuerpo!=null)cuerpo.position=posicion;Physics.SyncTransforms();
    }
    public void CompletarFaseFinal()
    {
        Derrotado=true;EnFaseFinal=true;if(puertaEntrada!=null)puertaEntrada.Sellar();if(limitesSala!=null&&limitesSala.TryGetComponent<SpawnerSala>(out var sala))sala.SellarPuertas();
        if(TryGetComponent<SoltarEnergia>(out var energia))energia.PermitirSoltar=false;vida.FinalizarPorSecuencia();foreach(var c in GetComponentsInChildren<Collider>())c.enabled=false;
    }
    void LimpiarAvisoCarga(){if(avisoCarga!=null)Destroy(avisoCarga.gameObject);avisoCarga=null;}
    float CalcularRecorridoCarga()
    {
        float largo=velocidadEmbestida*(FaseDos?1.15f:1)*duracionEmbestida;Vector3 p=transform.position;
        Bounds zona=limitesSala!=null?limitesSala.bounds:new Bounds(new Vector3((limiteX.x+limiteX.y)*.5f,p.y,(limiteZ.x+limiteZ.y)*.5f),new Vector3(limiteX.y-limiteX.x,20,limiteZ.y-limiteZ.x));
        Vector3 margen=colision!=null?colision.bounds.extents:Vector3.one;
        if(direccionCarga.x>.001f)largo=Mathf.Min(largo,(zona.max.x-margen.x-p.x)/direccionCarga.x);
        if(direccionCarga.x<-.001f)largo=Mathf.Min(largo,(zona.min.x+margen.x-p.x)/direccionCarga.x);
        if(direccionCarga.z>.001f)largo=Mathf.Min(largo,(zona.max.z-margen.z-p.z)/direccionCarga.z);
        if(direccionCarga.z<-.001f)largo=Mathf.Min(largo,(zona.min.z+margen.z-p.z)/direccionCarga.z);
        return Mathf.Max(.1f,largo);
    }
}
