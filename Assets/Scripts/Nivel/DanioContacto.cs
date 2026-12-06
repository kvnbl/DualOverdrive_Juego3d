using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class DanioContacto : MonoBehaviour
{
    [SerializeField, Min(1)] int danio = 2;
    void OnTriggerEnter(Collider otro) => Aplicar(otro);
    void OnTriggerStay(Collider otro) => Aplicar(otro);
    void Aplicar(Collider otro)
    {
        var enemigo=GetComponentInParent<VidaEnemigo>();if(enemigo!=null&&enemigo.Impacto!=null&&enemigo.Impacto.Bloqueado)return;
        if(enemigo!=null&&EstadoImpactoEnemigo.ComboEnCurso)return;
        var vida=otro.GetComponentInParent<VidaRobot>();
        var actor=otro.GetComponentInParent<MovimientoRobot>();
        if(vida!=null && actor!=null && actor.EstaControlado()) vida.RecibirDanio(danio);
    }
}
