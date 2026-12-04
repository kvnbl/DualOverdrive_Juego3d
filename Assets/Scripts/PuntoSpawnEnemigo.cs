using UnityEngine;

public class PuntoSpawnEnemigo : MonoBehaviour
{
    [SerializeField] private GameObject prefabEnemigo;
    [SerializeField, Min(1)] private int cantidad = 1;
    [SerializeField] private bool ajustarAlSuelo = true;
    [SerializeField] private LayerMask capasSuelo = CapasJuego.Escenario;
    [SerializeField, Min(0.5f)] private float distanciaBusquedaSuelo = 5f;

    public int Cantidad => cantidad;
    public bool Configurado => prefabEnemigo != null && prefabEnemigo.GetComponentInChildren<VidaEnemigo>() != null && cantidad > 0;

    public VidaEnemigo Crear()
    {
        if (!Configurado) return null;
        Vector3 posicion = transform.position;
        if (ajustarAlSuelo && Physics.Raycast(posicion + Vector3.up * 0.25f, Vector3.down,
            out RaycastHit suelo, distanciaBusquedaSuelo, capasSuelo, QueryTriggerInteraction.Ignore))
            posicion = suelo.point;

        var enemigo = Instantiate(prefabEnemigo, posicion + Vector3.up, transform.rotation);
        Physics.SyncTransforms();
        float pie = float.PositiveInfinity;
        foreach (var colisionador in enemigo.GetComponentsInChildren<Collider>())
            if (colisionador.enabled && !colisionador.isTrigger)
                pie = Mathf.Min(pie, colisionador.bounds.min.y);
        if (!float.IsPositiveInfinity(pie))
            enemigo.transform.position += Vector3.up * (posicion.y + 0.02f - pie);
        if (enemigo.TryGetComponent(out Rigidbody cuerpo)) cuerpo.position = enemigo.transform.position;
        return enemigo.GetComponentInChildren<VidaEnemigo>();
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Configurado ? new Color(1f, 0.55f, 0.1f) : Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.3f, 0.3f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward);
    }
}
