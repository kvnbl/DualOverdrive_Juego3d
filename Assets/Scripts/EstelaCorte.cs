using UnityEngine;
public class EstelaCorte : MonoBehaviour
{
    float inicio,vida=1.6f;bool circular;LineRenderer aro;Renderer[] visuales;MaterialPropertyBlock bloque;
    void Awake(){inicio=Time.time;bloque=new MaterialPropertyBlock();}
    public void Configurar(float segundos,bool radial,float radio=3.5f)
    {
        vida=segundos;circular=radial;
        if(radial){aro=gameObject.AddComponent<LineRenderer>();aro.useWorldSpace=false;aro.loop=true;aro.positionCount=64;aro.widthMultiplier=.18f;aro.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;aro.sharedMaterial=Resources.Load<Material>("Robot/CorteCircular");for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;aro.SetPosition(i,new Vector3(Mathf.Cos(a)*radio,.25f,Mathf.Sin(a)*radio));}}
        foreach(var p in GetComponentsInChildren<ParticleSystem>()){var m=p.main;m.loop=false;m.startLifetime=Mathf.Clamp(segundos,.6f,1.8f);}
        visuales=GetComponentsInChildren<Renderer>();Destroy(gameObject,segundos+.1f);
    }
    void Update()
    {
        if(visuales==null)return;float t=Mathf.Clamp01((Time.time-inicio)/vida);float alpha=Mathf.Pow(1-t,1.3f);
        if(circular){transform.localScale=Vector3.one*Mathf.Lerp(.7f,1,Mathf.SmoothStep(0,1,t*4));aro.startColor=aro.endColor=new Color(.35f,.95f,1,alpha);}
        else if(t<.3f)transform.Rotate(Vector3.up,240*Time.deltaTime,Space.World);
        foreach(var r in visuales)if(r!=null){r.GetPropertyBlock(bloque);var c=new Color(.6f,1,1,alpha);bloque.SetColor("_BaseColor",c);bloque.SetColor("_Color",c);r.SetPropertyBlock(bloque);}
    }
}
