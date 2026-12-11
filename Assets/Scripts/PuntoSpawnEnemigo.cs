using UnityEngine;

public class PuntoSpawnEnemigo : MonoBehaviour
{
    [SerializeField] private GameObject prefabEnemigo;
    [Tooltip("Opcional: enemigo ya colocado en la escena; se activa al entrar en la sala.")]
    [SerializeField] private VidaEnemigo enemigoEnEscena;
    [SerializeField, Min(1)] private int cantidad = 1;
    [SerializeField] private bool ajustarAlSuelo = true;
    [SerializeField] private LayerMask capasSuelo = CapasJuego.Escenario;
    [SerializeField, Min(0.5f)] private float distanciaBusquedaSuelo = 5f;
    [SerializeField,Min(0)] private float dispersion;

    public int Cantidad => enemigoEnEscena!=null?1:cantidad;
    public VidaEnemigo EnemigoEnEscena=>enemigoEnEscena;
    public bool Configurado => enemigoEnEscena!=null||prefabEnemigo != null && prefabEnemigo.GetComponentInChildren<VidaEnemigo>() != null && cantidad > 0;

    public VidaEnemigo Crear()
    {
        if (!Configurado) return null;
        if(enemigoEnEscena!=null)return enemigoEnEscena;
        Vector3 posicion = transform.position;
        if(dispersion>0&&cantidad>1)
        {
            for(int intento=0;intento<10;intento++){Vector2 variacion=Random.insideUnitCircle*dispersion;var candidato=posicion+new Vector3(variacion.x,0,variacion.y);if(Physics.Raycast(candidato+Vector3.up,Vector3.down,out var piso,distanciaBusquedaSuelo+1,capasSuelo,QueryTriggerInteraction.Ignore)&&!Physics.CheckBox(piso.point+Vector3.up*1.1f,Vector3.one*.65f,Quaternion.identity,CapasJuego.Escenario|(1<<6),QueryTriggerInteraction.Ignore)){posicion=piso.point;break;}}
        }
        if (ajustarAlSuelo && Physics.Raycast(posicion + Vector3.up * 0.25f, Vector3.down,
            out RaycastHit suelo, distanciaBusquedaSuelo, capasSuelo, QueryTriggerInteraction.Ignore))
            posicion = suelo.point;

        bool volador = prefabEnemigo.GetComponent<EnemigoVolador>() != null;
        float vuelo = volador ? prefabEnemigo.GetComponent<EnemigoVolador>().AlturaVuelo : 1f;
        var enemigo = Instantiate(prefabEnemigo, posicion + Vector3.up * vuelo, transform.rotation);
        Physics.SyncTransforms();
        float pie = float.PositiveInfinity;
        foreach (var colisionador in enemigo.GetComponentsInChildren<Collider>())
            if (colisionador.enabled && !colisionador.isTrigger)
                pie = Mathf.Min(pie, colisionador.bounds.min.y);
        if (!volador && !float.IsPositiveInfinity(pie))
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
