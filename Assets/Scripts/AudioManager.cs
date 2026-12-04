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
    RecogerEspada
}

public class AudioManager : MonoBehaviour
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
            fuente.transform.position = posicion;
            fuente.pitch = UnityEngine.Random.Range(s.tono.x, s.tono.y);
            fuente.volume = s.volumen * instancia.volumenGeneral * multiplicador;
            fuente.clip = clip;
            fuente.Play();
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
