using UnityEngine;
using UnityEngine.Rendering;

public sealed class RayoEnergiaFinal : MonoBehaviour
{
    Transform centro,exterior;LineRenderer[] hebras;Color color;float ancho;bool visible;
    public static RayoEnergiaFinal Crear(Transform padre,Color color,float ancho)
    {
        var g=new GameObject("Rayo");g.transform.SetParent(padre,false);var r=g.AddComponent<RayoEnergiaFinal>();r.color=color;r.ancho=ancho;
        r.centro=Pieza(g.transform,"Nucleo",PrimitiveType.Cylinder,"FaseFinal/NucleoEnergia",new Color(3,3,3));
        r.exterior=Pieza(g.transform,"Energia",PrimitiveType.Cylinder,"FaseFinal/Energia",color);
        r.hebras=new LineRenderer[3];for(int i=0;i<3;i++){r.hebras[i]=EfectosCombate.Linea(g.transform,"Arco",color,.12f);r.hebras[i].sharedMaterial=Resources.Load<Material>("FaseFinal/Energia");r.hebras[i].useWorldSpace=true;r.hebras[i].positionCount=18;}r.Mostrar(false);return r;
    }
    public static Transform Pieza(Transform padre,string nombre,PrimitiveType tipo,string material,Color color)
    {
        var g=GameObject.CreatePrimitive(tipo);g.name=nombre;g.transform.SetParent(padre,false);var col=g.GetComponent<Collider>();col.enabled=false;Destroy(col);
        var r=g.GetComponent<Renderer>();r.sharedMaterial=Resources.Load<Material>(material);r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;var b=new MaterialPropertyBlock();b.SetColor("_BaseColor",color);r.SetPropertyBlock(b);return g.transform;
    }
    public void Mostrar(bool activo){visible=activo;centro.gameObject.SetActive(activo);exterior.gameObject.SetActive(activo);foreach(var h in hebras)h.enabled=activo;}
    public void Actualizar(Vector3 origen,Vector3 destino,float potencia=1)
    {
        if(!visible)Mostrar(true);Vector3 d=destino-origen;float largo=d.magnitude;if(largo<.01f)return;Vector3 dir=d/largo;
        float pulso=1+Mathf.Sin(Time.time*47)*.035f;
        foreach(var p in new[]{centro,exterior}){p.position=(origen+destino)*.5f;p.rotation=Quaternion.FromToRotation(Vector3.up,dir);float a=ancho*(p==centro?.42f:1.65f)*Mathf.Max(.05f,potencia)*pulso;p.localScale=new Vector3(a,largo*.5f,a);}
        Vector3 x=Vector3.Cross(dir,Vector3.up).normalized;if(x.sqrMagnitude<.01f)x=Vector3.right;Vector3 y=Vector3.Cross(dir,x);
        for(int h=0;h<hebras.Length;h++)for(int i=0;i<18;i++){float f=i/17f,a=f*22-Time.time*14+h*Mathf.PI*2/3;float radio=ancho*.65f*Mathf.Sin(f*Mathf.PI);hebras[h].SetPosition(i,Vector3.Lerp(origen,destino,f)+(x*Mathf.Cos(a)+y*Mathf.Sin(a))*radio);}
    }
}
