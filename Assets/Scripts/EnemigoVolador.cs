using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(VidaEnemigo), typeof(SphereCollider))]
public sealed class EnemigoVolador : MonoBehaviour, IRespuestaMuerteEnemigo
{
    [SerializeField] Transform puntoDisparo;
    [SerializeField] GameObject prefabProyectil;
    [SerializeField, Min(1)] float alturaVuelo=3.4f;
    [SerializeField, Min(1)] float distanciaSegura=10;
    [SerializeField, Min(1)] float radioZona=24;
    [SerializeField, Min(1)] float alcance=26;
    [SerializeField, Min(0)] float velocidad=6;
    [SerializeField, Min(.1f)] float intervaloDisparo=1.35f;
    [SerializeField, Min(1)] int danio=2;
    Rigidbody cuerpo; VidaEnemigo vida; SphereCollider colision; ControlPersonajes control;
    Vector3 hogar; float pisoInicial, siguienteDisparo, siguienteLado; int lado=1; bool muerto;
    public Vector3 CentroZona => hogar;
    public float AlturaVuelo => alturaVuelo;
    void Awake()
    {
        cuerpo=GetComponent<Rigidbody>(); vida=GetComponent<VidaEnemigo>(); colision=GetComponent<SphereCollider>();
        cuerpo.useGravity=false; cuerpo.isKinematic=true; cuerpo.interpolation=RigidbodyInterpolation.Interpolate;
        cuerpo.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        hogar=transform.position; pisoInicial=hogar.y-alturaVuelo;
        control=FindFirstObjectByType<ControlPersonajes>(); siguienteDisparo=Time.time+1;
    }
    void FixedUpdate()
    {
        if(EstadoImpactoEnemigo.ImpideActuar(this)){EstadoImpactoEnemigo.FrenarSiLibre(this);return;}
        if(muerto || !vida.EstaVivo()) return;
        var t=control!=null?control.ObtenerPersonajeActual():null;
        bool seguir=t!=null && t.gameObject.activeInHierarchy && Vector3.ProjectOnPlane(t.position-hogar,Vector3.up).sqrMagnitude<radioZona*radioZona && Mathf.Abs(t.position.y-hogar.y)<9;
        Vector3 posicion=cuerpo.position, rumbo=Vector3.zero;
        if(Time.time>siguienteLado) { lado=-lado; siguienteLado=Time.time+2.4f; }
        if(seguir)
        {
            Vector3 hacia=Vector3.ProjectOnPlane(t.position-posicion,Vector3.up); float d=hacia.magnitude;
            rumbo=hacia.normalized*Mathf.Clamp((d-distanciaSegura)/3,-1,1)+Vector3.Cross(Vector3.up,hacia.normalized)*(.45f*lado);
            if(hacia.sqrMagnitude>.01f) cuerpo.MoveRotation(Quaternion.Slerp(cuerpo.rotation,Quaternion.LookRotation(hacia),Time.fixedDeltaTime*7));
        }
        else rumbo=Vector3.ProjectOnPlane(hogar-posicion,Vector3.up)*.5f;
        Vector3 proxima=posicion+Vector3.ClampMagnitude(rumbo,1)*velocidad*Time.fixedDeltaTime;
        Vector3 plano=Vector3.ProjectOnPlane(proxima-hogar,Vector3.up);
        if(plano.magnitude>radioZona) { plano=plano.normalized*radioZona; proxima.x=hogar.x+plano.x; proxima.z=hogar.z+plano.z; }
        float piso=pisoInicial;
        if(Physics.Raycast(new Vector3(proxima.x,posicion.y+.6f,proxima.z),Vector3.down,out var suelo,alturaVuelo+3,CapasJuego.Escenario,QueryTriggerInteraction.Ignore)) piso=suelo.point.y;
        float y=piso+alturaVuelo+Mathf.Sin(Time.time*2+hogar.x)*.18f;
        if(Physics.SphereCast(posicion,.65f,Vector3.up,out var techo,Mathf.Max(1,y-posicion.y+1),CapasJuego.Escenario,QueryTriggerInteraction.Ignore)) y=Mathf.Min(y,techo.point.y-.85f);
        proxima.y=Mathf.MoveTowards(posicion.y,y,3*Time.fixedDeltaTime);
        Vector3 paso=proxima-posicion; float radio=colision.radius*Mathf.Max(transform.lossyScale.x,transform.lossyScale.z);
        if(paso.magnitude>.001f && Physics.SphereCast(posicion,radio,paso.normalized,out var pared,paso.magnitude+.12f,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))
        { proxima=posicion+paso.normalized*Mathf.Max(0,pared.distance-.12f); lado=-lado; }
        cuerpo.MovePosition(proxima);
        if(seguir && Time.time>=siguienteDisparo)
        {
            Vector3 origen=puntoDisparo!=null?puntoDisparo.position:posicion+transform.forward*.9f;
            Vector3 blanco=t.TryGetComponent<Collider>(out var c)?c.bounds.center:t.position;
            Vector3 dir=blanco-origen;
            if(dir.sqrMagnitude<alcance*alcance && !Physics.Linecast(origen,blanco,CapasJuego.Escenario,QueryTriggerInteraction.Ignore))
            {
                var bala=new GameObject("Bala volador"); bala.transform.position=origen;
                bala.AddComponent<ProyectilEnemigo>().Preparar(prefabProyectil,dir,23,alcance,danio,CapasJuego.DisparoEnemigo);
                AudioManager.Reproducir(SonidoJuego.DisparoEnemigo,origen);
                siguienteDisparo=Time.time+intervaloDisparo;
            }
            else siguienteDisparo=Time.time+.2f;
        }
    }
    public float Morir() { muerto=true; foreach(var c in GetComponents<Collider>()) c.enabled=false; return .08f; }
    void OnDrawGizmosSelected() { Gizmos.color=new Color(1,.5f,.15f,.5f); Gizmos.DrawWireSphere(Application.isPlaying?hogar:transform.position,radioZona); }
}
