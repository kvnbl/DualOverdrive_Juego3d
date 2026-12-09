using UnityEngine;
public class BrilloJaula : MonoBehaviour
{
    Renderer[] barras;MaterialPropertyBlock b;
    void Awake(){barras=GetComponentsInChildren<MeshRenderer>();b=new MaterialPropertyBlock();}
    void Update()
    {
        float pulso=2.8f+Mathf.Sin(Time.time*5)*.5f;
        foreach(var r in barras)if(r!=null){r.GetPropertyBlock(b);var color=r.GetComponent<NucleoJaula>()!=null?new Color(1,.55f,.05f):new Color(.05f,.6f,1);b.SetColor("_BaseColor",color*pulso);b.SetColor("_EmissionColor",color*pulso*1.8f);r.SetPropertyBlock(b);}
    }
}
