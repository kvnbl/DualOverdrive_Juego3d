using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class SalidaAscensoVolcanico : MonoBehaviour
{
    [SerializeField] private LavaAscendente lava;
    private bool reunidos;
    private void Awake()=>GetComponent<BoxCollider>().isTrigger=true;
    private void OnTriggerEnter(Collider c)=>Revisar(c);
    private void OnTriggerStay(Collider c)=>Revisar(c);
    private void Revisar(Collider c)
    {
        var a=c.GetComponentInParent<MovimientoRobot>();if(a==null||a.PuedeVolar||!a.EstaControlado())return;lava.Completar();
        if(reunidos||!lava.Terminada)return;reunidos=true;
        foreach(var dron in FindObjectsByType<MovimientoRobot>(FindObjectsSortMode.None))
            if(dron.PuedeVolar&&!dron.EstaControlado()&&dron.TryGetComponent(out VidaRobot vida)&&vida.EstaVivo()&&((dron.transform.position-a.transform.position).sqrMagnitude>64||dron.transform.position.y<a.transform.position.y-.5f))
            {
                var p=transform.position+new Vector3(1.6f,.2f,-1.2f);dron.CancelarImpulso();dron.transform.position=p;
                if(dron.TryGetComponent(out Rigidbody rb)){rb.position=p;if(!rb.isKinematic)rb.linearVelocity=Vector3.zero;}Physics.SyncTransforms();
            }
    }
}
