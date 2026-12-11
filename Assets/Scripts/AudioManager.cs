using System;
using UnityEngine;

public enum SonidoJuego
{
    Espada,
    DisparoDron,
    DisparoEnemigo,
    Impacto,
    DashRobot,
    DashDron,
    AlertaJefe,
    MisilJefe,
    Explosion,
    ExplosionJefe,
    Energia,
    Nucleo,
    Teletransporte,
    DanioJugador,
    MuerteEnemigo,
    RecogerEspada,
    PilarAviso,
    PilarCaida,
    PilarImpacto,
    Punetazo,
    Uppercut,
    CargaCompleta,
    DisparoCargado,
    AtaqueCooperativo,
    Checkpoint,
    CapturaRobot
}

public partial class AudioManager : MonoBehaviour
{
    [Serializable]
    public class Sonido
    {
        public SonidoJuego evento;
        public AudioClip[] clips;
        [Range(0f, 1f)]
        public float volumen = 0.7f;
        public Vector2 tono = new Vector2(0.95f, 1.05f);
        [Min(0f)]
        public float intervaloMinimo = 0.04f;
        [NonSerialized]
        public float ultimo = -100f;
    }

    [SerializeField, Range(0f, 1f)]
    private float volumenGeneral = 0.8f;
    [SerializeField]
    private Sonido[] sonidos;
    [Header("Impactos")]
    [SerializeField,Range(0f,6f),Tooltip("Refuerzo del sonido Impacto en decibelios. 0 conserva el volumen base; 3 sube aproximadamente un 40 por ciento.")]
    private float refuerzoImpactoDb=3f;
    [Header("Musica del nivel y del jefe")]
    [SerializeField] private AudioClip musicaNivel;
    [SerializeField] private AudioClip musicaJefe;
    [SerializeField, Range(0f, 1f)] private float volumenMusica = 0.45f;
    [SerializeField, Min(0.1f)] private float segundosTransicion = 0.6f;
    [SerializeField,Tooltip("Inicio y fin del tramo repetido, en segundos. Fin=0 usa todo el clip.")] private Vector2 bucleNivel,bucleJefe;
    [SerializeField,Range(0,1f),Tooltip("0: repeticion directa sin fundido; mayor que 0: solapamiento en segundos.")] private float cruceBucle=0;
    private readonly BucleMusical[] musica=new BucleMusical[2];
    private int canal;
    private float inicioCambio;
    private bool cambiandoMusica;
    private static AudioManager instancia;
    public static bool Existe => instancia != null;
    private AudioSource[] fuentes;
    private int siguiente;
    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;
        PrepararAmbiente();
        for(int i=0;i<2;i++){var g=new GameObject("Music channel "+i);g.transform.SetParent(transform,false);musica[i]=g.AddComponent<BucleMusical>();}
        CambiarMusica(musicaNivel);
        fuentes = new AudioSource[20];
        for (int i = 0; i < fuentes.Length; i++)
        {
            fuentes[i] = new GameObject("SFX " + i).AddComponent<AudioSource>();
            fuentes[i].transform.SetParent(transform, false);
            fuentes[i].playOnAwake = false;
            fuentes[i].spatialBlend = 0.15f;
            fuentes[i].minDistance = 5;
            fuentes[i].maxDistance = 45;
            fuentes[i].rolloffMode = AudioRolloffMode.Linear;
        }
    }

    public static void IniciarMusicaJefe()
    {
        if (instancia != null && instancia.musicaJefe != null) instancia.CambiarMusica(instancia.musicaJefe);
    }
    public static void IniciarMusicaNivel()
    {
        if (instancia != null) instancia.CambiarMusica(instancia.musicaNivel);
    }
    private void CambiarMusica(AudioClip clip)
    {
        if(musicaFinalTerminada)return;
        if (musica[canal]==null || musica[canal].Clip==clip) return;
        canal=1-canal;musica[canal].Configurar(clip,clip==musicaJefe?bucleJefe:bucleNivel,cruceBucle);
        inicioCambio=Time.unscaledTime+.15f;cambiandoMusica=true;
    }
    private void Update()
    {
        ActualizarAmbienteFinal();
        if(musica[canal]==null)return;
        float t=cambiandoMusica?Mathf.Clamp01((Time.unscaledTime-inicioCambio)/Mathf.Max(.1f,segundosTransicion)):1;
        float v=volumenMusica*volumenGeneral*factorMusicaFinal;musica[canal].Volumen=v*t;musica[1-canal].Volumen=v*(1-t);
        if(cambiandoMusica&&t>=1){cambiandoMusica=false;musica[1-canal].Detener();}
    }

    public static bool Reproducir(SonidoJuego evento, Vector3 posicion, float multiplicador = 1f)
    {
        if (instancia == null || instancia.sonidos == null || instancia.fuentes == null)
            return false;
        foreach (var s in instancia.sonidos)
        {
            if (s.evento != evento || s.clips == null || s.clips.Length == 0)
                continue;
            if (Time.unscaledTime - s.ultimo < s.intervaloMinimo)
                return true;
            AudioClip clip = s.clips[UnityEngine.Random.Range(0, s.clips.Length)];
            if (clip == null)
                return false;
            s.ultimo = Time.unscaledTime;
            var fuente = instancia.fuentes[instancia.siguiente++ % instancia.fuentes.Length];
            fuente.Stop();
            fuente.transform.position = posicion;
            fuente.pitch = UnityEngine.Random.Range(s.tono.x, s.tono.y);
            fuente.clip = clip;
            if(evento==SonidoJuego.Impacto)
            {
                fuente.volume=instancia.volumenGeneral;
                fuente.PlayOneShot(clip,s.volumen*multiplicador*Mathf.Pow(10f,instancia.refuerzoImpactoDb/20f));
            }
            else
            {
                fuente.volume=s.volumen*instancia.volumenGeneral*multiplicador;
                fuente.Play();
            }
            return true;
        }

        return false;
    }

    private void OnDestroy()
    {
        if (instancia == this)
            instancia = null;
    }
}
