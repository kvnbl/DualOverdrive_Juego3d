using UnityEngine;

public class ChorroLava : MonoBehaviour
{
    [SerializeField] private Transform columna;
    [SerializeField] private Renderer boca;
    [SerializeField] private Collider peligro;
    [SerializeField] private float altura=11;
    [SerializeField] private float radio=1.2f;
    [SerializeField] private float reposo=3;
    [SerializeField] private float aviso=1.2f;
    [SerializeField] private float erupcion=1.1f;
    [SerializeField] private float retirada=.4f;
    [SerializeField] private float desfase;
    private MaterialPropertyBlock bloque;
    private AudioSource fuente;
    private static AudioClip soplido,explosion;
    private int faseAnterior=-1;
    [SerializeField] GameObject prefabParticulas;
    ParticleSystem gotas,vapor;
    public bool Peligroso { get; private set; }
    public bool Avisando { get; private set; }
    public float SegundosSeguros
    {
        get { float t=Mathf.Repeat(Time.time+desfase,reposo+aviso+erupcion+retirada);return t<reposo+aviso?reposo+aviso-t:0; }
    }
    private void Awake()
    {
        bloque=new MaterialPropertyBlock();
        if(columna==null || boca==null || peligro==null) { Debug.LogWarning("Chorro de lava sin configurar: "+name,this); enabled=false; return; }
        peligro.enabled=false;
        fuente=gameObject.AddComponent<AudioSource>();fuente.playOnAwake=false;fuente.spatialBlend=1;fuente.minDistance=3;fuente.maxDistance=45;fuente.rolloffMode=AudioRolloffMode.Linear;fuente.volume=.25f;
        if(soplido==null)soplido=CrearSonido(false);if(explosion==null)explosion=CrearSonido(true);
        if(prefabParticulas==null)prefabParticulas=Resources.Load<GameObject>("Efectos/Erupcion");
        if(prefabParticulas!=null)
        {
            var efecto=Instantiate(prefabParticulas,transform);efecto.name="Erupcion";efecto.transform.localPosition=Vector3.up*.12f;
            foreach(var ps in efecto.GetComponentsInChildren<ParticleSystem>())
            {
                ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                if(ps.name=="Gotas"){gotas=ps;var m=ps.main;m.startSpeed=Mathf.Sqrt(2*10.8f*Mathf.Max(1,altura)*.8f);var forma=ps.shape;forma.radius=radio*.5f;}
                else if(ps.name=="Vapor")vapor=ps;
            }
        }
    }
    private static AudioClip CrearSonido(bool fuerte)
    {
        const int tasa=22050;int n=(int)(tasa*(fuerte?1:1.2f));var datos=new float[n];var azar=new System.Random(fuerte?487:231);float filtro=0;
        for(int i=0;i<n;i++){float t=(float)i/n;filtro=Mathf.Lerp(filtro,(float)azar.NextDouble()*2-1,fuerte?.22f:.08f);float envolvente=fuerte?Mathf.Pow(1-t,1.4f):Mathf.Sin(t*Mathf.PI);datos[i]=(filtro*.7f+Mathf.Sin(i*(fuerte?65:90)*Mathf.PI*2/tasa)*.13f)*envolvente;}
        var clip=AudioClip.Create(fuerte?"Erupcion volcanica":"Aviso de fumarola",n,1,tasa,false);clip.SetData(datos,0);return clip;
    }
    private void Update()
    {
        float t=Mathf.Repeat(Time.time+desfase,reposo+aviso+erupcion+retirada);
        Avisando=t>=reposo&&t<reposo+aviso;Peligroso=t>=reposo+aviso;
        int fase=Peligroso?2:Avisando?1:0;
        if(fase!=faseAnterior)
        {
            if(fase==1){fuente.PlayOneShot(soplido,.6f);vapor?.Play(false);}
            if(fase==2){fuente.PlayOneShot(explosion);gotas?.Play(false);vapor?.Play(false);}
            if(fase==0){gotas?.Stop(false,ParticleSystemStopBehavior.StopEmitting);vapor?.Stop(false,ParticleSystemStopBehavior.StopEmitting);}
            faseAnterior=fase;
        }
        peligro.enabled=Peligroso;
        float h=.02f;
        if(Avisando)h=.3f+.3f*Mathf.Abs(Mathf.Sin(Time.time*14));
        if(Peligroso){float e=t-reposo-aviso;h=altura*(e<.15f?e/.15f:e<erupcion?1:Mathf.Clamp01(1-(e-erupcion)/retirada));}
        if(peligro is BoxCollider caja){caja.center=Vector3.up*h*.5f;caja.size=new Vector3(radio*2,Mathf.Max(.05f,h),radio*2);}
        columna.localPosition=Vector3.up*h*.5f;columna.localScale=new Vector3(radio*2,h,radio*2);
        bloque.SetFloat("_Brillo",Avisando?2+Mathf.Abs(Mathf.Sin(Time.time*14))*3:Peligroso?3:1);boca.SetPropertyBlock(bloque);
    }
    void OnDisable(){Peligroso=Avisando=false;if(peligro!=null)peligro.enabled=false;gotas?.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);vapor?.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);faseAnterior=-1;}
}
