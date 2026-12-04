using UnityEngine;

public class VidaRobot : MonoBehaviour
{
    [SerializeField]
    private int vidaMaxima = 5;
    [SerializeField, Min(0f)]
    private float invulnerabilidadTrasGolpe = 0.45f;
    private float proximoDanio;
    private int vidaActual;
    public bool Invulnerable => Time.time < proximoDanio;
    private void Awake()
    {
        vidaActual = vidaMaxima;
    }

    public void RecibirDanio(int cantidad)
    {
        if (vidaActual <= 0 || cantidad <= 0 || Time.time < proximoDanio)
        {
            return;
        }

        proximoDanio = Time.time + invulnerabilidadTrasGolpe;
        AudioManager.Reproducir(SonidoJuego.DanioJugador, transform.position);
        vidaActual -= cantidad;
        vidaActual = Mathf.Max(vidaActual, 0);
        if (vidaActual <= 0)
        {
            gameObject.SetActive(false);
        }
    }

    public bool Curar(int cantidad)
    {
        if (vidaActual <= 0 || vidaActual >= vidaMaxima || cantidad <= 0)
            return false;
        vidaActual = Mathf.Min(vidaMaxima, vidaActual + cantidad);
        return true;
    }

    public void RestaurarVida()
    {
        if (vidaActual > 0)
            vidaActual = vidaMaxima;
    }

    public int ObtenerVidaActual()
    {
        return vidaActual;
    }

    public int ObtenerVidaMaxima()
    {
        return vidaMaxima;
    }

    public bool EstaVivo()
    {
        return vidaActual > 0;
    }
}
