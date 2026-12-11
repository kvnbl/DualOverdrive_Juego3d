using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class PresentacionJefe : MonoBehaviour
{
    TMP_Text texto;Canvas lienzo;float inicio,duracion;
    public static void Mostrar(string nombre,Color color,float segundos)
    {
        if(string.IsNullOrWhiteSpace(nombre))return;
        var g=new GameObject("Nombre del jefe",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));var p=g.AddComponent<PresentacionJefe>();p.lienzo=g.GetComponent<Canvas>();p.lienzo.renderMode=RenderMode.ScreenSpaceOverlay;p.lienzo.sortingOrder=200;
        var escala=g.GetComponent<CanvasScaler>();escala.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;escala.referenceResolution=new Vector2(1920,1080);escala.matchWidthOrHeight=.5f;
        var t=new GameObject("Nombre",typeof(RectTransform),typeof(TextMeshProUGUI));t.transform.SetParent(g.transform,false);p.texto=t.GetComponent<TextMeshProUGUI>();p.texto.font=Resources.Load<TMP_FontAsset>("Interfaz/FuentePixel");p.texto.text=nombre;p.texto.color=color;p.texto.fontSize=64;p.texto.alignment=TextAlignmentOptions.Center;p.texto.raycastTarget=false;
        var r=p.texto.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=new Vector2(0,180);r.sizeDelta=new Vector2(1600,140);p.inicio=Time.unscaledTime;p.duracion=Mathf.Max(.1f,segundos);Destroy(g,p.duracion+.1f);
    }
    void Update()
    {
        float t=Time.unscaledTime-inicio;if(t>=duracion){Destroy(gameObject);return;}
        lienzo.enabled=SecuenciaFinalJefe.Activa==null||!SecuenciaFinalJefe.Activa.BloqueaControl;
        texto.alpha=Mathf.Clamp01(t/.2f)*Mathf.Clamp01((duracion-t)/.5f);
    }
}
