using UnityEngine;

[RequireComponent(typeof(MovimientoRobot))]
public class EfectosMovimiento : MonoBehaviour
{
    [SerializeField] private GameObject prefabSalto;
    [SerializeField] private GameObject prefabAterrizaje;
    [SerializeField] private GameObject prefabDash;
    [SerializeField] private Transform puntoPies;
    [SerializeField] private Transform puntoDash;
    private MovimientoRobot movimiento;
    private Collider colision;
    private bool estabaEnSuelo;
    private float tiempoEnAire;

    private void Awake()
    {
        movimiento = GetComponent<MovimientoRobot>();
        colision = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        movimiento.SaltoIniciado += MostrarSalto;
        movimiento.DashIniciado += MostrarDash;
        estabaEnSuelo = movimiento.EnSuelo;
        tiempoEnAire = 0f;
    }

    private void OnDisable()
    {
        movimiento.SaltoIniciado -= MostrarSalto;
        movimiento.DashIniciado -= MostrarDash;
    }

    private void LateUpdate()
    {
        if (!movimiento.EnSuelo) tiempoEnAire += Time.deltaTime;
        else
        {
            if (!estabaEnSuelo && tiempoEnAire > 0.08f) Mostrar(prefabAterrizaje, PosicionPies());
            tiempoEnAire = 0f;
        }
        estabaEnSuelo = movimiento.EnSuelo;
    }

    private Vector3 PosicionPies() => puntoPies != null ? puntoPies.position :
        colision != null ? new Vector3(colision.bounds.center.x, colision.bounds.min.y + 0.02f, colision.bounds.center.z) : transform.position;
    private void MostrarSalto() => Mostrar(prefabSalto, PosicionPies());
    private void MostrarDash() => Mostrar(prefabDash, puntoDash != null ? puntoDash.position : transform.position);

    private void Mostrar(GameObject prefab, Vector3 posicion)
    {
        if (prefab == null) return;
        Quaternion giro = Quaternion.LookRotation(movimiento.ObtenerDireccion()) * prefab.transform.localRotation;
        var efecto = Instantiate(prefab, posicion, giro);
        float duracion = 1f;
        foreach (var particulas in efecto.GetComponentsInChildren<ParticleSystem>(true))
        {
            var principal = particulas.main;
            principal.loop = false;
            duracion = Mathf.Max(duracion, (principal.startDelay.constantMax + principal.duration +
                principal.startLifetime.constantMax) / Mathf.Max(0.01f, principal.simulationSpeed));
            particulas.Play(false);
        }
        Destroy(efecto, duracion + 0.2f);
    }
}
