using UnityEngine;
using UnityEngine.UI;

public sealed class BarraVueloDron : MonoBehaviour
{
    [SerializeField] MovimientoRobot dron;
    [SerializeField] Image relleno;
    Camera camara; Canvas lienzo; Collider cuerpo;
    void Awake(){camara=Camera.main;lienzo=GetComponent<Canvas>();if(dron!=null)cuerpo=dron.GetComponent<Collider>();}
    void LateUpdate()
    {
        if(camara==null)camara=Camera.main;
        bool visible=dron!=null&&camara!=null&&dron.gameObject.activeInHierarchy&&dron.EstaControlado()&&Time.timeScale>0;
        lienzo.enabled=visible;if(!visible)return;
        var b=cuerpo!=null?cuerpo.bounds:new Bounds(dron.transform.position,Vector3.one);
        transform.position=b.center+camara.transform.right*(Mathf.Max(b.extents.x,b.extents.z)+.35f);
        transform.rotation=camara.transform.rotation;
        if(relleno!=null){relleno.fillAmount=dron.EnergiaVuelo;relleno.color=dron.EnergiaVuelo>.25f?Color.cyan:new Color(1,.4f,.12f);}
    }
}
