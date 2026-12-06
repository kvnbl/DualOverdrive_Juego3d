using UnityEngine;
using UnityEngine.UI;
[RequireComponent(typeof(RawImage))]
public class EstaticaPantalla : MonoBehaviour
{
    [SerializeField,Range(0,.15f)] float intensidad=.045f;
    Texture2D textura;Color32[] pixeles;RawImage imagen;float siguiente;uint semilla=34219;
    void OnEnable(){imagen=GetComponent<RawImage>();imagen.raycastTarget=false;if(textura==null){textura=new Texture2D(96,64,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Repeat};pixeles=new Color32[96*64];}imagen.texture=textura;imagen.color=new Color(1,1,1,intensidad);}
    void Update()
    {
        if(Time.unscaledTime<siguiente||imagen==null)return;siguiente=Time.unscaledTime+.09f;int banda=(int)(Time.unscaledTime*11)%64;
        for(int i=0;i<pixeles.Length;i++){semilla^=semilla<<13;semilla^=semilla>>17;semilla^=semilla<<5;byte v=(byte)(semilla&255);pixeles[i]=new Color32(v,v,v,(byte)(i/96==banda?180:95));}
        textura.SetPixels32(pixeles);textura.Apply(false);imagen.color=new Color(1,1,1,intensidad);
    }
    void OnDestroy(){if(textura!=null)Destroy(textura);}
}
