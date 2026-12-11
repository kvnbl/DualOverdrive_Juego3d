using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections.Generic;

[DefaultExecutionOrder(200)]
public class CamaraRobot : MonoBehaviour
{
    [SerializeField]
    private Transform objetivo;
    [Header("Orbita y zoom")]
    [SerializeField, Min(1f)]
    private float distancia = 6.5f;
    [SerializeField]
    private float alturaObjetivo = 0.55f;
    [SerializeField,Range(0,2)] private float desplazamientoHombro=1.05f;
    [SerializeField]
    private float inclinacion = 24f;
    [SerializeField] private float giroInicial;
    [SerializeField]
    private float sensibilidadRaton = 0.13f;
    [SerializeField]
    private float sensibilidadMando = 125f;
    [SerializeField]
    private float distanciaMinima = 2.2f;
    [SerializeField]
    private float distanciaMaxima = 10f;
    [SerializeField]
    private Vector2 limitesVerticales = new Vector2(-10f, 65f);
    [SerializeField] private Vector2 limitesVerticalesDron = new Vector2(-65f, 75f);
    [SerializeField]
    private bool capturarRaton = true;
    [Header("Paredes y suavizado")]
    [SerializeField]
    private LayerMask capasObstaculos = (1 << 0) | (1 << 4);
    [SerializeField, Min(0.05f)]
    private float radioColision = 0.3f;
    [SerializeField, Min(0.01f)]
    private float suavizadoSeguimiento = 0.12f;
    [SerializeField, Min(0.01f)]
    private float suavizadoAlejamiento = 0.2f;
    private float giro, distanciaActual, velocidadDistancia;
    private Vector3 pivote, velocidadPivote;
    private bool iniciado, cursorCapturado;
    [Header("Comodidad")]
    [SerializeField,Min(0)] float zonaHorizontal=.35f,zonaVertical=.55f;
    [SerializeField] bool guiaAutomatica=false;
    [SerializeField,Range(0,1)] float intensidadSacudida=.15f;
    private float guiaHasta,giroGuia,velocidadGuia;
    [Header("Camara del dron")]
    [SerializeField,Min(1)] float distanciaDron=6.5f;
    [SerializeField,Range(0,3)] float desplazamientoHombroDron=1.6f;
    [SerializeField,Range(0,1)] float alturaEncuadreDron=.3f;
    [SerializeField,Range(.05f,.3f)] float radioColisionDron=.12f;
    Camera camara;float recorteOriginal;
    float radioVisualObjetivo=.7f;
    readonly Dictionary<Renderer,bool> visualesOcultos=new Dictionary<Renderer,bool>();
    public Vector3 FrenteHorizontal=>Quaternion.Euler(0,giro,0)*Vector3.forward;
    float finSacudida,amplitudSacudida;
    public void Sacudir(Vector3 punto,float intensidad)
    {
        if(objetivo==null||objetivo.TryGetComponent<MovimientoRobot>(out var actor)&&actor.PuedeVolar||Vector3.Distance(objetivo.position,punto)>24)return;
        amplitudSacudida=Mathf.Max(amplitudSacudida,Mathf.Clamp(intensidad,0,.12f)*intensidadSacudida);finSacudida=Time.time+.14f;
    }
    private readonly RaycastHit[] colisiones = new RaycastHit[32];
    void Awake(){camara=GetComponent<Camera>();if(camara!=null)recorteOriginal=camara.nearClipPlane;}
    private void Start()
    {
        giro=giroInicial;
        distanciaActual = distancia;
        if (objetivo != null)
            ReiniciarSeguimiento();
        if (capturarRaton && Application.isFocused)
            CapturarCursor(true);
    }

