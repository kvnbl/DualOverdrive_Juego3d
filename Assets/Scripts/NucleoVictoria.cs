using UnityEngine;

public class NucleoVictoria : MonoBehaviour
{
    private Vector3 origen;
    private bool recogido;
    private void Start()
    {
        origen = transform.position;
    }

    private void Update()
    {
        transform.position = origen + Vector3.up * Mathf.Sin(Time.time * 2.5f) * 0.12f;
        transform.Rotate(0, 65 * Time.deltaTime, 0);
        if (recogido)
            return;
        foreach (var col in Physics.OverlapSphere(transform.position, 1.25f, 1 << 3, QueryTriggerInteraction.Ignore))
        {
            var mover = col.GetComponentInParent<MovimientoRobot>();
            if (mover == null || !mover.EstaControlado())
                continue;
            var final = FindFirstObjectByType<CinematicaVictoria>();
            if (final == null)
                continue;
            recogido = true;
            AudioManager.Reproducir(SonidoJuego.Nucleo, transform.position);
            final.Iniciar(mover);
            Destroy(gameObject);
            return;
        }
    }
}
