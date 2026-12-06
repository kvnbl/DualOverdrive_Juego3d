using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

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
    private float suavizadoSeguimiento = 0.06f;
    [SerializeField, Min(0.01f)]
    private float suavizadoAlejamiento = 0.2f;
    private float giro, distanciaActual, velocidadDistancia;
    private Vector3 pivote, velocidadPivote;
    private bool iniciado, cursorCapturado;
    private float guiaHasta,giroGuia,velocidadGuia;
    [Header("Seguimiento de combo aereo")]
    [SerializeField] bool autoApuntarCombo=true;
    [SerializeField,Min(.01f)] float suavizadoCombo=.1f;
    float velocidadGiroCombo,velocidadInclinacionCombo;
    private readonly RaycastHit[] colisiones = new RaycastHit[32];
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
        if(Time.unscaledTime<guiaHasta)
        {
            giro=Mathf.SmoothDampAngle(giro,giroGuia,ref velocidadGuia,.2f,Mathf.Infinity,Time.unscaledDeltaTime);
            inclinacion=Mathf.Lerp(inclinacion,18,1-Mathf.Exp(-Time.unscaledDeltaTime*5));
        }
        giro += entrada.x;
        bool apuntandoDron = objetivo.TryGetComponent(out MovimientoRobot actor) && actor.PuedeVolar;
        Vector2 limites = apuntandoDron ? limitesVerticalesDron : limitesVerticales;
        inclinacion = Mathf.Clamp(inclinacion - entrada.y, limites.x, limites.y);
        if (raton != null && (cursorCapturado || !capturarRaton))
            distancia = Mathf.Clamp(distancia - Mathf.Clamp(raton.scroll.ReadValue().y / 120f, -3f, 3f) * 0.65f, distanciaMinima, distanciaMaxima);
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
        Vector3 deseado = objetivo.position + Vector3.up * alturaObjetivo;
        Vector3 puntoMira=deseado;
        if(autoApuntarCombo&&objetivo.TryGetComponent<CombateRobot>(out var combate)&&combate.ObjetivoAereo!=null&&objetivo.GetComponent<MovimientoRobot>().EstaControlado()&&objetivo.GetComponent<MovimientoRobot>().EnComboAereo)
        {
            var rival=combate.ObjetivoAereo;var col=rival.GetComponent<Collider>();Vector3 blanco=col!=null?col.ClosestPoint(deseado):rival.transform.position;
            Vector3 hacia=blanco-deseado;if(hacia.sqrMagnitude>.1f){float meta=Mathf.Atan2(hacia.x,hacia.z)*Mathf.Rad2Deg;giro=Mathf.SmoothDampAngle(giro,meta,ref velocidadGiroCombo,suavizadoCombo,Mathf.Infinity,Time.deltaTime);inclinacion=Mathf.SmoothDampAngle(inclinacion,Mathf.Clamp(14-Mathf.Atan2(hacia.y,Mathf.Max(.1f,Vector3.ProjectOnPlane(hacia,Vector3.up).magnitude))*Mathf.Rad2Deg,-15,35),ref velocidadInclinacionCombo,suavizadoCombo,Mathf.Infinity,Time.deltaTime);puntoMira=Vector3.Lerp(deseado,blanco,.6f);}
        }
        pivote = Vector3.SmoothDamp(pivote, deseado, ref velocidadPivote, suavizadoSeguimiento);
        Vector3 direccion = Quaternion.Euler(inclinacion, giro, 0f) * Vector3.back;
        // La colision se mide desde el jugador para no atravesar esquinas.
        Vector3 origenColision = deseado;
        Vector3 derecha=Quaternion.Euler(0,giro,0)*Vector3.right;
        float hombro=desplazamientoHombro*Mathf.Clamp(distancia/6.5f,.3f,2);
        Vector3 encuadre=pivote+derecha*hombro;
        Vector3 propuesta = encuadre + direccion * distancia;
        Vector3 recorrido = propuesta - origenColision;
        float limite = recorrido.magnitude;
        int cantidad = Physics.SphereCastNonAlloc(origenColision, radioColision, recorrido.normalized, colisiones, limite, capasObstaculos, QueryTriggerInteraction.Ignore);
        RaycastHit[] impactos = colisiones;
        if (cantidad == colisiones.Length)
        {
            impactos = Physics.SphereCastAll(origenColision, radioColision, recorrido.normalized, limite, capasObstaculos, QueryTriggerInteraction.Ignore);
            cantidad = impactos.Length;
        }

        float permitida = limite;
        for (int i = 0; i < cantidad; i++)
        {
            var col = impactos[i].collider;
            if (col == null || col.GetComponentInParent<MovimientoRobot>() != null || col.GetComponentInParent<VidaEnemigo>() != null)
                continue;
            permitida = Mathf.Min(permitida, Mathf.Max(0.05f, impactos[i].distance - 0.08f));
        }

        if (permitida < distanciaActual)
        {
            distanciaActual = permitida;
            velocidadDistancia = 0f;
        }
        else
            distanciaActual = Mathf.SmoothDamp(distanciaActual, permitida, ref velocidadDistancia, suavizadoAlejamiento);
        transform.position = origenColision + recorrido.normalized * Mathf.Min(permitida, distanciaActual);
        Vector3 encuadreFinal=puntoMira+derecha*hombro*Mathf.Clamp01(Mathf.Min(permitida,distanciaActual)/Mathf.Max(.1f,limite));
        transform.rotation = Quaternion.LookRotation(encuadreFinal - transform.position, Vector3.up);
    }

    public void EstablecerObjetivo(Transform nuevoObjetivo)
    {
        if (objetivo == nuevoObjetivo && iniciado)
            return;
        objetivo = nuevoObjetivo;
        ReiniciarSeguimiento();
    }

    public void OrientarRecorrido(Vector3 direccion)
    {
        if(!isActiveAndEnabled||direccion.sqrMagnitude<.01f)return;
        giroGuia=Mathf.Atan2(direccion.x,direccion.z)*Mathf.Rad2Deg;velocidadGuia=0;guiaHasta=Time.unscaledTime+.9f;
    }

    public void SincronizarTrasReubicacion(Transform personaje)
    { if(objetivo==personaje)ReiniciarSeguimiento(); }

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

    private void OnDisable() => CapturarCursor(false);
    public void RestaurarCursorJuego(){if(capturarRaton)CapturarCursor(true);}
}
