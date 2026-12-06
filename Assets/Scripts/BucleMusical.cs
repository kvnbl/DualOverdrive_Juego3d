using UnityEngine;

// Dos voces programadas con el reloj de audio. Cruce=0 une las regiones sin fundido ni pausa.
public sealed class BucleMusical : MonoBehaviour
{
    sealed class Voz { public AudioSource audio; public double inicio=-100,fin=-100; }
    readonly Voz[] voces=new Voz[2];
    AudioClip clip; int muestraInicio; double duracion,proximo; float cruce; int indice; bool funcionando,nativo;
    public AudioClip Clip => clip;
    public float Volumen { get; set; }
    public double ProximoInicio => proximo;
    void Awake()
    {
        for(int i=0;i<2;i++) {var g=new GameObject("Music "+i);g.transform.SetParent(transform,false);var a=g.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=0;a.loop=false;voces[i]=new Voz{audio=a};}
    }
    public void Configurar(AudioClip nuevo,Vector2 region,float solapamiento)
    {
        Detener();clip=nuevo;if(clip==null)return;
        float inicio=Mathf.Clamp(region.x,0,Mathf.Max(0,clip.length-.1f));float fin=region.y>inicio+.1f?Mathf.Min(region.y,clip.length):clip.length;
        bool clipCompleto=region.x<=0&&(region.y<=0||region.y>=clip.length);
        muestraInicio=clipCompleto?0:Mathf.Clamp(Mathf.RoundToInt(inicio*clip.frequency),0,clip.samples-1);int muestraFin=clipCompleto?clip.samples:Mathf.Clamp(Mathf.RoundToInt(fin*clip.frequency),muestraInicio+1,clip.samples);duracion=(muestraFin-muestraInicio)/(double)clip.frequency;cruce=Mathf.Clamp(solapamiento,0,(float)duracion*.2f);
        funcionando=true;indice=0;double dsp=AudioSettings.dspTime+.15;nativo=cruce<=0&&muestraInicio==0&&muestraFin==clip.samples;
        if(nativo){var a=voces[0].audio;a.clip=clip;a.loop=true;a.volume=Volumen;a.PlayScheduled(dsp);voces[0].inicio=dsp;voces[0].fin=double.PositiveInfinity;}else Programar(voces[0],dsp);proximo=dsp+duracion-cruce;
    }
    void Programar(Voz voz,double dsp)
    {
        voz.audio.Stop();voz.audio.clip=clip;voz.audio.timeSamples=muestraInicio;voz.audio.volume=cruce>0?0:Volumen;
        voz.inicio=dsp;voz.fin=dsp+duracion;voz.audio.PlayScheduled(dsp);voz.audio.SetScheduledEndTime(voz.fin);
    }
    void Update()
    {
        if(!funcionando)return;double dsp=AudioSettings.dspTime;
        if(nativo){voces[0].audio.volume=Volumen;return;}
        if(dsp+System.Math.Min(1,duracion*.2)>=proximo) {indice=1-indice;Programar(voces[indice],proximo);proximo+=duracion-cruce;}
        foreach(var v in voces) {if(cruce<=0){v.audio.volume=Volumen;continue;}float entrada=Mathf.Clamp01((float)(dsp-v.inicio)/cruce),salida=Mathf.Clamp01((float)(v.fin-dsp)/cruce);v.audio.volume=Volumen*Mathf.Sqrt(Mathf.Min(entrada,salida));}
    }
    public void Detener() {funcionando=false;nativo=false;foreach(var v in voces)if(v!=null){v.audio.Stop();v.audio.loop=false;v.inicio=v.fin=-100;}}
    void OnDisable()=>Detener();
}
