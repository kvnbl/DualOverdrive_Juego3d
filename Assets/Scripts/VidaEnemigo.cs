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
    private float vidaActual;
    public bool Protegido { get; set; }
    private RespuestaVisualDanio respuesta;
    public EstadoImpactoEnemigo Impacto {get;private set;}
    private void Awake(){vidaActual=vidaMaxima;Impacto=GetComponent<EstadoImpactoEnemigo>();if(Impacto==null)Impacto=gameObject.AddComponent<EstadoImpactoEnemigo>();}
    public bool EstaVivo() => vidaActual > 0;
    public int ObtenerVidaActual() => Mathf.CeilToInt(Mathf.Max(0, vidaActual));
    public float VidaActualExacta => Mathf.Max(0, vidaActual);
    public int ObtenerVidaMaxima() => vidaMaxima;
    public void RecibirDanio(int cantidad) => AplicarDanio(cantidad, false, Vector3.zero);
    public void RecibirDanio(float cantidad) => AplicarDanio(cantidad, false, Vector3.zero);
    public void RecibirDanioPorCorte(int cantidad, Vector3 direccion, Vector3 normalCorte = default) => AplicarDanio(cantidad, true, direccion, normalCorte);
    private void AplicarDanio(float cantidad, bool corte, Vector3 direccion, Vector3 normalCorte = default)
    {
        if (Protegido || vidaActual <= 0 || cantidad <= 0)
        {
            return;
        }

        float restante=vidaActual-cantidad;
        if(TryGetComponent<JefeSpiderTank>(out var jefe)&&jefe.IntentarFaseFinal(restante))
        {vidaActual=Mathf.Max(1,restante);return;}
        vidaActual = restante;
        if (respuesta == null) { respuesta=GetComponent<RespuestaVisualDanio>(); if(respuesta==null) respuesta=gameObject.AddComponent<RespuestaVisualDanio>(); }
        if (vidaActual > 0) respuesta.Mostrar(0.09f, false);
        else respuesta.Restaurar();
        AudioManager.Reproducir(SonidoJuego.Impacto, transform.position);
        if (!AudioManager.Existe && sonidoGolpe != null)
        {
            AudioSource.PlayClipAtPoint(sonidoGolpe, transform.position);
        }

        if (vidaActual <= 0)
        {
            Impacto?.Restaurar();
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
    public void FinalizarPorSecuencia()
    {
        if(vidaActual<=0)return;vidaActual=0;Protegido=true;respuesta?.Restaurar();Impacto?.Restaurar();Murio?.Invoke();
    }
}

public interface IRespuestaMuerteEnemigo
{
    float Morir();
}
