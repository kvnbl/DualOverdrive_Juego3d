using UnityEngine;

public class ProyectilDron : MonoBehaviour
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
        distanciaRestante = Mathf.Max(0.1f, alcance);
        danio = cantidadDanio;
        capas = mascara;
        transform.rotation = Quaternion.LookRotation(direccion);
        gameObject.layer = 2;
        if (modelo != null)
        {
            var visual = Instantiate(modelo, transform);
            visual.transform.localPosition = Vector3.zero;
            efecto = visual.GetComponent<EfectoBala>();
            foreach (var collider in visual.GetComponentsInChildren<Collider>())
                collider.enabled = false;
        }

        Destroy(gameObject, distanciaRestante / velocidad + 1f);
    }

    private void Update()
    {
        float paso = Mathf.Min(distanciaRestante, velocidad * Time.deltaTime);
        // Comprobar el trayecto antes de mover la bala.
        if (Physics.Raycast(transform.position, direccion, out RaycastHit impacto, paso, capas, QueryTriggerInteraction.Ignore))
        {
            var enemigo = impacto.collider.GetComponentInParent<VidaEnemigo>();
            if (enemigo != null)
                enemigo.RecibirDanio(danio);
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
