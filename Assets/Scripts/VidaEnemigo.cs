using UnityEngine;

public class VidaEnemigo : MonoBehaviour
{
    [SerializeField]
    private int vidaMaxima = 5;
    [SerializeField]
    private AudioClip sonidoGolpe;
    [SerializeField]
    private bool permitirCorte = true;
    public event System.Action Murio;
    private int vidaActual;
    private void Awake() => vidaActual = vidaMaxima;
    public bool EstaVivo() => vidaActual > 0;
    public int ObtenerVidaActual() => Mathf.Max(0, vidaActual);
    public int ObtenerVidaMaxima() => vidaMaxima;
    public void RecibirDanio(int cantidad) => AplicarDanio(cantidad, false, Vector3.zero);
    public void RecibirDanioPorCorte(int cantidad, Vector3 direccion, Vector3 normalCorte = default) => AplicarDanio(cantidad, true, direccion, normalCorte);
    private void AplicarDanio(int cantidad, bool corte, Vector3 direccion, Vector3 normalCorte = default)
    {
        if (vidaActual <= 0)
        {
            return;
        }

        vidaActual -= cantidad;
        AudioManager.Reproducir(SonidoJuego.Impacto, transform.position);
        if (!AudioManager.Existe && sonidoGolpe != null)
        {
            AudioSource.PlayClipAtPoint(sonidoGolpe, transform.position);
        }

        if (vidaActual <= 0)
        {
            AudioManager.Reproducir(SonidoJuego.MuerteEnemigo, transform.position);
            Murio?.Invoke();
            corte = corte && permitirCorte;
            if (corte)
                FragmentoCorte.Crear(gameObject, direccion, normalCorte);
            float espera = 0f;
            foreach (var comportamiento in GetComponents<MonoBehaviour>())
                if (comportamiento is IRespuestaMuerteEnemigo respuesta)
                {
                    espera = respuesta.Morir();
                    break;
                }

            if (espera >= 0f)
                Destroy(gameObject, corte ? 0f : espera);
            return;
        }
    }
}

public interface IRespuestaMuerteEnemigo
{
    float Morir();
}
