using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class MenuJuego
{
    void ActualizarTextosControles()
    {
        if(paginaControles==null)return;
        foreach(var texto in paginaControles.GetComponentsInChildren<TMP_Text>(true))
        {
            if(texto.text.Contains("F  PUNOS / ESPADA")){texto.text=ControlesRobot;continue;}
            if(texto.text.Contains("ESPACIO  ASCENDER")){texto.text=ControlesDron;continue;}
            texto.text=texto.text.Replace("IZQ. > IZQ. > DER.","DER.  LANZAMIENTO");
            if(texto.text.Contains("R  ASISTENCIA: 5 DISPAROS")&&!texto.text.Contains("MANTENER R  ASISTENCIA CARGADA"))
                texto.text=texto.text.Replace("R  ASISTENCIA: 5 DISPAROS","R  ASISTENCIA: 5 DISPAROS\nMANTENER R  ASISTENCIA CARGADA");
        }
    }
    const string ControlesRobot="IZQ.  COMBO NORMAL\nMANTENER IZQ.  CARGADO\nDER.  LANZAMIENTO\nF  PUNOS / ESPADA\nR  ASISTENCIA: 5 DISPAROS\nMANTENER R  ASISTENCIA CARGADA\nSHIFT  DASH CON PROTECCION";
    const string ControlesDron="IZQ.  DISPARO NORMAL\nMANTENER IZQ.  BALA CARGADA\nMANTENER DER.  ESCUDO\nR  ASISTENCIA DEL ROBOT\nESPACIO  ASCENDER\nSHIFT  EMBESTIDA\nEL DASH NO DA PROTECCION";
    static readonly Color Fondo=new Color(.018f,.03f,.065f,1),Panel=new Color(.035f,.08f,.14f,1),Cian=new Color(.2f,.85f,1),Naranja=new Color(1,.65f,.18f);
    RectTransform Rect(Transform padre,string nombre,Vector2 p,Vector2 tam)
    {
        var r=new GameObject(nombre,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(padre,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=p;r.sizeDelta=tam;return r;
    }
    Image Imagen(Transform padre,string nombre,Vector2 p,Vector2 tam,Color color)
    {var r=Rect(padre,nombre,p,tam);var i=r.gameObject.AddComponent<Image>();i.color=color;i.raycastTarget=false;return i;}
    TMP_Text Texto(Transform padre,string nombre,string texto,Vector2 p,Vector2 tam,int tamano,Color color)
    {
        var r=Rect(padre,nombre,p,tam);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=fuentePixel;t.fontSize=tamano;t.text=texto;t.color=color;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.overflowMode=TextOverflowModes.Overflow;t.textWrappingMode=TextWrappingModes.Normal;return t;
    }
    void Marco(Transform padre,Vector2 p,Vector2 tam)
    {
        Imagen(padre,"Frame",p,tam,Cian*.55f);Imagen(padre,"Inset",p,tam-Vector2.one*6,Panel);
        foreach(int lado in new[]{-1,1})foreach(int arriba in new[]{-1,1}){var q=p+new Vector2(lado*(tam.x*.5f-12),arriba*(tam.y*.5f-3));Imagen(padre,"Corner",q,new Vector2(24,6),Naranja);}
    }
    Button Boton(Transform padre,string nombre,string texto,float y,float x=0,float ancho=420)
    {
        var r=Rect(padre,nombre,new Vector2(x,y),new Vector2(ancho,50));var image=r.gameObject.AddComponent<Image>();image.color=new Color(.05f,.16f,.25f);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;
        var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color(.4f,.9f,1);c.selectedColor=new Color(.4f,.9f,1);c.pressedColor=new Color(1,.7f,.25f);b.colors=c;
        Imagen(r,"Accent",new Vector2(-ancho*.5f+3,0),new Vector2(6,50),Cian);Texto(r,"Label",texto,Vector2.zero,new Vector2(ancho-24,44),22,Color.white);return b;
    }
    GameObject Pagina(string nombre)
    {return Rect(lienzo.transform,nombre,Vector2.zero,new Vector2(1280,720)).gameObject;}
    void Cabecera(Transform p,string titulo,string subtitulo)
    {
        Texto(p,"Title",titulo,new Vector2(0,225),new Vector2(1120,86),48,Color.white);
        Texto(p,"Subtitle",subtitulo,new Vector2(0,162),new Vector2(1100,40),20,Cian);
        Imagen(p,"Rule",new Vector2(0,135),new Vector2(760,3),Cian*.5f);
    }
    public void ConstruirVista()
    {
        if(lienzo!=null)return;
        var go=new GameObject("Menu UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(transform,false);lienzo=go.GetComponent<Canvas>();lienzo.renderMode=RenderMode.ScreenSpaceOverlay;lienzo.sortingOrder=32765;lienzo.pixelPerfect=true;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=.5f;
        var bg=Imagen(go.transform,"Background",Vector2.zero,new Vector2(4000,3000),Fondo);bg.raycastTarget=true;
        for(int i=0;i<18;i++)Imagen(go.transform,"Background line",new Vector2(0,-340+i*40),new Vector2(2200,1),new Color(.05f,.15f,.21f,.3f));
        Imagen(go.transform,"Top rail",new Vector2(0,342),new Vector2(1200,3),Cian*.5f);Imagen(go.transform,"Bottom rail",new Vector2(0,-342),new Vector2(1200,3),Cian*.5f);
        paginaInicio=Pagina("Start");paginaPausa=Pagina("Pause");paginaControles=Pagina("Controls");paginaVictoria=Pagina("Victory");paginaDerrota=Pagina("Defeat");paginaTransicion=Pagina("Loading");
        var home=paginaInicio.transform;Texto(home,"Game title",tituloJuego,new Vector2(0,267),new Vector2(1160,82),52,Color.white);Texto(home,"Heading","SELECCION DE DESTINO",new Vector2(0,207),new Vector2(900,36),18,Cian);
        Marco(home,new Vector2(0,30),new Vector2(476,294));
        var imagen=Rect(home,"Portrait",new Vector2(0,37),new Vector2(450,242));var raw=imagen.gameObject.AddComponent<RawImage>();raw.texture=retratoJefe;raw.raycastTarget=false;
        var ruido=Rect(imagen,"Static",Vector2.zero,new Vector2(450,242));ruido.gameObject.AddComponent<RawImage>().color=new Color(1,1,1,0);ruido.gameObject.AddComponent<EstaticaPantalla>();
        Texto(home,"Target","SPIDER TANK",new Vector2(0,-97),new Vector2(450,32),18,Naranja);Texto(home,"Level","FABRICA DEL VOLCAN",new Vector2(0,-150),new Vector2(1100,48),30,Color.white);
        Boton(home,"Teleport","TELETRANSPORTARSE",-218);Boton(home,"StartControls","CONTROLES",-287,-140,250);Boton(home,"Exit","SALIR",-287,140,250);
        Texto(home,"Status","SECTOR 01  /  DESTINO CONFIRMADO",new Vector2(0,-321),new Vector2(1100,26),14,Cian);
        Cabecera(paginaPausa.transform,"PAUSA","FABRICA DEL VOLCAN");Boton(paginaPausa.transform,"Resume","CONTINUAR",65);Boton(paginaPausa.transform,"PauseControls","CONTROLES Y COMBOS",0);Boton(paginaPausa.transform,"Retry","REINTENTAR CHECKPOINT",-65);Boton(paginaPausa.transform,"PauseHome","VOLVER AL INICIO",-130);
        Cabecera(paginaVictoria.transform,"NIVEL COMPLETADO","FABRICA DEL VOLCAN  /  SPIDER TANK DERROTADO");Texto(paginaVictoria.transform,"Result","MISION COMPLETADA",new Vector2(0,45),new Vector2(1000,56),28,Naranja);Boton(paginaVictoria.transform,"VictoryHome","VOLVER AL INICIO",-65);Boton(paginaVictoria.transform,"Replay","JUGAR DE NUEVO",-130);
        Cabecera(paginaDerrota.transform,"DERROTA","AMBOS PERSONAJES FUERA DE SERVICIO");Boton(paginaDerrota.transform,"DefeatRetry","REINTENTAR CHECKPOINT",0);Boton(paginaDerrota.transform,"DefeatHome","VOLVER AL INICIO",-65);
        Cabecera(paginaControles.transform,"CONTROLES Y COMBOS","DOS PERSONAJES  /  UN SOLO EQUIPO");
        string[] titulos={"ROBOT","DRON","COMBOS"};string[] cuerpo={"IZQ.  COMBO NORMAL\nMANTENER IZQ.  CARGADO\nDER.  LANZAMIENTO\nF  PUNOS / ESPADA\nR  ASISTENCIA: 5 DISPAROS\nMANTENER R  ASISTENCIA CARGADA\nSHIFT  DASH CON PROTECCION","IZQ.  DISPARO NORMAL\nMANTENER IZQ.  BALA CARGADA\nMANTENER DER.  ESCUDO\nR  ASISTENCIA DEL ROBOT\nESPACIO  ASCENDER\nSHIFT  EMBESTIDA\nEL DASH NO DA PROTECCION","DER.  LANZAMIENTO\nLEVANTAR Y SEGUIR AL RIVAL\nIZQ. EN EL AIRE  COMBO\nDER. EN EL AIRE  REMATE\nX  ATAQUE CONJUNTO\nJEFE: AGOTAR RESISTENCIA\nLUEGO COMBEAR HASTA 12 GOLPES"};
        for(int i=0;i<3;i++){float x=(i-1)*390;Marco(paginaControles.transform,new Vector2(x,-18),new Vector2(370,280));Texto(paginaControles.transform,"Column title",titulos[i],new Vector2(x,98),new Vector2(350,36),24,Naranja);var t=Texto(paginaControles.transform,"Column text",cuerpo[i],new Vector2(x,-30),new Vector2(350,224),17,Color.white);t.lineSpacing=12;}
        Texto(paginaControles.transform,"Shared","WASD: MOVER  /  RATON: CAMARA  /  TAB: CAMBIAR  /  ESC: PAUSA",new Vector2(0,-195),new Vector2(1200,42),18,Cian);Boton(paginaControles.transform,"Back","VOLVER",-265);
        Cabecera(paginaTransicion.transform,"TELETRANSPORTE","CARGANDO DESTINO...");Texto(paginaTransicion.transform,"Loading label","ESPERE",new Vector2(0,-20),new Vector2(900,80),30,Naranja);
        var hintRoot=new GameObject("Tutorial HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));hintRoot.transform.SetParent(transform,false);var hintCanvas=hintRoot.GetComponent<Canvas>();hintCanvas.renderMode=RenderMode.ScreenSpaceOverlay;hintCanvas.sortingOrder=20;var hs=hintRoot.GetComponent<CanvasScaler>();hs.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;hs.referenceResolution=new Vector2(1280,720);hs.matchWidthOrHeight=.5f;avisoInicial=Texto(hintRoot.transform,"Control hint","",new Vector2(0,-280),new Vector2(1000,90),17,Color.white);
        paginaInicio.SetActive(esInicio);paginaPausa.SetActive(false);paginaControles.SetActive(false);paginaVictoria.SetActive(false);paginaDerrota.SetActive(false);paginaTransicion.SetActive(false);lienzo.gameObject.SetActive(esInicio);avisoInicial.gameObject.SetActive(!esInicio);
    }
}
