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
    [SerializeField]
    private float inclinacion = 24f;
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
    private readonly RaycastHit[] colisiones = new RaycastHit[32];
    private void Start()
    {
        distanciaActual = distancia;
        if (objetivo != null)
            ReiniciarSeguimiento();
        if (capturarRaton && Application.isFocused)
            CapturarCursor(true);
    }

    private void Update()
    {
        if (objetivo == null || Time.timeScale <= 0f)
        {
            CapturarCursor(false);
            return;
        }

        var teclado = Keyboard.current;
        var raton = Mouse.current;
        if (teclado != null && teclado.escapeKey.wasPressedThisFrame && capturarRaton)
            CapturarCursor(!cursorCapturado);
        if (capturarRaton && !cursorCapturado && raton != null && raton.leftButton.wasPressedThisFrame && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            CapturarCursor(true);
        Vector2 entrada = Vector2.zero;
        if (raton != null && (cursorCapturado || (!capturarRaton && raton.middleButton.isPressed)))
            entrada = raton.delta.ReadValue() * sensibilidadRaton;
        if (Gamepad.current != null)
            entrada += Gamepad.current.rightStick.ReadValue() * (sensibilidadMando * Time.unscaledDeltaTime);
        giro += entrada.x;
        inclinacion = Mathf.Clamp(inclinacion - entrada.y, limitesVerticales.x, limitesVerticales.y);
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
        if (objetivo == null || !objetivo.gameObject.activeInHierarchy)
            return;
        if (!iniciado)
            ReiniciarSeguimiento();
        Vector3 deseado = objetivo.position + Vector3.up * alturaObjetivo;
        pivote = Vector3.SmoothDamp(pivote, deseado, ref velocidadPivote, suavizadoSeguimiento);
        Vector3 direccion = Quaternion.Euler(inclinacion, giro, 0f) * Vector3.back;
        // La colision se mide desde el jugador para no atravesar esquinas.
        Vector3 origenColision = deseado;
        Vector3 propuesta = pivote + direccion * distancia;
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
        transform.rotation = Quaternion.LookRotation(deseado - transform.position, Vector3.up);
    }

    public void EstablecerObjetivo(Transform nuevoObjetivo)
    {
        if (objetivo == nuevoObjetivo && iniciado)
            return;
        objetivo = nuevoObjetivo;
        ReiniciarSeguimiento();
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

    private void OnDisable() => CapturarCursor(false);
}
