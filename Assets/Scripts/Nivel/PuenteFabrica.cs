using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Rigidbody))]
public class PuenteFabrica : MonoBehaviour
{
    [SerializeField] private Vector3 desplazamientoOculto = new Vector3(0f, -6f, 0f);
    [SerializeField, Min(0.2f)] private float segundosDespliegue = 2.5f;
    private Vector3 destino;
    private Rigidbody cuerpo;
    private float progreso;
    private bool desplegar;
    public bool Transitable => progreso >= 1f;
    private void Awake()
    {
        destino = transform.localPosition;
        // El fallback conserva las escenas creadas antes de requerir Rigidbody.
        if (!TryGetComponent(out cuerpo)) cuerpo = gameObject.AddComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        cuerpo.position = PosicionMundo(destino + desplazamientoOculto);
        // La geometria es solida tambien cuando esta abajo y mientras asciende.
        foreach (var colision in GetComponentsInChildren<Collider>(true))
            if (!colision.isTrigger) colision.enabled = true;
    }
    public void Activar() => desplegar = true;
    private void FixedUpdate()
    {
        if (!desplegar || progreso >= 1f) return;
        progreso = Mathf.MoveTowards(progreso, 1f, Time.fixedDeltaTime / segundosDespliegue);
        Vector3 posicionLocal = destino + desplazamientoOculto * (1f - Mathf.SmoothStep(0f, 1f, progreso));
        cuerpo.MovePosition(PosicionMundo(posicionLocal));
    }

    private Vector3 PosicionMundo(Vector3 posicionLocal)
        => transform.parent != null ? transform.parent.TransformPoint(posicionLocal) : posicionLocal;
}
