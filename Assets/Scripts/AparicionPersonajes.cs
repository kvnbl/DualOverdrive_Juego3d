using System.Collections;
using UnityEngine;
[RequireComponent(typeof(ControlPersonajes))]
public class AparicionPersonajes : MonoBehaviour
{
    [SerializeField,Min(.2f)] float duracion=1;
    ControlPersonajes control;bool presentando,proteccionRobot,proteccionDron;
    IEnumerator Start()
    {
        yield return null;control=GetComponent<ControlPersonajes>();if(control.PartidaTerminada)yield break;
        presentando=true;control.BloqueoCambio=true;proteccionRobot=control.Robot.GetComponent<VidaRobot>().Protegido;proteccionDron=control.Dron.GetComponent<VidaRobot>().Protegido;
        foreach(var a in new[]{control.Robot,control.Dron}){a.EstablecerInmovilizado(true);a.GetComponent<VidaRobot>().Protegido=true;EfectoTeletransporte.Emitir(a.transform,duracion);}
        yield return new WaitForSeconds(duracion);Restaurar();
    }
    void Restaurar()
    {
        if(!presentando||control==null)return;presentando=false;control.BloqueoCambio=false;
        if(control.Robot!=null){control.Robot.EstablecerInmovilizado(false);control.Robot.GetComponent<VidaRobot>().Protegido=proteccionRobot;}
        if(control.Dron!=null){control.Dron.EstablecerInmovilizado(false);control.Dron.GetComponent<VidaRobot>().Protegido=proteccionDron;}
    }
    void OnDisable(){Restaurar();}
}
