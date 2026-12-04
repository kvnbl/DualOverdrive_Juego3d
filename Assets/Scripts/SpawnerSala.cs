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
    [SerializeField] private PuertaIndustrial[] puertas = new PuertaIndustrial[0];
    [SerializeField] private UnityEvent alActivarse = new UnityEvent();
    [SerializeField] private UnityEvent alCompletarse = new UnityEvent();
    private readonly List<VidaEnemigo> enemigos = new List<VidaEnemigo>();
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
    private void Awake() => GetComponent<BoxCollider>().isTrigger = true;
    private void OnTriggerEnter(Collider otro) => IntentarActivar(otro);
    private void OnTriggerStay(Collider otro) => IntentarActivar(otro);

    private void IntentarActivar(Collider otro)
    {
        if (Activada) return;
        var personaje = otro.GetComponentInParent<MovimientoRobot>();
        if (personaje == null || !personaje.EstaControlado() || (soloRobot && personaje.PuedeVolar)) return;
        var puntos = GetComponentsInChildren<PuntoSpawnEnemigo>();
        bool hayEnemigos = false;
        foreach (var punto in puntos)
            if (punto.enabled && punto.Configurado) { hayEnemigos = true; break; }
        if (!hayEnemigos) return;
        Activada = true;
        EnCurso = true;
        StartCoroutine(Aparecer(puntos));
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
        foreach (var puerta in puertas)
            if (puerta != null) { puerta.Bloquear(false); puerta.Abrir(); }
        alCompletarse.Invoke();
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
