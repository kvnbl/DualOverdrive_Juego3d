using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(BoxCollider))]
public class SpawnerSala : MonoBehaviour
{
    [SerializeField] private bool soloRobot = true;
    [SerializeField, Min(0f)] private float esperaInicial = 0.4f;
    [SerializeField, Min(0f)] private float intervaloEntreEnemigos = 0.35f;
    [SerializeField, Min(1)] private int maximoEnemigosActivos=5;
    [SerializeField] private PuertaIndustrial[] puertas = new PuertaIndustrial[0];
    [SerializeField] private Transform retornoSeguro;
    [SerializeField, Min(1f)] private float margenCaida = 3f;
    [SerializeField] private bool mantenerPuertasCerradasAlCompletar;
    [SerializeField] private UnityEvent alActivarse = new UnityEvent();
    [SerializeField] private UnityEvent alCompletarse = new UnityEvent();
    private readonly List<VidaEnemigo> enemigos = new List<VidaEnemigo>();
    private BoxCollider zona;
    private MovimientoRobot participante;
    private Vector3 posicionSegura;
    private float siguienteRevision;
    public int Recuperaciones { get; private set; }
    public bool Activada { get; private set; }
    public bool EnCurso { get; private set; }
    public bool Completada { get; private set; }
    public int EnemigosVivos
    {
        get
        {
            enemigos.RemoveAll(e => e == null || !e.EstaVivo());
            return enemigos.Count;
        }
    }

    private void Reset() => GetComponent<BoxCollider>().isTrigger = true;
    private void Awake() { zona=GetComponent<BoxCollider>(); zona.isTrigger=true; }
    private void OnTriggerEnter(Collider otro) => IntentarActivar(otro);
    private void OnTriggerStay(Collider otro) => IntentarActivar(otro);

    private void IntentarActivar(Collider otro)
    {
        if (Activada) return;
        var personaje = otro.GetComponentInParent<MovimientoRobot>();
        if (personaje == null || !personaje.EstaControlado() || personaje.Inmovilizado || (soloRobot && personaje.PuedeVolar)) return;
        // Esperar a que el centro del robot haya entrado, no solo su collider.
        if (!zona.bounds.Contains(personaje.transform.position)) return;
        var puntos = GetComponentsInChildren<PuntoSpawnEnemigo>();
        bool hayEnemigos = false;
        foreach (var punto in puntos)
            if (punto.enabled && punto.Configurado) { hayEnemigos = true; break; }
        if (!hayEnemigos) return;
        Activada = true;
        EnCurso = true;
        participante=personaje;
        posicionSegura=retornoSeguro!=null?retornoSeguro.position+Vector3.up*1.06f:personaje.transform.position;
        StartCoroutine(Aparecer(puntos));
    }

    private void Update()
    {
        if (!EnCurso || Time.time<siguienteRevision) return;
        siguienteRevision=Time.time+.1f;
        float piso=zona.bounds.min.y;
        if(puertas.Length>0 && participante!=null && participante.transform.position.y<piso-margenCaida &&
            participante.TryGetComponent(out VidaRobot vida) && vida.EstaVivo())
        {
            participante.CancelarImpulso();
            participante.transform.position=posicionSegura;
            if(participante.TryGetComponent(out Rigidbody rb))
            {
                rb.position=posicionSegura;
                if(!rb.isKinematic){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
            }
            foreach(var companero in FindObjectsByType<MovimientoRobot>(FindObjectsSortMode.None))
                if(companero.PuedeVolar&&!companero.EstaControlado()&&companero.TryGetComponent(out VidaRobot vd)&&vd.EstaVivo())
                {
                    Vector3 p=posicionSegura+new Vector3(1.6f,1.2f,0);companero.CancelarImpulso();companero.transform.position=p;
                    if(companero.TryGetComponent(out Rigidbody cuerpo)){cuerpo.position=p;if(!cuerpo.isKinematic)cuerpo.linearVelocity=Vector3.zero;}
                }
            if(Camera.main!=null&&Camera.main.TryGetComponent(out CamaraRobot camara))camara.SincronizarTrasReubicacion(participante.transform);
            Physics.SyncTransforms();Recuperaciones++;
        }
        // Un enemigo fuera del suelo de un recinto cerrado no puede retener su puerta.
        foreach(var enemigo in enemigos)
            if(enemigo!=null && enemigo.EstaVivo() && enemigo.transform.position.y<piso-6)
                enemigo.RecibirDanio(enemigo.ObtenerVidaMaxima());
    }

    private IEnumerator Aparecer(PuntoSpawnEnemigo[] puntos)
    {
        foreach (var puerta in puertas) if (puerta != null) puerta.Bloquear(true);
        alActivarse.Invoke();
        yield return new WaitForSeconds(esperaInicial);
        foreach (var punto in puntos)
        {
            if (punto == null || !punto.enabled || !punto.gameObject.activeInHierarchy || !punto.Configurado) continue;
            for (int i = 0; i < punto.Cantidad; i++)
            {
                while(EnemigosVivos>=maximoEnemigosActivos)yield return new WaitForSeconds(.15f);
                var enemigo = punto.Crear();
                if (enemigo != null && enemigo.TryGetComponent(out JefeSpiderTank jefe))
                {
                    jefe.ConfigurarSala(GetComponent<BoxCollider>());
                    jefe.Activar();
                }
                if (enemigo != null) enemigos.Add(enemigo);
                if (intervaloEntreEnemigos > 0f) yield return new WaitForSeconds(intervaloEntreEnemigos);
            }
        }
        while (EnemigosVivos > 0) yield return new WaitForSeconds(0.15f);
        EnCurso = false;
        Completada = true;
        ResolverPuertasAlCompletar();
        alCompletarse.Invoke();
    }

    // Restaura una sala ya ganada al recargar desde un checkpoint.
    public void RestaurarCompletada()
    {
        StopAllCoroutines();
        foreach(var punto in GetComponentsInChildren<PuntoSpawnEnemigo>())if(punto.EnemigoEnEscena!=null){punto.EnemigoEnEscena.gameObject.SetActive(false);if(Application.isPlaying)Destroy(punto.EnemigoEnEscena.gameObject);}
        Activada = Completada = true;
        EnCurso = false;
        ResolverPuertasAlCompletar();
    }

    public void SellarPuertas()
    {
        mantenerPuertasCerradasAlCompletar = true;
        foreach (var puerta in puertas) if (puerta != null) puerta.Sellar();
    }
    private void ResolverPuertasAlCompletar()
    {
        foreach (var puerta in puertas)
            if (puerta != null)
            {
                if (mantenerPuertasCerradasAlCompletar) puerta.Sellar();
                else { puerta.Bloquear(false); puerta.Abrir(); }
            }
    }

    private void OnDrawGizmosSelected()
    {
        var zona = GetComponent<BoxCollider>();
        if (zona == null) return;
        Gizmos.color = Completada ? Color.green : EnCurso ? Color.red : Color.cyan;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(zona.center, zona.size);
        Gizmos.matrix = Matrix4x4.identity;
    }
}