    private void Update()
    {
        if (objetivo == null || Time.timeScale <= 0f || MenuJuego.BloqueaEntrada)
        {
            CapturarCursor(false);
            return;
        }

        var teclado = Keyboard.current;
        var raton = Mouse.current;
        if (MenuJuego.Instancia==null&&teclado != null && teclado.escapeKey.wasPressedThisFrame && capturarRaton)
            CapturarCursor(!cursorCapturado);
        if (capturarRaton && !cursorCapturado && raton != null && raton.leftButton.wasPressedThisFrame && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            CapturarCursor(true);
        Vector2 entrada = Vector2.zero;
        if (raton != null && (cursorCapturado || (!capturarRaton && raton.middleButton.isPressed)))
            entrada = raton.delta.ReadValue() * sensibilidadRaton;
        if (Gamepad.current != null)
            entrada += Gamepad.current.rightStick.ReadValue() * (sensibilidadMando * Time.unscaledDeltaTime);
        if(entrada.sqrMagnitude>.0001f)guiaHasta=0;
        bool apuntandoDron = objetivo.TryGetComponent(out MovimientoRobot actor) && actor.PuedeVolar;
        if(apuntandoDron||!guiaAutomatica)guiaHasta=0;
        if(Time.unscaledTime<guiaHasta)
        {
            giro=Mathf.SmoothDampAngle(giro,giroGuia,ref velocidadGuia,.2f,Mathf.Infinity,Time.unscaledDeltaTime);
            inclinacion=Mathf.Lerp(inclinacion,18,1-Mathf.Exp(-Time.unscaledDeltaTime*5));
        }
        giro += entrada.x;
        Vector2 limites = apuntandoDron ? limitesVerticalesDron : limitesVerticales;
        inclinacion = Mathf.Clamp(inclinacion - entrada.y, limites.x, limites.y);
        if (raton != null && (cursorCapturado || !capturarRaton))
        {
            float zoom=Mathf.Clamp(raton.scroll.ReadValue().y / 120f,-3f,3f)*.65f;
            if(apuntandoDron)distanciaDron=Mathf.Clamp(distanciaDron-zoom,distanciaMinima,distanciaMaxima);
            else distancia=Mathf.Clamp(distancia-zoom,distanciaMinima,distanciaMaxima);
        }
        if ((raton != null && raton.middleButton.wasPressedThisFrame && capturarRaton) || (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame))
        {
            var movimiento = objetivo.GetComponent<MovimientoRobot>();
            Vector3 frente = movimiento != null ? movimiento.ObtenerDireccion() : objetivo.forward;
            giro = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
            inclinacion = 24f;
        }
    }

    private void LateUpdate()
    {
        if(Time.timeScale<=0||MenuJuego.BloqueaEntrada)return;
        if (objetivo == null || !objetivo.gameObject.activeInHierarchy)
            return;
        if (!iniciado)
            ReiniciarSeguimiento();
        bool esDron=objetivo.TryGetComponent<MovimientoRobot>(out var actor)&&actor.PuedeVolar;
        var cuerpo=objetivo.GetComponent<Collider>();
        Vector3 centro=cuerpo!=null?cuerpo.bounds.center:objetivo.position;
        Vector3 deseado=esDron?centro+Vector3.up*alturaEncuadreDron:objetivo.position+Vector3.up*alturaObjetivo;
        Vector3 delta=deseado-pivote;
        Vector3 horizontal=Vector3.ProjectOnPlane(delta,Vector3.up);
        Vector3 meta=pivote;
        if(horizontal.magnitude>zonaHorizontal)meta+=horizontal.normalized*(horizontal.magnitude-zonaHorizontal);
        if(Mathf.Abs(delta.y)>zonaVertical)meta.y=deseado.y-Mathf.Sign(delta.y)*zonaVertical;
        pivote=esDron?deseado:Vector3.SmoothDamp(pivote,meta,ref velocidadPivote,suavizadoSeguimiento);
        Quaternion orientacion=Quaternion.Euler(inclinacion,giro,0);
        Vector3 direccion=orientacion*Vector3.back;
        Vector3 origenColision=esDron?centro:deseado;
        Vector3 derecha=Quaternion.Euler(0,giro,0)*Vector3.right;
        float radio=esDron?radioColisionDron:radioColision;
        float distanciaDeseada=esDron?distanciaDron:distancia;
        float hombro=(esDron?desplazamientoHombroDron:desplazamientoHombro)*Mathf.Clamp(distanciaDeseada/6.5f,.3f,2);
        float tramoPivote=LimitarRecorrido(origenColision,pivote,radio);
        Vector3 ejePivote=pivote-origenColision;
        if(ejePivote.sqrMagnitude>.0001f)pivote=origenColision+ejePivote.normalized*Mathf.Min(ejePivote.magnitude,tramoPivote);
        hombro=Mathf.Min(hombro,LimitarRecorrido(pivote,pivote+derecha*hombro,radio));
        Vector3 encuadre=pivote+derecha*hombro;
        Vector3 propuesta=encuadre+direccion*distanciaDeseada;
        Vector3 recorrido = propuesta - origenColision;
        float permitida=LimitarRecorrido(origenColision,propuesta,radio);
        if(permitida<distanciaActual){distanciaActual=permitida;velocidadDistancia=0;}
        else distanciaActual=Mathf.SmoothDamp(distanciaActual,permitida,ref velocidadDistancia,suavizadoAlejamiento);
        transform.SetPositionAndRotation(origenColision+recorrido.normalized*Mathf.Min(permitida,distanciaActual),orientacion);
        // La rotacion depende del raton; no se mira hacia un pivote que puede quedar detras al chocar.
        if(camara!=null)camara.nearClipPlane=esDron?Mathf.Min(recorteOriginal,.035f):recorteOriginal;
        bool ocultar=esDron&&Vector3.Distance(transform.position,centro)<radioVisualObjetivo+.2f;
        if(ocultar&&visualesOcultos.Count==0&&actor.ModeloVisual!=null)
            foreach(var r in actor.ModeloVisual.GetComponentsInChildren<Renderer>(true))if(r is MeshRenderer||r is SkinnedMeshRenderer){visualesOcultos[r]=r.enabled;r.enabled=false;}
        if(!ocultar)RestaurarVisuales();
        if(!esDron&&Time.time<finSacudida)
        {
            float fuerza=amplitudSacudida*Mathf.Clamp01((finSacudida-Time.time)/.14f);
            transform.position+=(transform.right*Mathf.Sin(Time.time*151)+transform.up*Mathf.Sin(Time.time*173))*(fuerza*.5f);
        }
        else amplitudSacudida=0;
    }
    float LimitarRecorrido(Vector3 origen,Vector3 destino,float radio)
    {
        Vector3 recorrido=destino-origen;float limite=recorrido.magnitude;if(limite<.0001f)return 0;
        int cantidad=Physics.SphereCastNonAlloc(origen,radio,recorrido.normalized,colisiones,limite,capasObstaculos,QueryTriggerInteraction.Ignore);
        RaycastHit[] impactos = colisiones;
        if (cantidad == colisiones.Length)
        {
            impactos = Physics.SphereCastAll(origen,radio,recorrido.normalized,limite,capasObstaculos,QueryTriggerInteraction.Ignore);
            cantidad = impactos.Length;
        }

        float permitida = limite;
        for (int i = 0; i < cantidad; i++)
        {
            var col = impactos[i].collider;
            if (col == null || col.GetComponentInParent<MovimientoRobot>() != null || col.GetComponentInParent<VidaEnemigo>() != null)
                continue;
            permitida=Mathf.Min(permitida,Mathf.Max(.025f,impactos[i].distance-.06f));
        }

        return permitida;
    }
    void RestaurarVisuales(){foreach(var par in visualesOcultos)if(par.Key!=null)par.Key.enabled=par.Value;visualesOcultos.Clear();}

    public void EstablecerObjetivo(Transform nuevoObjetivo)
    {
        if (objetivo == nuevoObjetivo && iniciado)
            return;
        RestaurarVisuales();objetivo=nuevoObjetivo;guiaHasta=0;amplitudSacudida=0;
        radioVisualObjetivo=.7f;
        if(objetivo!=null&&objetivo.TryGetComponent<MovimientoRobot>(out var actor)&&actor.ModeloVisual!=null)
        {
            var rs=actor.ModeloVisual.GetComponentsInChildren<Renderer>();bool primero=true;Bounds b=default;
            foreach(var r in rs)if(r is MeshRenderer||r is SkinnedMeshRenderer){if(primero){b=r.bounds;primero=false;}else b.Encapsulate(r.bounds);}
            if(!primero)radioVisualObjetivo=Mathf.Clamp(b.extents.magnitude*.7f,.7f,1.8f);
        }
        if(!iniciado)ReiniciarSeguimiento();
    }

    public void OrientarRecorrido(Vector3 direccion)
    {
        if(!guiaAutomatica||!isActiveAndEnabled||direccion.sqrMagnitude<.01f||objetivo!=null&&objetivo.TryGetComponent<MovimientoRobot>(out var actor)&&actor.PuedeVolar)return;
        giroGuia=Mathf.Atan2(direccion.x,direccion.z)*Mathf.Rad2Deg;velocidadGuia=0;guiaHasta=Time.unscaledTime+.9f;
    }

    public void SincronizarTrasReubicacion(Transform personaje)
    { if(objetivo==personaje)ReiniciarSeguimiento(); }
    public void AdoptarEncuadreActual()
    {
        giro=transform.eulerAngles.y;float a=transform.eulerAngles.x;if(a>180)a-=360;inclinacion=Mathf.Clamp(a,limitesVerticales.x,limitesVerticales.y);ReiniciarSeguimiento();
    }

    private void ReiniciarSeguimiento()
    {
        if (objetivo == null)
            return;
        pivote = objetivo.position + Vector3.up * alturaObjetivo;
        velocidadPivote = Vector3.zero;
        distanciaActual = distancia;
        velocidadDistancia = 0f;
        iniciado = true;
    }

    private void CapturarCursor(bool capturar)
    {
        if (cursorCapturado == capturar)
            return;
        cursorCapturado = capturar;
        Cursor.lockState = capturar ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !capturar;
    }

    private void OnApplicationFocus(bool enfocado)
    {
        if (!enfocado)
            CapturarCursor(false);
    }

    private void OnDisable(){RestaurarVisuales();if(camara!=null)camara.nearClipPlane=recorteOriginal;CapturarCursor(false);}
    public void RestaurarCursorJuego(){if(capturarRaton)CapturarCursor(true);}
}
