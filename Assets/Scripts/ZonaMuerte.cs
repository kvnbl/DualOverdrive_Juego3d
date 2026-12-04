using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public class ZonaMuerte : MonoBehaviour
{
    [SerializeField]
    private bool reiniciarNivel = true;
    [SerializeField]
    private bool soloPersonajeControlado = true;
    private bool procesando;
    private void Reset() => GetComponent<BoxCollider>().isTrigger = true;
    private void Awake() => GetComponent<BoxCollider>().isTrigger = true;
    private void OnTriggerEnter(Collider otro) => Procesar(otro);
    // Tambien cubre el cambio de personaje cuando ya estaba dentro del volumen.
    private void OnTriggerStay(Collider otro) => Procesar(otro);
    private void Procesar(Collider otro)
    {
        if (!isActiveAndEnabled || procesando)
            return;
        var vida = otro.GetComponentInParent<VidaRobot>();
        if (vida == null || !vida.isActiveAndEnabled || !vida.EstaVivo())
            return;
        var movimiento = vida.GetComponent<MovimientoRobot>();
        if (soloPersonajeControlado && (movimiento == null || !movimiento.EstaControlado()))
            return;
        if (!reiniciarNivel)
        {
            vida.RecibirDanio(vida.ObtenerVidaActual());
            return;
        }

        Scene escena = SceneManager.GetActiveScene();
        if (escena.buildIndex < 0 || !Application.CanStreamedLevelBeLoaded(escena.buildIndex))
        {
            Debug.LogError("Para reiniciar por caida, agrega la escena actual a la lista de escenas del Build Profile.", this);
            return;
        }

        procesando = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(escena.buildIndex);
    }

    private void OnDrawGizmos()
    {
        var volumen = GetComponent<BoxCollider>();
        if (volumen == null)
            return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(1f, 0.1f, 0.05f, 0.08f);
        Gizmos.DrawCube(volumen.center, volumen.size);
        Gizmos.color = new Color(1f, 0.2f, 0.1f, 0.8f);
        Gizmos.DrawWireCube(volumen.center, volumen.size);
    }
}
