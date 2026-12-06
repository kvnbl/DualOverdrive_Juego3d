using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlataformaQueCae : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private Renderer[] grietas;
    [SerializeField,Min(.4f)] private float anticipacion=1.1f;
    [SerializeField] private float descensoMaximo=100;
    [SerializeField,Min(1f)] private float aceleracionCaida=32;
    [SerializeField,Min(1f)] private float velocidadMaximaCaida=24;
    private Rigidbody cuerpo;
    private Vector3 origen;
    private float activadaEn,velocidad;
    private bool sonoImpacto;
    private Collider[] colisiones;
    public bool Activada { get; private set; }
    public bool Cayendo { get; private set; }
    private void Awake(){cuerpo=GetComponent<Rigidbody>();cuerpo.isKinematic=true;cuerpo.useGravity=false;cuerpo.interpolation=RigidbodyInterpolation.Interpolate;origen=cuerpo.position;colisiones=GetComponentsInChildren<Collider>(true);foreach(var r in grietas)if(r!=null)r.enabled=false;}
    private void OnCollisionEnter(Collision c)=>Revisar(c);
    private void OnCollisionStay(Collision c)=>Revisar(c);
    private void Revisar(Collision c)
    {
        if(Activada)return;var a=c.collider.GetComponentInParent<MovimientoRobot>();if(a==null||a.PuedeVolar||!a.EstaControlado())return;
        if(c.collider.bounds.min.y<cuerpo.position.y-.12f||a.GetComponent<Rigidbody>().linearVelocity.y>.8f)return;
        foreach(var contacto in c.contacts)if(contacto.point.y>=cuerpo.position.y-.15f){Activada=true;activadaEn=Time.time;foreach(var r in grietas)if(r!=null)r.enabled=true;AudioManager.Reproducir(SonidoJuego.PilarAviso,transform.position);return;}
    }
    private void FixedUpdate()
    {
        if(!Activada)return;float t=Time.time-activadaEn;
        if(t<anticipacion){if(visual!=null)visual.localPosition=new Vector3(Mathf.Sin(t*55)*.065f,0,Mathf.Cos(t*47)*.045f);return;}
        if(!Cayendo){Cayendo=true;if(visual!=null)visual.localPosition=Vector3.zero;foreach(var c in colisiones)if(c!=null)c.enabled=false;AudioManager.Reproducir(SonidoJuego.PilarCaida,transform.position);}
        velocidad=Mathf.Min(velocidadMaximaCaida,velocidad+aceleracionCaida*Time.fixedDeltaTime);var p=cuerpo.position;p.y=Mathf.Max(origen.y-descensoMaximo,p.y-velocidad*Time.fixedDeltaTime);cuerpo.MovePosition(p);
        if(!sonoImpacto&&p.y<=origen.y-descensoMaximo+.01f){sonoImpacto=true;AudioManager.Reproducir(SonidoJuego.PilarImpacto,p);}
    }
}
