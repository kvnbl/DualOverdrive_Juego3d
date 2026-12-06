using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class GuiaCamaraIndustrial : MonoBehaviour
{
    [SerializeField] private Vector3 direccion=Vector3.forward;
    private readonly HashSet<MovimientoRobot> orientados=new HashSet<MovimientoRobot>();
    private void Awake()=>GetComponent<BoxCollider>().isTrigger=true;
    private void OnTriggerStay(Collider otro)
    {
        var a=otro.GetComponentInParent<MovimientoRobot>();
        if(a==null||a.PuedeVolar||!a.EstaControlado()||!a.EnSuelo||orientados.Contains(a))return;
        if(Camera.main!=null&&Camera.main.TryGetComponent(out CamaraRobot camara)&&camara.isActiveAndEnabled){camara.OrientarRecorrido(direccion);orientados.Add(a);}
    }
    private void OnTriggerExit(Collider otro){var a=otro.GetComponentInParent<MovimientoRobot>();if(a!=null)orientados.Remove(a);}
}
