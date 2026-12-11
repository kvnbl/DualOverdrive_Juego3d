using UnityEngine;

public class NucleoVictoria : MonoBehaviour
{
    private Vector3 origen;
    private bool recogido;
    private bool enVuelo,permitirRecogida=true;
    private Vector3 desde,destino;private float inicioVuelo,duracionVuelo,alturaVuelo;
    private System.Action<MovimientoRobot> alRecoger;
    [SerializeField] Transform resplandor;
    public bool EnVuelo=>enVuelo;
    public float ProgresoVuelo=>enVuelo?Mathf.Clamp01((Time.time-inicioVuelo)/duracionVuelo):1;
    private void Start()
    {
        if(!enVuelo)origen = transform.position;
    }
    public void PrepararLlegada(Vector3 hacia,float segundos,float altura,System.Action<MovimientoRobot> recoger)
    {desde=transform.position;destino=hacia;inicioVuelo=Time.time;duracionVuelo=Mathf.Max(.1f,segundos);alturaVuelo=altura;enVuelo=true;permitirRecogida=false;alRecoger=recoger;foreach(var r in GetComponentsInChildren<TrailRenderer>()){r.Clear();r.emitting=true;}}
    public void PrepararEnEspera(System.Action<MovimientoRobot> recoger)
    {origen=transform.position;enVuelo=false;permitirRecogida=false;alRecoger=recoger;foreach(var r in GetComponentsInChildren<TrailRenderer>()){r.Clear();r.emitting=false;}}
    public static Vector3 PosicionRecorrido(Vector3 inicio,Vector3 final,float altura,float progreso)
    {float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(progreso));return Vector3.Lerp(inicio,final,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*altura;}
    public void PermitirRecogida(bool permitir)=>permitirRecogida=permitir;

    private void Update()
    {
        if(enVuelo){float t=Mathf.Clamp01((Time.time-inicioVuelo)/duracionVuelo);transform.position=PosicionRecorrido(desde,destino,alturaVuelo,t);transform.Rotate(0,180*Time.deltaTime,0);if(t>=1){enVuelo=false;origen=destino;foreach(var r in GetComponentsInChildren<TrailRenderer>())r.emitting=false;}return;}
        transform.position = origen + Vector3.up * Mathf.Sin(Time.time * 2.5f) * 0.12f;
        transform.Rotate(0, 65 * Time.deltaTime, 0);
        if (recogido||!permitirRecogida||SecuenciaFinalJefe.Activa!=null&&SecuenciaFinalJefe.Activa.BloqueaControl)
            return;
        foreach (var col in Physics.OverlapSphere(transform.position, 1.25f, 1 << 3, QueryTriggerInteraction.Ignore))
        {
            var mover = col.GetComponentInParent<MovimientoRobot>();
            if (mover == null || !mover.EstaControlado())
                continue;
            if(alRecoger!=null){recogido=true;AudioManager.Reproducir(SonidoJuego.Nucleo,transform.position);alRecoger(mover);Destroy(gameObject);return;}
            var final = FindFirstObjectByType<CinematicaVictoria>();
            if (final == null)
                continue;
            recogido = true;
            AudioManager.Reproducir(SonidoJuego.Nucleo, transform.position);
            final.Iniciar(mover);
            Destroy(gameObject);
            return;
        }
    }
    void LateUpdate(){if(resplandor!=null&&Camera.main!=null)resplandor.rotation=Camera.main.transform.rotation;}
}
