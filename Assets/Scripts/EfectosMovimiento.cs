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
    private float siguienteAnillo;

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
        if(movimiento.EnImpulso && Time.time>=siguienteAnillo) { EmitirDash(); siguienteAnillo=Time.time+.055f; }
        if (!movimiento.EnSuelo) tiempoEnAire += Time.deltaTime;
        else
        {
            if (!estabaEnSuelo && tiempoEnAire > 0.08f) MostrarSuelo(prefabAterrizaje);
            tiempoEnAire = 0f;
        }
        estabaEnSuelo = movimiento.EnSuelo;
    }

    private Vector3 PosicionPies() => puntoPies != null ? puntoPies.position :
        colision != null ? new Vector3(colision.bounds.center.x, colision.bounds.min.y + 0.02f, colision.bounds.center.z) : transform.position;
    private void MostrarSalto() => MostrarSuelo(prefabSalto);
    private void MostrarDash() { EmitirDash(); siguienteAnillo=Time.time+.055f; }
    private void EmitirDash()
    {
        Vector3 dir=movimiento.ObtenerDireccion();
        if(dir.sqrMagnitude<.01f) dir=transform.forward;
        Mostrar(prefabDash,(puntoDash!=null?puntoDash.position:colision!=null?colision.bounds.center:transform.position)-dir.normalized*.65f,Quaternion.LookRotation(dir));
    }
    private void MostrarSuelo(GameObject prefab)
    {
        Vector3 p=PosicionPies(),normal=Vector3.up;
        if(Physics.Raycast(p+Vector3.up*.3f,Vector3.down,out var hit,.8f,CapasJuego.Escenario,QueryTriggerInteraction.Ignore)) { p=hit.point+hit.normal*.045f; normal=hit.normal; }
        Mostrar(prefab,p,Quaternion.FromToRotation(Vector3.forward,normal));
    }

    private void Mostrar(GameObject prefab, Vector3 posicion, Quaternion giro)
    {
        if (prefab == null) return;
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
