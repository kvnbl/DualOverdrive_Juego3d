using System;
using UnityEngine;

public class ProyectilEnemigo : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float radioImpacto = 0.2f;
    private Vector3 direccion;
    private float velocidad;
    private float distanciaRestante;
    private int danio;
    private LayerMask capas;
    private EfectoBala efecto;
    public void CambiarTamano(float escala,float radio){transform.localScale=Vector3.one*escala;radioImpacto=radio;}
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
        if(Time.timeScale<=0||MenuJuego.BloqueaEntrada)return;
        Avanzar(velocidad * Time.deltaTime);
    }
    private void Avanzar(float distancia)
    {
        float paso = Mathf.Min(distanciaRestante, distancia);
        var impactos = Physics.SphereCastAll(transform.position, radioImpacto, direccion, paso, capas, QueryTriggerInteraction.Ignore);
        Array.Sort(impactos, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var impacto in impactos)
        {
            var vida = impacto.collider.GetComponentInParent<VidaRobot>();
            if (vida != null)
            {
                var personaje = vida.GetComponent<MovimientoRobot>();
                if (!vida.EstaVivo() || personaje == null || !personaje.EstaControlado())
                    continue;
                vida.RecibirProyectil(danio,-direccion);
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
