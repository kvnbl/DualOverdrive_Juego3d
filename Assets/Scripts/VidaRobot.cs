using UnityEngine;

public class VidaRobot : MonoBehaviour
{
    [SerializeField]
    private int vidaMaxima = 5;
    [SerializeField, Min(0f)]
    private float invulnerabilidadTrasGolpe = 0.9f;
    private RespuestaVisualDanio respuesta;
    private float proximoDanio;
    private int vidaActual;
    private Animator animador;
    private float velocidadAnimacion=1;
    public bool Protegido { get; set; }
    public bool Invulnerable => Protegido || Time.time < proximoDanio || (TryGetComponent<MovimientoRobot>(out var m)&&!m.PuedeVolar&&(m.EnImpulso||m.EnComboAereo));
    public void RecibirProyectil(int cantidad,Vector3 desdeAtacante){if(TryGetComponent<EscudoDron>(out var escudo)&&escudo.IntentarBloquear(desdeAtacante))return;RecibirDanio(cantidad);}
    private void Awake()
    {
        vidaActual = vidaMaxima;
        var combate=GetComponent<CombateRobot>();
        animador=combate!=null?combate.Animador:null;
        if(animador==null)animador=GetComponentInChildren<Animator>(true);
        if(animador!=null&&animador.speed>0)velocidadAnimacion=animador.speed;
        respuesta = GetComponent<RespuestaVisualDanio>();
        if (respuesta == null) respuesta = gameObject.AddComponent<RespuestaVisualDanio>();
    }

    public void RecibirDanio(int cantidad)
    {
        if (vidaActual <= 0 || cantidad <= 0 || Invulnerable)
        {
            return;
        }

        proximoDanio = Time.time + invulnerabilidadTrasGolpe;
        AudioManager.Reproducir(SonidoJuego.DanioJugador, transform.position);
        vidaActual -= cantidad;
        vidaActual = Mathf.Max(vidaActual, 0);
        if (vidaActual > 0) respuesta.Mostrar(invulnerabilidadTrasGolpe, true);
        if (vidaActual <= 0)
        {
            EfectosImpacto.LiberarActor(transform);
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
    public void Reanimar()
    {
        vidaActual=vidaMaxima;proximoDanio=Time.time+.9f;Protegido=false;
        if(respuesta!=null)respuesta.Restaurar();
        EfectosImpacto.LiberarActor(transform);
        gameObject.SetActive(true);
        if(animador!=null&&animador.runtimeAnimatorController!=null&&animador.gameObject.activeInHierarchy)
        {
            animador.enabled=true;animador.speed=velocidadAnimacion;animador.Rebind();animador.Update(0);
        }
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
