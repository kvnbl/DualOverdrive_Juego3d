using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class AvisoAtaque : MonoBehaviour
{
    Mesh malla;Renderer visual;float inicio;
    bool relleno;
    MaterialPropertyBlock bloque;
    void Awake(){bloque=new MaterialPropertyBlock();}
    public static AvisoAtaque Circulo(Vector3 centro,float radio,float segundos)
    {
        var v=new List<Vector3>();var t=new List<int>();const int n=48;
        for(int i=0;i<n;i++)
        {
            float a=i*2*Mathf.PI/n,b=(i+1)*2*Mathf.PI/n;Vector3 x=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)),y=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));int j=v.Count;
            v.Add(x*radio);v.Add(y*radio);v.Add(x*radio*.88f);v.Add(y*radio*.88f);t.AddRange(new[]{j,j+2,j+1,j+1,j+2,j+3});
        }
        Rectangulo(v,t,new Vector3(-radio*.3f,0,-.04f),new Vector3(radio*.3f,0,.04f));Rectangulo(v,t,new Vector3(-.04f,0,-radio*.3f),new Vector3(.04f,0,radio*.3f));
        return Crear(centro,Quaternion.identity,v,t,segundos);
    }
    public static AvisoAtaque Trayecto(Vector3 centro,Vector3 direccion,float ancho,float largo,float segundos)
    {
        var v=new List<Vector3>();var t=new List<int>();float mitad=ancho*.5f;
        Rectangulo(v,t,new Vector3(-mitad,0,0),new Vector3(mitad,0,largo));
        var aviso=Crear(centro,Quaternion.LookRotation(direccion),v,t,segundos);aviso.relleno=true;aviso.ActualizarColor();return aviso;
    }
    static void Rectangulo(List<Vector3> v,List<int> t,Vector3 a,Vector3 b){int i=v.Count;v.Add(a);v.Add(new Vector3(a.x,0,b.z));v.Add(b);v.Add(new Vector3(b.x,0,a.z));t.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
    static AvisoAtaque Crear(Vector3 punto,Quaternion giro,List<Vector3> v,List<int> t,float segundos)
    {
        var g=new GameObject("Aviso"){layer=2};g.transform.SetPositionAndRotation(punto+Vector3.up*.07f,giro);var aviso=g.AddComponent<AvisoAtaque>();aviso.malla=new Mesh{name="Area"};aviso.malla.SetVertices(v);aviso.malla.SetTriangles(t,0);aviso.malla.RecalculateBounds();g.AddComponent<MeshFilter>().sharedMesh=aviso.malla;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=Resources.Load<Material>("Efectos/Aviso");r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;aviso.visual=r;aviso.inicio=Time.time;Destroy(g,segundos+.2f);return aviso;
    }
    void Update()=>ActualizarColor();
    void ActualizarColor(){if(visual==null)return;float pulso=Mathf.Abs(Mathf.Sin((Time.time-inicio)*10));var c=relleno?new Color(1,.025f,.02f,.28f+.14f*pulso):new Color(1,.2f,.04f,.55f+.35f*pulso);bloque.SetColor("_BaseColor",c);visual.SetPropertyBlock(bloque);}
    void OnDestroy(){if(malla!=null)Destroy(malla);}
}
