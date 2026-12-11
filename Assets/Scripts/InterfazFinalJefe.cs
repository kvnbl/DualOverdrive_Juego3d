using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public sealed class InterfazFinalJefe : MonoBehaviour
{
    [SerializeField] Canvas lienzo;
    [SerializeField] Image superior,inferior,blanco,reloj,ventaja;
    [SerializeField] TMP_Text titulo,ronda,ayuda;
    [SerializeField] GameObject panelQte;
    [SerializeField] TMP_Text[] teclas;
    [SerializeField] Image[] fondos;
    [SerializeField,Range(.03f,.2f)] float alturaBandas=.11f;
    float errorHasta;
    public Canvas Lienzo=>lienzo;
    public float Blanco=>blanco!=null?blanco.color.a:0;
    public void Construir()
    {
        if(lienzo!=null)return;
        lienzo=gameObject.AddComponent<Canvas>();lienzo.renderMode=RenderMode.ScreenSpaceOverlay;lienzo.sortingOrder=32000;
        var escala=gameObject.AddComponent<CanvasScaler>();escala.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;escala.referenceResolution=new Vector2(1920,1080);escala.matchWidthOrHeight=.5f;
        var font=Resources.Load<TMP_FontAsset>("Interfaz/FuentePixel");
        Image Imagen(Transform padre,string nombre,Vector2 min,Vector2 max,Color color)
        {
            var g=new GameObject(nombre,typeof(RectTransform),typeof(Image));g.transform.SetParent(padre,false);var im=g.GetComponent<Image>();im.color=color;im.raycastTarget=false;var r=im.rectTransform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return im;
        }
        TMP_Text Texto(Transform padre,string nombre,string contenido,Vector2 posicion,Vector2 tamano,int size)
        {
            var g=new GameObject(nombre,typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(padre,false);var t=g.GetComponent<TextMeshProUGUI>();t.font=font;t.text=contenido;t.fontSize=size;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;var r=t.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=posicion;r.sizeDelta=tamano;return t;
        }
        superior=Imagen(transform,"Banda superior",new Vector2(0,1-alturaBandas),Vector2.one,Color.black);
        inferior=Imagen(transform,"Banda inferior",Vector2.zero,new Vector2(1,alturaBandas),Color.black);
        titulo=Texto(transform,"Titulo","",new Vector2(0,160),new Vector2(1500,120),64);titulo.color=new Color(1,.4f,1);
        ayuda=Texto(transform,"Aviso","",new Vector2(0,-400),new Vector2(1500,65),25);
        panelQte=new GameObject("Sincronizacion",typeof(RectTransform));panelQte.transform.SetParent(transform,false);var rect=panelQte.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(0,-240);rect.sizeDelta=new Vector2(820,190);
        Imagen(panelQte.transform,"Fondo",Vector2.zero,Vector2.one,new Color(.015f,.02f,.04f,.88f));ronda=Texto(panelQte.transform,"Ronda","",new Vector2(0,66),new Vector2(780,40),24);
        teclas=new TMP_Text[5];fondos=new Image[5];
        for(int i=0;i<5;i++){var f=Imagen(panelQte.transform,"Tecla "+(i+1),new Vector2(.5f,.5f),new Vector2(.5f,.5f),Color.white);f.rectTransform.sizeDelta=new Vector2(110,78);fondos[i]=f;teclas[i]=Texto(f.transform,"Letra","W",Vector2.zero,new Vector2(104,74),39);}
        reloj=Imagen(panelQte.transform,"Tiempo",new Vector2(.06f,.06f),new Vector2(.94f,.095f),new Color(1,.75f,.2f));
        ventaja=Imagen(panelQte.transform,"Energia",new Vector2(.06f,.13f),new Vector2(.94f,.16f),new Color(.8f,.15f,1));
        blanco=Imagen(transform,"Blanco",Vector2.zero,Vector2.one,new Color(1,1,1,0));panelQte.SetActive(false);lienzo.enabled=false;
    }
    public void Mostrar(bool activo){if(lienzo==null)Construir();lienzo.enabled=activo;if(activo){FijarBlanco(0);Titulo("");Ayuda("");panelQte.SetActive(false);}}
    public void Bandas(bool mostrar){superior.enabled=inferior.enabled=mostrar;}
    public void Titulo(string texto){titulo.text=texto;}
    public void Ayuda(string texto){ayuda.text=texto;}
    public void FijarBlanco(float alpha){blanco.color=new Color(1,1,1,Mathf.Clamp01(alpha));}
    public void Error()=>errorHasta=Time.unscaledTime+.2f;
    public void OcultarReto(){if(panelQte!=null)panelQte.SetActive(false);}
    public void ActualizarReto(RetoSincronizacion reto)
    {
        panelQte.SetActive(true);Titulo("");ronda.text="SINCRONIZACION  "+(reto.Ronda+1)+" / "+reto.TotalRondas;Ayuda("PULSA LA TECLA RESALTADA");
        int n=reto.Secuencia.Length;
        for(int i=0;i<teclas.Length;i++)
        {
            bool visible=i<n;fondos[i].gameObject.SetActive(visible);if(!visible)continue;
            fondos[i].rectTransform.anchoredPosition=new Vector2((i-(n-1)*.5f)*130,-1);
            teclas[i].text=reto.Secuencia[i]==Key.Space?"ESP":reto.Secuencia[i].ToString();
            bool error=i==reto.Paso&&Time.unscaledTime<errorHasta;
            fondos[i].color=error?new Color(.9f,.1f,.1f):i<reto.Paso?new Color(.1f,.7f,.35f):i==reto.Paso?new Color(1,.7f,.1f):new Color(.18f,.2f,.26f);
            teclas[i].color=i==reto.Paso&&!error?Color.black:Color.white;
        }
        reloj.rectTransform.anchorMax=new Vector2(.06f+.88f*Mathf.Clamp01(reto.Restante/reto.TiempoTecla),.095f);
        ventaja.rectTransform.anchorMax=new Vector2(.06f+.88f*reto.Ventaja,.16f);
    }
}
