using UnityEngine;
[DefaultExecutionOrder(450)]
[RequireComponent(typeof(MovimientoRobot))]
public class EscudoDron : MonoBehaviour
{
    [SerializeField,Min(.1f)] float duracion=3.5f,recarga=4;
    public float Energia {get;private set;}=1;
    public bool Activo {get;private set;}
    MovimientoRobot movimiento;VidaRobot vida;float recuperarDesde;LineRenderer borde;
    void Awake(){movimiento=GetComponent<MovimientoRobot>();vida=GetComponent<VidaRobot>();borde=EfectosCombate.Linea(transform,"Shield",new Color(.3f,.85f,1,.8f),.09f);borde.loop=true;borde.positionCount=48;borde.enabled=false;}
    public void Solicitar(bool mantener)
    {
        bool antes=Activo;Activo=mantener&&movimiento.EstaControlado()&&!movimiento.Inmovilizado&&!movimiento.EnImpulso&&vida.EstaVivo()&&Energia>.03f&&Time.time>=recuperarDesde;
        if(Activo&&!antes)AudioManager.Reproducir(SonidoJuego.Energia,transform.position,.4f);
    }
    void Update()
    {
        if(Activo&&(!movimiento.EstaControlado()||movimiento.Inmovilizado||movimiento.EnImpulso||!vida.EstaVivo()))Activo=false;
        if(Activo){Energia=Mathf.Max(0,Energia-Time.deltaTime/duracion);if(Energia<=.03f){Activo=false;recuperarDesde=Time.time+1.5f;}}
        else if(Time.time>=recuperarDesde)Energia=Mathf.MoveTowards(Energia,1,Time.deltaTime/recarga);
    }
    public Vector3 Frente=>Camera.main!=null?Camera.main.transform.forward:movimiento.ObtenerDireccion();
    public bool IntentarBloquear(Vector3 desdeAtacante)
    {
        if(!Activo||Vector3.Dot(Frente,desdeAtacante.normalized)<.2f)return false;
        Energia=Mathf.Max(0,Energia-.08f);EfectosCombate.Pulso(transform.position+Frente,.6f,Color.cyan);
        AudioManager.Reproducir(SonidoJuego.Impacto,transform.position,.4f);
        if(Energia<=.03f){Activo=false;recuperarDesde=Time.time+1.5f;}return true;
    }
    void LateUpdate()
    {
        if(borde==null)return;borde.enabled=Activo;if(!Activo)return;
        borde.transform.rotation=Quaternion.LookRotation(Frente);borde.transform.position=transform.position+Frente*1.05f;
        for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48;borde.SetPosition(i,new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*1.15f);}
    }
    void OnDisable(){Activo=false;if(borde!=null)borde.enabled=false;}
}
