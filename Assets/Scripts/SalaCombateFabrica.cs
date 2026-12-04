using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class SalaCombateFabrica : MonoBehaviour
{
    [SerializeField]
    private EstadoFabrica estado;
    [SerializeField]
    private PuertaIndustrial entrada, salida;
    [SerializeField]
    private VidaEnemigo prefabEnemigo;
    [SerializeField]
    private VidaEnemigo[] prefabsEnemigos;
    [SerializeField]
    private Transform[] puntosAparicion;
    [SerializeField]
    private int[] enemigosPorOleada = {3, 4};
    private readonly List<VidaEnemigo> enemigos = new List<VidaEnemigo>();
    private bool completada;
    public bool EnCurso { get; private set; }

    public int OleadaActual { get; private set; }

    public int TotalOleadas => enemigosPorOleada.Length;
    public int EnemigosVivos
    {
        get
        {
            enemigos.RemoveAll(e => e == null || !e.EstaVivo());
            return enemigos.Count;
        }
    }

    private void Start()
    {
        if (estado != null && estado.SalaSuperada)
            Completar(false);
    }

    private void OnTriggerEnter(Collider otro) => IntentarActivar(otro);
    private void OnTriggerStay(Collider otro) => IntentarActivar(otro);
    private void IntentarActivar(Collider otro)
    {
        var mover = otro.GetComponentInParent<MovimientoRobot>();
        if (!EnCurso && !completada && mover != null && mover.EstaControlado())
            StartCoroutine(Oleadas());
    }

    private IEnumerator Oleadas()
    {
        bool mezcla = prefabsEnemigos != null && prefabsEnemigos.Length > 0;
        if ((!mezcla && prefabEnemigo == null) || puntosAparicion.Length == 0)
            yield break;
        EnCurso = true;
        if (entrada != null)
            entrada.Bloquear(true);
        if (salida != null)
            salida.Bloquear(true);
        for (int oleada = 0; oleada < enemigosPorOleada.Length; oleada++)
        {
            OleadaActual = oleada + 1;
            if (estado != null)
                estado.MostrarMensaje("OLEADA " + OleadaActual);
            yield return new WaitForSeconds(1.2f);
            for (int i = 0; i < enemigosPorOleada[oleada]; i++)
            {
                var prefab = mezcla ? prefabsEnemigos[(i + oleada) % prefabsEnemigos.Length] : prefabEnemigo;
                if (prefab == null)
                    continue;
                var punto = puntosAparicion[(i + oleada) % puntosAparicion.Length];
                Vector3 p = punto.position;
                if (Physics.Raycast(p + Vector3.up * 6, Vector3.down, out RaycastHit piso, 15, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
                    p = piso.point;
                var enemigo = Instantiate(prefab, p + Vector3.up, punto.rotation);
                // Respetar el pivot y el collider ajustados en cada prefab.
                float pie = float.PositiveInfinity;
                foreach (var c in enemigo.GetComponentsInChildren<Collider>())
                    if (!c.isTrigger && c.enabled)
                        pie = Mathf.Min(pie, c.bounds.min.y);
                if (!float.IsPositiveInfinity(pie))
                    enemigo.transform.position += Vector3.up * (p.y + 0.03f - pie);
                if (enemigo.TryGetComponent(out Rigidbody rb))
                    rb.position = enemigo.transform.position;
                enemigos.Add(enemigo);
                yield return new WaitForSeconds(0.55f);
            }

            while (EnemigosVivos > 0)
                yield return new WaitForSeconds(0.15f);
            yield return new WaitForSeconds(0.8f);
        }

        Completar(true);
    }

    private void Completar(bool guardar)
    {
        completada = true;
        EnCurso = false;
        if (entrada != null)
        {
            entrada.Bloquear(false);
            entrada.Abrir();
        }

        if (salida != null)
        {
            salida.Bloquear(false);
            salida.Abrir();
        }

        if (guardar && estado != null)
            estado.CompletarSala();
    }
}
