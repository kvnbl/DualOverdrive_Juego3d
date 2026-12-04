using UnityEngine;

public class TanqueEnergia : MonoBehaviour
{
    [SerializeField, Min(1)]
    private int vidaRecuperada = 1;
    [SerializeField]
    private float radioRecogida = 0.9f;
    private Vector3 origen;
    private readonly Collider[] contactos = new Collider[12];
    private void Start()
    {
        origen = transform.position;
        Destroy(gameObject, 40);
    }

    private void Update()
    {
        transform.position = origen + Vector3.up * Mathf.Sin(Time.time * 3) * 0.08f;
        transform.Rotate(Vector3.up, 70 * Time.deltaTime, Space.World);
        int cantidad = Physics.OverlapSphereNonAlloc(transform.position, radioRecogida, contactos, 1 << 3, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < cantidad; i++)
        {
            var mover = contactos[i].GetComponentInParent<MovimientoRobot>();
            var vida = contactos[i].GetComponentInParent<VidaRobot>();
            if (mover != null && mover.EstaControlado() && vida != null && vida.Curar(vidaRecuperada))
            {
                AudioManager.Reproducir(SonidoJuego.Energia, transform.position);
                Destroy(gameObject);
                return;
            }
        }
    }
}
