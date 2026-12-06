using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-200)]
public class EstadoFabrica : MonoBehaviour
{
    [SerializeField]
    private MovimientoRobot robot, dron;
    [SerializeField]
    private Transform[] puntosControl;
    [SerializeField]
    private SalaCombateFabrica sala;
    [SerializeField]
    private JefeSpiderTank jefe;
    private static string escenaSesion;
    private static int checkpoint = -1;
    private static bool salaSuperada, sableRecogido;
    private float tiempoMensaje;
    private string mensaje;
    private GUIStyle titulo;
    public bool SalaSuperada => salaSuperada;
    public bool VictoriaEnCurso { get; private set; }

    public bool VictoriaCompletada { get; private set; }

    public void PrepararVictoria() => VictoriaEnCurso = true;
    public void CompletarVictoria()
    {
        VictoriaEnCurso = false;
        VictoriaCompletada = true;
    }

    public void CompletarSala()
    {
        salaSuperada = true;
        MostrarMensaje("HANGAR DESBLOQUEADO");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarSesion()
    {
        escenaSesion = null;
        checkpoint = -1;
        salaSuperada = sableRecogido = false;
    }
    public static void ReiniciarProgreso()=>ReiniciarSesion();

    private void Awake()
    {
        string actual = SceneManager.GetActiveScene().path;
        if (escenaSesion != actual)
        {
            ReiniciarSesion();
            escenaSesion = actual;
        }
    }

    private void Start()
    {
        if (checkpoint < 0 || checkpoint >= puntosControl.Length)
            return;
        Vector3 p = puntosControl[checkpoint].position;
        Colocar(robot, p + Vector3.up * 1.05f);
        Colocar(dron, p + new Vector3(1.7f, 1.6f, -0.5f));
        if (sableRecogido && robot.TryGetComponent(out SableRobot sable))
            sable.Equipar();
        if (Camera.main != null && Camera.main.TryGetComponent(out CamaraRobot camara))
            camara.EstablecerObjetivo(robot.transform);
        MostrarMensaje("PUNTO DE CONTROL");
    }

    private static void Colocar(MovimientoRobot actor, Vector3 p)
    {
        if (actor == null)
            return;
        actor.transform.position = p;
        if (actor.TryGetComponent(out Rigidbody rb))
        {
            rb.position = p;
            rb.linearVelocity = Vector3.zero;
        }
    }

    public void GuardarCheckpoint(int indice)
    {
        if (indice <= checkpoint)
            return;
        checkpoint = indice;
        sableRecogido = robot != null && robot.TryGetComponent(out SableRobot sable) && sable.Equipado;
        if (robot != null && robot.TryGetComponent(out VidaRobot vida))
            vida.RestaurarVida();
        if (dron != null && dron.TryGetComponent(out VidaRobot vidaDron))
            vidaDron.RestaurarVida();
        MostrarMensaje("ENERGIA RESTAURADA");
    }

    public void MostrarMensaje(string valor)
    {
        mensaje = valor;
        tiempoMensaje = Time.time + 2.5f;
    }

    private void OnGUI()
    {
        if(MenuJuego.Instancia!=null||InterfazTactica.Activa!=null)return;
        if (VictoriaEnCurso || VictoriaCompletada)
            return;
        if (titulo == null)
        {
            titulo = new GUIStyle(GUI.skin.label)
            {fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter};
            titulo.normal.textColor = new Color(0.7f, 0.95f, 1);
        }

        string estado = sala != null && sala.EnCurso ? "OLEADA " + sala.OleadaActual + "/" + sala.TotalOleadas + "   -   " + sala.EnemigosVivos + " ENEMIGOS" : "";
        if (jefe != null && jefe.Derrotado)
            estado = "RECOGE EL NUCLEO DEL JEFE";
        if (Time.time < tiempoMensaje)
            estado = mensaje;
        if (!string.IsNullOrEmpty(estado))
            GUI.Label(new Rect((Screen.width - 600) * 0.5f, 20, 600, 30), estado, titulo);
        if (jefe == null || !jefe.Activo || jefe.Derrotado)
            return;
        Rect barra = new Rect((Screen.width - 420) * 0.5f, Screen.height - 88, 420, 17);
        GUI.Box(barra, GUIContent.none);
        Color anterior = GUI.color;
        GUI.color = new Color(1, 0.3f, 0.12f);
        GUI.DrawTexture(new Rect(barra.x + 2, barra.y + 2, (barra.width - 4) * jefe.PorcentajeVida, barra.height - 4), Texture2D.whiteTexture);
        GUI.color = anterior;
        GUI.Label(new Rect(barra.x, barra.y - 26, barra.width, 24), "AT6 TARANTULA", titulo);
    }
}
