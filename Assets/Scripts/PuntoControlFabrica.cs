using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class PuntoControlFabrica : MonoBehaviour
{
    [SerializeField]
    private EstadoFabrica estado;
    [SerializeField]
    private int indice;
    private void OnTriggerEnter(Collider otro)
    {
        var movimiento = otro.GetComponentInParent<MovimientoRobot>();
        if (movimiento != null && movimiento.EstaControlado() && estado != null)
            estado.GuardarCheckpoint(indice);
    }
}
