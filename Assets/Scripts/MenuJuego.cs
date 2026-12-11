using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-500)]
public partial class MenuJuego : MonoBehaviour
{
    public enum Pantalla { Jugando, Inicio, Pausa, Controles, Victoria, Derrota, Transicion }
    [SerializeField] bool esInicio;
    [SerializeField] string tituloJuego="DUAL OVERDRIVE";
    [SerializeField] string escenaInicio="Inicio",escenaNivel="Scene";
    [SerializeField] TMP_FontAsset fuentePixel;
    [SerializeField] Texture2D retratoJefe;
    [SerializeField] Canvas lienzo;
    [SerializeField] GameObject paginaInicio,paginaPausa,paginaControles,paginaVictoria,paginaDerrota,paginaTransicion;
    [SerializeField] TMP_Text avisoInicial;
    public static MenuJuego Instancia {get;private set;}
    public static bool BloqueaEntrada=>(Instancia!=null&&Instancia.Actual!=Pantalla.Jugando)||(SecuenciaFinalJefe.Activa!=null&&SecuenciaFinalJefe.Activa.BloqueaControl);
    public Pantalla Actual {get;private set;}
    public bool EsInicio=>esInicio;
    Pantalla anterior;ControlPersonajes control;float inicioNivel;bool cargando;
    void Awake()
    {
        Instancia=this;Time.timeScale=1;Application.runInBackground=true;control=GetComponent<ControlPersonajes>();inicioNivel=Time.unscaledTime;
        if(fuentePixel==null)fuentePixel=Resources.Load<TMP_FontAsset>("Interfaz/FuentePixel");
        if(retratoJefe==null)retratoJefe=Resources.Load<Texture2D>("Interfaz/Tarantula");
        if(lienzo==null)ConstruirVista();
        if(paginaInicio!=null){var titulo=paginaInicio.transform.Find("Game title")?.GetComponent<TMP_Text>();if(titulo!=null)titulo.text=tituloJuego;}
        if(EventSystem.current==null)new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        var modulo=EventSystem.current!=null?EventSystem.current.GetComponent<InputSystemUIInputModule>():null;if(modulo!=null&&modulo.actionsAsset==null)modulo.AssignDefaultActions();
        ActualizarTextosControles();Vincular();Mostrar(esInicio?Pantalla.Inicio:Pantalla.Jugando);
    }
    void Update()
    {
        if(!(SecuenciaFinalJefe.Activa!=null&&SecuenciaFinalJefe.Activa.BloqueaControl)&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if(Actual==Pantalla.Jugando)Pausar();else if(Actual==Pantalla.Pausa)Continuar();else if(Actual==Pantalla.Controles)VolverDeControles();
        }
        if(avisoInicial!=null)
        {
            float t=Time.unscaledTime-inicioNivel;avisoInicial.gameObject.SetActive(!esInicio&&Actual==Pantalla.Jugando&&t<36&&!(SecuenciaFinalJefe.Activa!=null&&SecuenciaFinalJefe.Activa.BloqueaControl));
            avisoInicial.text=t<12?"WASD  MOVER    ESPACIO  SALTAR / VOLAR    SHIFT  DASH\nTAB  CAMBIAR PERSONAJE    ESC PAUSA Y CONTROLES":t<24?"CLIC IZQ.  ATAQUE    MANTENER IZQ.  CARGADO\n DERECHO  LANZAMIENTO    F  ESPADA / PUNOS":"R  ASISTENCIA DEL COMPANERO\nROBOT: MANTENER R  ASISTENCIA CARGADA    X: ATAQUE CONJUNTO";
        }
    }
    public void Pausar(){if(esInicio||Actual!=Pantalla.Jugando||(control!=null&&control.PartidaTerminada))return;control?.GetComponent<CombateCooperativo>()?.CancelarEntradas();Mostrar(Pantalla.Pausa);}
    public void Continuar(){if(Actual!=Pantalla.Pausa&&Actual!=Pantalla.Controles)return;Mostrar(Pantalla.Jugando);if(Camera.main!=null)Camera.main.GetComponent<CamaraRobot>()?.RestaurarCursorJuego();}
    public void AbrirControles(){anterior=esInicio?Pantalla.Inicio:Pantalla.Pausa;Mostrar(Pantalla.Controles);}
    public void VolverDeControles(){Mostrar(anterior);}
    public void MostrarVictoria(){if(!cargando)Mostrar(Pantalla.Victoria);}
    public void MostrarDerrota(){if(!cargando)Mostrar(Pantalla.Derrota);}
    public void Teletransportarse()=>Cargar(escenaNivel,true);
    public void Reintentar()=>Cargar(escenaNivel,false);
    public void VolverAlInicio()=>Cargar(escenaInicio,false);
    void Cargar(string escena,bool nueva)
    {
        if(cargando)return;cargando=true;
        if(nueva){ProgresoNivelFabrica.ReiniciarProgreso();EstadoFabrica.ReiniciarProgreso();}
        control?.GetComponent<CombateCooperativo>()?.CancelarEntradas();StartCoroutine(CargarEscena(escena));
    }
    IEnumerator CargarEscena(string escena)
    {
        Mostrar(Pantalla.Transicion);yield return null;var operacion=SceneManager.LoadSceneAsync(escena);while(operacion!=null&&!operacion.isDone)yield return null;
    }
    void Mostrar(Pantalla pantalla)
    {
        Actual=pantalla;if(lienzo==null)return;
        lienzo.enabled=true;lienzo.gameObject.SetActive(pantalla!=Pantalla.Jugando);
        paginaInicio.SetActive(pantalla==Pantalla.Inicio);paginaPausa.SetActive(pantalla==Pantalla.Pausa);paginaControles.SetActive(pantalla==Pantalla.Controles);paginaVictoria.SetActive(pantalla==Pantalla.Victoria);paginaDerrota.SetActive(pantalla==Pantalla.Derrota);paginaTransicion.SetActive(pantalla==Pantalla.Transicion);
        Time.timeScale=esInicio||pantalla==Pantalla.Jugando?1:0;
        if(pantalla!=Pantalla.Jugando){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;var panel=PanelActual();var boton=panel!=null?panel.GetComponentInChildren<Button>():null;if(EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(boton!=null?boton.gameObject:null);}
    }
    GameObject PanelActual()=>Actual==Pantalla.Inicio?paginaInicio:Actual==Pantalla.Pausa?paginaPausa:Actual==Pantalla.Victoria?paginaVictoria:Actual==Pantalla.Derrota?paginaDerrota:Actual==Pantalla.Controles?paginaControles:paginaTransicion;
    void Vincular()
    {
        foreach(var b in lienzo.GetComponentsInChildren<Button>(true))
        {
            b.onClick.RemoveAllListeners();
            switch(b.name)
            {
                case "Teleport":case "Replay":b.onClick.AddListener(Teletransportarse);break;
                case "StartControls":case "PauseControls":b.onClick.AddListener(AbrirControles);break;
                case "Back":b.onClick.AddListener(VolverDeControles);break;
                case "Resume":b.onClick.AddListener(Continuar);break;
                case "Retry":case "DefeatRetry":b.onClick.AddListener(Reintentar);break;
                case "PauseHome":case "VictoryHome":case "DefeatHome":b.onClick.AddListener(VolverAlInicio);break;
                case "Exit":b.onClick.AddListener(Salir);break;
            }
        }
    }
    void Salir()
    {
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
        #else
        Application.Quit();
        #endif
    }
    void OnDestroy(){if(Instancia==this){Instancia=null;Time.timeScale=1;}}
}
