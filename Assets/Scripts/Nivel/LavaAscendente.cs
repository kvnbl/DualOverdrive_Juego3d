using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class LavaAscendente : MonoBehaviour
{
    [SerializeField] private Transform superficie;
    [SerializeField] private Transform volumen;
    [SerializeField] private BoxCollider contacto;
    [SerializeField] private ProgresoNivelFabrica progreso;
    [SerializeField] private float alturaInicial=24;
    [SerializeField] private float alturaFinal=76;
    [SerializeField] private float velocidad=1.1f;
    [SerializeField] private float anticipacion=2.5f;
    [SerializeField] private int checkpointSuperior=4;
    private float inicio;
    public bool Activa { get; private set; }
    public bool Terminada { get; private set; }
    public float Altura=>superficie.position.y;
    public float Limite=>alturaFinal;
    private void Awake(){GetComponent<BoxCollider>().isTrigger=true;if(superficie==null){Debug.LogError("LavaAscendente requiere superficie.",this);enabled=false;return;}PonerAltura(alturaInicial);}
    private void Start(){if(progreso!=null&&progreso.CheckpointActual>=checkpointSuperior){Terminada=true;PonerAltura(alturaFinal);}}
    private void OnTriggerEnter(Collider c)=>Intentar(c);
    private void OnTriggerStay(Collider c)=>Intentar(c);
    private void Intentar(Collider c)
    {
        var a=c.GetComponentInParent<MovimientoRobot>();Activar(a);
    }
    public bool Activar(MovimientoRobot a)
    {
        if(a==null||!a.EstaControlado()||Activa||Terminada)return false;
        if(a.PuedeVolar){var control=FindFirstObjectByType<ControlPersonajes>();if(control==null||control.Robot.GetComponent<VidaRobot>().EstaVivo())return false;}
        Activa=true;inicio=Time.time;AudioManager.Reproducir(SonidoJuego.ExplosionJefe,transform.position,.25f);
        return true;
    }
    private void Update(){if(Time.time>=inicio+anticipacion)Avanzar(Time.deltaTime);}
    public void Avanzar(float delta){if(Activa&&!Terminada&&superficie!=null)PonerAltura(Mathf.Min(alturaFinal,Altura+velocidad*Mathf.Max(0,delta)));}
    private void PonerAltura(float y)
    {
        var p=superficie.position;p.y=y;superficie.position=p;float h=Mathf.Max(1,y-alturaInicial+1);
        if(volumen!=null){var escala=volumen.localScale;escala.y=h;volumen.localScale=escala;var local=volumen.localPosition;local.y=-h*.5f;volumen.localPosition=local;}
        if(contacto!=null){var tamano=contacto.size;tamano.y=h+.7f;contacto.size=tamano;contacto.center=Vector3.up*((.7f-h)*.5f);}
    }
    public void Completar(){if(!Activa||Terminada)return;Terminada=true;Activa=false;}
}
