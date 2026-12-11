using UnityEngine;

public partial class AudioManager
{
    [Header("Ambientacion y cierre del jefe")]
    [SerializeField] AudioClip viento;
    [SerializeField,Range(0,1)] float volumenViento=.12f;
    [SerializeField,Range(0,1)] float volumenVientoFinal=.38f;
    [SerializeField,Min(.1f)] float duracionFadeFinal=2.5f;
    [SerializeField] bool vientoDuranteNivel=true;
    AudioSource fuenteViento;float factorMusicaFinal=1,inicioFadeFinal=-1,tiempoFadeFinal,volumenAmbienteActual;
    bool musicaFinalTerminada,ambienteFinal;
    public static float FactorMusicaFinal=>instancia!=null?instancia.factorMusicaFinal:0;
    void PrepararAmbiente()
    {
        fuenteViento=new GameObject("Viento").AddComponent<AudioSource>();fuenteViento.transform.SetParent(transform,false);fuenteViento.playOnAwake=false;fuenteViento.loop=true;fuenteViento.spatialBlend=0;fuenteViento.clip=viento;
        if(vientoDuranteNivel&&viento!=null)fuenteViento.Play();
    }
    void ActualizarAmbienteFinal()
    {
        if(inicioFadeFinal>=0&&!musicaFinalTerminada)
        {
            factorMusicaFinal=1-Mathf.SmoothStep(0,1,(Time.unscaledTime-inicioFadeFinal)/tiempoFadeFinal);
            if(factorMusicaFinal<=.001f){factorMusicaFinal=0;musicaFinalTerminada=true;foreach(var m in musica)if(m!=null)m.Detener();}
        }
        float destino=ambienteFinal?volumenVientoFinal:vientoDuranteNivel?volumenViento:0;volumenAmbienteActual=Mathf.MoveTowards(volumenAmbienteActual,destino,Time.unscaledDeltaTime*.25f);
        if(fuenteViento!=null)fuenteViento.volume=volumenAmbienteActual*volumenGeneral;
    }
    public static void DesvanecerMusicaFinal(float segundos=-1)
    {
        if(instancia==null)return;instancia.inicioFadeFinal=Time.unscaledTime;instancia.tiempoFadeFinal=segundos>0?segundos:instancia.duracionFadeFinal;
        instancia.ambienteFinal=true;if(instancia.fuenteViento!=null&&instancia.viento!=null&&!instancia.fuenteViento.isPlaying)instancia.fuenteViento.Play();
    }
    public static void ReproducirClip(AudioClip clip,Vector3 posicion,float volumen=1)
    {
        if(clip==null)return;
        if(instancia==null||instancia.fuentes==null){AudioSource.PlayClipAtPoint(clip,posicion,volumen);return;}
        var f=instancia.fuentes[instancia.siguiente++%instancia.fuentes.Length];f.Stop();f.transform.position=posicion;f.pitch=1;f.volume=instancia.volumenGeneral*volumen;f.loop=false;f.clip=clip;f.Play();
    }
    public static AudioSource CrearBucle(AudioClip clip,Transform seguir,float volumen)
    {
        if(clip==null)return null;var g=new GameObject("Energia sonora");if(seguir!=null)g.transform.SetParent(seguir,false);var f=g.AddComponent<AudioSource>();f.clip=clip;f.loop=true;f.spatialBlend=0;f.volume=volumen*(instancia!=null?instancia.volumenGeneral:1);f.Play();return f;
    }
}
