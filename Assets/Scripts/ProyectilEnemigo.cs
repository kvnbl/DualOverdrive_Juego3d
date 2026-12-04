using System;
using UnityEngine;

public class ProyectilEnemigo : MonoBehaviour
{
    private Vector3 direccion;
    private float velocidad;
    private float distanciaRestante;
    private int danio;
    private LayerMask capas;
    private EfectoBala efecto;
    public void Preparar(GameObject modelo, Vector3 rumbo, float rapidez, float alcance, int cantidadDanio, LayerMask mascara)
    {
        direccion = rumbo.normalized;
        velocidad = Mathf.Max(1f, rapidez);
        distanciaRestante = alcance;
        danio = cantidadDanio;
        capas = mascara;
        gameObject.layer = 2;
        transform.rotation = Quaternion.LookRotation(direccion);
        if (modelo != null)
        {
            var visual = Instantiate(modelo, transform);
            visual.transform.localPosition = Vector3.zero;
            efecto = visual.GetComponent<EfectoBala>();
            foreach (var collider in visual.GetComponentsInChildren<Collider>())
                collider.enabled = false;
        }

        Destroy(gameObject, alcance / velocidad + 1f);
    }

    private void Update()
    {
        float paso = Mathf.Min(distanciaRestante, velocidad * Time.deltaTime);
        var impactos = Physics.RaycastAll(transform.position, direccion, paso, capas, QueryTriggerInteraction.Ignore);
        Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var impacto in impactos)
        {
            var vida = impacto.collider.GetComponentInParent<VidaRobot>();
            if (vida != null)
            {
                var personaje = vida.GetComponent<MovimientoRobot>();
                if (!vida.EstaVivo() || personaje == null || !personaje.EstaControlado())
                    continue;
                vida.RecibirDanio(danio);
            }

            AudioManager.Reproducir(SonidoJuego.Impacto, impacto.point, 0.5f);
            if (efecto != null) efecto.Impactar(impacto.point, impacto.normal);
            Destroy(gameObject);
            return;
        }

        transform.position += direccion * paso;
        distanciaRestante -= paso;
        if (distanciaRestante <= 0f)
        {
            if (efecto != null) efecto.SoltarEstela();
            Destroy(gameObject);
        }
    }
}
