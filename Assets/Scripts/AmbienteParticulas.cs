using UnityEngine;

[RequireComponent(typeof(ControlPersonajes))]
public sealed class AmbienteParticulas : MonoBehaviour
{
    [SerializeField,Range(0,1)] float intensidad=.65f;
    ControlPersonajes control;GameObject efecto;ParticleSystem[] sistemas;float proximaRevision;
    void Start()
    {
        control=GetComponent<ControlPersonajes>();var prefab=Resources.Load<GameObject>("Efectos/Ambiente");
        if(prefab==null)return;efecto=Instantiate(prefab);efecto.name="Ambiente";
        efecto.transform.position=control.ObtenerPersonajeActual().position+Vector3.up*6;
        sistemas=efecto.GetComponentsInChildren<ParticleSystem>();
        foreach(var ps in sistemas){var emision=ps.emission;emision.rateOverTimeMultiplier*=intensidad;ps.Play(false);}
    }
    void LateUpdate()
    {
        if(efecto==null||control==null)return;
        var actor=control.ObtenerPersonajeActual();if(actor!=null)efecto.transform.position=actor.position+Vector3.up*6;
        if(actor!=null&&Time.time>=proximaRevision)
        {
            proximaRevision=Time.time+.5f;bool exterior=!Physics.Raycast(actor.position+Vector3.up*.5f,Vector3.up,30,CapasJuego.Escenario,QueryTriggerInteraction.Ignore);
            foreach(var ps in sistemas){var emision=ps.emission;emision.enabled=exterior;}
        }
    }
    void OnDestroy(){if(efecto!=null)Destroy(efecto);}
}
