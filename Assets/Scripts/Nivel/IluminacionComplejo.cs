using UnityEngine;

public class IluminacionComplejo : MonoBehaviour
{
    [SerializeField] private Light[] luces;
    private ControlPersonajes control;
    private float siguiente;
    private void Awake()=>control=FindFirstObjectByType<ControlPersonajes>();
    private void Update()
    {
        if(Time.unscaledTime<siguiente || control==null)return;
        siguiente=Time.unscaledTime+.25f;var actor=control.ObtenerPersonajeActual();if(actor==null)return;
        foreach(var l in luces)if(l!=null){var d=l.transform.position-actor.position;l.enabled=d.x*d.x+d.z*d.z<65*65&&Mathf.Abs(d.y)<28;}
    }
}
