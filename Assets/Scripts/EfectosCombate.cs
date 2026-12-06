using UnityEngine;
public static class EfectosCombate
{
    public static void Explosion(Vector3 p,GameObject prefab=null,float escala=1)
    {
        if(prefab==null)prefab=Resources.Load<GameObject>("Robot/ImpactoLanzamiento");
        if(prefab!=null){var g=Object.Instantiate(prefab,p,Quaternion.identity);g.transform.localScale*=escala;Object.Destroy(g,4);}else Pulso(p,2,Color.cyan);
    }
    public static void Pulso(Vector3 p,float radio,Color color)
    {
        var g=new GameObject("Pulse");g.transform.position=p;g.AddComponent<PulsoCombate>().Preparar(radio,color);
    }
    public static LineRenderer Linea(Transform padre,string nombre,Color color,float ancho)
    {
        var l=new GameObject(nombre).AddComponent<LineRenderer>();l.transform.SetParent(padre,false);l.useWorldSpace=false;l.widthMultiplier=ancho;l.sharedMaterial=Resources.Load<Material>("Robot/CorteCircular");l.startColor=l.endColor=color;l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;return l;
    }
}
public class PulsoCombate : MonoBehaviour
{
    LineRenderer linea;float inicio,radio;Color color;
    public void Preparar(float r,Color c){radio=r;color=c;inicio=Time.time;linea=EfectosCombate.Linea(transform,"Ring",c,.12f);linea.loop=true;linea.positionCount=48;Destroy(gameObject,.55f);}
    void Update(){if(linea==null)return;float t=Mathf.Clamp01((Time.time-inicio)/.55f);for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48;linea.SetPosition(i,new Vector3(Mathf.Cos(a),.08f,Mathf.Sin(a))*radio*Mathf.Lerp(.15f,1,t));}var c=color;c.a=1-t;linea.startColor=linea.endColor=c;}
}
