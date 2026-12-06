using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Rigidbody))]
public class PlataformaMovil : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Desplazamiento desde el centro a cada extremo, en ejes del mundo. X=5 recorre desde -5 hasta +5: 10 metros en total.")]
    private Vector3 recorrido = new Vector3(3, 0, 0);
    [SerializeField, Min(0.5f)]
    [Tooltip("Segundos de un ciclo completo de ida y vuelta.")]
    private float periodo = 4f;
    [SerializeField]
    private float desfase;
    [SerializeField, Tooltip("Muestra los extremos y la direccion en Scene al seleccionar la plataforma.")]
    private bool mostrarRecorrido = true;
    [SerializeField, Tooltip("Dibuja el volumen de la plataforma en ambos extremos del recorrido.")]
    private bool mostrarVolumenEnExtremos = true;
    private Rigidbody cuerpo;
    private Vector3 origen, anterior;
    private float inicio;
    private bool inicializada;
    public Vector3 VelocidadActual { get; private set; }
    public Vector3 VelocidadAnterior { get; private set; }
    public Vector3 CentroRecorrido => Application.isPlaying && inicializada ? origen : transform.position;
    public Vector3 ExtremoA => CentroRecorrido - recorrido;
    public Vector3 ExtremoB => CentroRecorrido + recorrido;
    public Vector3 Recorrido { get => recorrido; set => recorrido = value; }
    public bool MostrarRecorrido => mostrarRecorrido;
    public bool MostrarVolumenEnExtremos { get => mostrarVolumenEnExtremos; set => mostrarVolumenEnExtremos = value; }
    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        origen = cuerpo.position;
        inicio = Time.fixedTime;
        anterior = origen + recorrido * Mathf.Sin(desfase * Mathf.PI * 2f / periodo);
        cuerpo.position = anterior;
        inicializada = true;
    }

    private void FixedUpdate()
    {
        Mover(Time.fixedTime - inicio, Time.fixedDeltaTime);
    }

    private void Mover(float transcurrido, float paso)
    {
        Vector3 destino = origen + recorrido * Mathf.Sin((transcurrido + desfase) * Mathf.PI * 2f / periodo);
        VelocidadAnterior = VelocidadActual;
        VelocidadActual = (destino - anterior) / Mathf.Max(.001f, paso);
        // El personaje suma esta velocidad al estar apoyado. No se teletransportan pasajeros.
        cuerpo.MovePosition(destino);
        anterior = destino;
    }

    private void OnValidate() => periodo = Mathf.Max(0.5f, periodo);

    private void OnDrawGizmosSelected()
    {
        if (!mostrarRecorrido) return;
        Color anteriorColor = Gizmos.color;
        Gizmos.color = new Color(0.1f, 0.95f, 1f);
        Vector3 centro = CentroRecorrido, a = ExtremoA, b = ExtremoB;
        Gizmos.DrawLine(a, b);
        Gizmos.DrawWireSphere(centro, 0.18f);
        Gizmos.DrawWireCube(a, Vector3.one * 0.4f);
        Gizmos.DrawWireCube(b, Vector3.one * 0.4f);
        var apoyo = GetComponent<Collider>() ?? GetComponentInChildren<Collider>();
        if (mostrarVolumenEnExtremos && apoyo != null && apoyo.enabled && !apoyo.isTrigger)
        {
            Bounds limites = apoyo.bounds;
            Gizmos.color = new Color(0.1f, 0.95f, 1f, 0.45f);
            Gizmos.DrawWireCube(limites.center + a - transform.position, limites.size);
            Gizmos.DrawWireCube(limites.center + b - transform.position, limites.size);
            Gizmos.color = new Color(0.1f, 0.95f, 1f);
        }
        if (recorrido.sqrMagnitude > 0.0001f)
        {
            Vector3 direccion = recorrido.normalized;
            Vector3 lado = Vector3.Cross(direccion, Vector3.up);
            if (lado.sqrMagnitude < 0.01f) lado = Vector3.Cross(direccion, Vector3.right);
            lado.Normalize();
            float largo = Mathf.Min(0.8f, recorrido.magnitude * 0.3f);
            Gizmos.DrawLine(b, b - direccion * largo + lado * largo * 0.4f);
            Gizmos.DrawLine(b, b - direccion * largo - lado * largo * 0.4f);
            Gizmos.DrawLine(a, a + direccion * largo + lado * largo * 0.4f);
            Gizmos.DrawLine(a, a + direccion * largo - lado * largo * 0.4f);
        }
        Gizmos.color = anteriorColor;
    }
}
