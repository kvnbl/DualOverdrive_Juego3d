using UnityEngine;

public sealed class JaulaEnergia : MonoBehaviour
{
    ControlPersonajes control; MovimientoRobot robot; bool liberada;
    public bool Liberada => liberada;
    public event System.Action AlLiberar;
    public bool Capturar(ControlPersonajes gestor)
    {
        if(control!=null||liberada)return false;
        if(gestor==null||!gestor.EstablecerRobotAtrapado(true))return false;
        control=gestor;robot=gestor.Robot;transform.position=robot.transform.position;
        if(!AudioManager.Reproducir(SonidoJuego.CapturaRobot,transform.position))AudioManager.Reproducir(SonidoJuego.AlertaJefe,transform.position);
        EfectosCombate.Pulso(transform.position+Vector3.down*.8f,1.8f,new Color(.1f,.75f,1));return true;
    }
    void LateUpdate()
    {
        if(liberada)return;
        if(control==null||robot==null||!control.RobotAtrapado||!robot.gameObject.activeInHierarchy){Liberar();return;}
        transform.position=robot.transform.position;
    }
    public void Liberar()
    {
        if(liberada)return;liberada=true;
        if(control!=null&&control.RobotAtrapado)control.EstablecerRobotAtrapado(false);
        AlLiberar?.Invoke();
        Destroy(gameObject);
    }
    void OnDestroy(){if(!liberada){if(control!=null&&control.RobotAtrapado)control.EstablecerRobotAtrapado(false);AlLiberar?.Invoke();}}
}
