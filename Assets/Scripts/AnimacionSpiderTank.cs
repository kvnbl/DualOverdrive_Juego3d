using System.Collections.Generic;
using UnityEngine;

public class AnimacionSpiderTank : MonoBehaviour
{
    struct Pieza{public Transform t;public Quaternion giro;public int fase;}
    readonly List<Pieza> patas=new List<Pieza>();
    [SerializeField] Transform cuerpoVisual;
    [SerializeField] float amplitudPatas=7;
    JefeSpiderTank jefe;Vector3 anterior,posicionCuerpo;Quaternion giroCuerpo;float paso,retroceso;
    void Start()
    {
        jefe=GetComponent<JefeSpiderTank>();anterior=transform.position;
        if(cuerpoVisual==null){var s=GetComponentInChildren<MeshRenderer>();if(s!=null)cuerpoVisual=s.transform.parent;}
        if(cuerpoVisual==null)return;posicionCuerpo=cuerpoVisual.localPosition;giroCuerpo=cuerpoVisual.localRotation;
        foreach(var r in cuerpoVisual.GetComponentsInChildren<MeshRenderer>())
        {
            string n=r.name.ToLowerInvariant();if(n.StartsWith("leg_")){patas.Add(new Pieza{t=r.transform,giro=r.transform.localRotation,fase=patas.Count%2});continue;}
            if(!n.Contains("pata")&&!n.Contains("femur")&&!n.Contains("tibia")&&!n.Contains("leg"))continue;
            var p=new GameObject("Joint").transform;p.position=r.bounds.center;p.rotation=r.transform.rotation;p.SetParent(r.transform.parent,true);r.transform.SetParent(p,true);patas.Add(new Pieza{t=p,giro=p.localRotation,fase=patas.Count%2});
        }
    }
    public void Retroceso(){retroceso=.18f;}
    void LateUpdate()
    {
        if(EstadoImpactoEnemigo.ImpideActuar(this))return;
        if(jefe==null||!jefe.Activo||jefe.Derrotado||jefe.EnFaseFinal||cuerpoVisual==null)return;
        float velocidad=(transform.position-anterior).magnitude/Mathf.Max(.001f,Time.deltaTime);anterior=transform.position;paso+=Time.deltaTime*Mathf.Lerp(2,11,Mathf.Clamp01(velocidad/6));
        float marcha=Mathf.Clamp01(velocidad/1.5f);
        foreach(var p in patas)if(p.t!=null)p.t.localRotation=p.giro*Quaternion.Euler(Mathf.Sin(paso+p.fase*Mathf.PI)*amplitudPatas*marcha,0,Mathf.Cos(paso+p.fase*Mathf.PI)*amplitudPatas*.35f*marcha);
        retroceso=Mathf.Max(0,retroceso-Time.deltaTime);float golpe=retroceso/.18f;
        cuerpoVisual.localPosition=posicionCuerpo+Vector3.up*(Mathf.Sin(paso*2)*.09f*marcha)-Vector3.forward*golpe*.18f;
        cuerpoVisual.localRotation=giroCuerpo*Quaternion.Euler(-golpe*3,0,Mathf.Sin(paso)*1.2f*marcha);
    }
}
