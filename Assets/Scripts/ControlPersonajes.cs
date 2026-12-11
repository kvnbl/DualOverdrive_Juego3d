using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class ControlPersonajes : MonoBehaviour
{
    [FormerlySerializedAs("pesado")]
    [SerializeField]
    private MovimientoRobot robot;
    [FormerlySerializedAs("ligero")]
    [SerializeField]
    private MovimientoRobot dron;
    [SerializeField]
    private CamaraRobot camara;
    [SerializeField]
    private GameObject panelDerrota;
    [FormerlySerializedAs("indicadorPesado")]
    [SerializeField]
    private GameObject indicadorRobot;
    [FormerlySerializedAs("indicadorLigero")]
    [SerializeField]
    private GameObject indicadorDron;
    private VidaRobot vidaRobot;
    private VidaRobot vidaDron;
    private InputAction accionCambiar;
    private InputAction accionApoyo;
    private CombateDron combateDron;
    private bool robotSeleccionado = true;
    private bool partidaTerminada;
    public MovimientoRobot Robot => robot;
    public MovimientoRobot Dron => dron;
    public bool RobotAtrapado { get; private set; }
    public bool PartidaTerminada=>partidaTerminada;
    public bool BloqueoCambio { get; set; }
    [SerializeField]
    private float alturaMinima = -12f;
    private void Awake()
    {
        Time.timeScale = 1f;
        accionCambiar = InputSystem.actions.FindAction("Player/CambiarPersonaje", throwIfNotFound: true);
        accionApoyo = InputSystem.actions.FindAction("Player/ApoyoDron", true);
        combateDron = dron.GetComponent<CombateDron>();
        if (combateDron != null)
            combateDron.ConfigurarApoyo(robot);
        vidaRobot = robot.GetComponent<VidaRobot>();
        vidaDron = dron.GetComponent<VidaRobot>();
    }

    private void Start()
    {
        if (panelDerrota != null)
        {
            panelDerrota.SetActive(false);
        }

        robot.EstablecerCompanero(dron.transform);
        dron.EstablecerCompanero(robot.transform);
        SeleccionarPersonaje(true);
    }

    private void Update()
    {
        if (partidaTerminada || MenuJuego.BloqueaEntrada)
        {
            return;
        }

        bool robotVivo = vidaRobot.EstaVivo();
        bool dronVivo = vidaDron.EstaVivo();
        if(RobotAtrapado && (!robotVivo || !dronVivo)) EstablecerRobotAtrapado(false);
        if (!robotVivo && !dronVivo)
        {
            MostrarDerrota();
            return;
        }

        if (robotSeleccionado && !robotVivo)
        {
            SeleccionarPersonaje(false);
        }
        else if (!robotSeleccionado && !dronVivo)
        {
            SeleccionarPersonaje(true);
        }

        // Reiniciar tambien si cae fuera del volumen de muerte.
        if (ObtenerPersonajeActual().position.y < alturaMinima)
        {
            Reintentar();
            return;
        }

        if (GetComponent<CombateCooperativo>()==null && robotSeleccionado && robotVivo && dronVivo && accionApoyo.WasPressedThisFrame() && combateDron != null)
            combateDron.IntentarApoyo();
        if (accionCambiar.WasPressedThisFrame() && robotVivo && dronVivo && !RobotAtrapado && !BloqueoCambio)
        {
            SeleccionarPersonaje(!robotSeleccionado);
        }
    }

    private void LateUpdate()
    {
        ActualizarIndicador(indicadorRobot,robot);
        ActualizarIndicador(indicadorDron,dron);
    }
    private void ActualizarIndicador(GameObject indicador,MovimientoRobot actor)
    {
        if(indicador==null||actor==null)return;
        bool visible=!partidaTerminada&&actor.gameObject.activeInHierarchy&&actor.EstaControlado()&&actor.GetComponent<VidaRobot>().EstaVivo();
        indicador.SetActive(visible);if(!visible)return;
        if(actor.TryGetComponent<Collider>(out var c))indicador.transform.position=new Vector3(c.bounds.center.x,c.bounds.max.y+.65f,c.bounds.center.z);
        if(camara!=null)indicador.transform.rotation=camara.transform.rotation;
    }
    public bool EstablecerRobotAtrapado(bool estado)
    {
        if(estado && (partidaTerminada||!vidaRobot.EstaVivo()||!vidaDron.EstaVivo()))return false;
        RobotAtrapado=estado;robot.EstablecerInmovilizado(estado);vidaRobot.Protegido=estado;
        if(estado)SeleccionarPersonaje(false);
        return true;
    }
    public void RecuperarEnCheckpoint(Vector3 suelo,bool curarVivos=true,bool reanimarCaidos=true)
    {
        if(RobotAtrapado)return;
        Recuperar(robot,suelo+new Vector3(1.6f,1.08f,0),curarVivos,reanimarCaidos);
        Recuperar(dron,suelo+new Vector3(-1.6f,1.3f,0),curarVivos,reanimarCaidos);
        IgnorarColisionCompaneros();
    }
    private static void Recuperar(MovimientoRobot actor,Vector3 posicion,bool curarVivos,bool reanimarCaidos)
    {
        if(actor==null||!actor.TryGetComponent<VidaRobot>(out var vida))return;
        if(vida.EstaVivo()){if(curarVivos)vida.RestaurarVida();return;}
        if(!reanimarCaidos)return;
        actor.PrepararReaparicion(posicion);vida.Reanimar();actor.EstablecerControl(false);EfectoTeletransporte.Emitir(actor.transform);
    }

    private void SeleccionarPersonaje(bool seleccionarRobot)
    {
        if(!seleccionarRobot)robot.TerminarComboAereo();
        if (combateDron != null)
            combateDron.CancelarApoyo();
        robotSeleccionado = seleccionarRobot;
        robot.EstablecerControl(robotSeleccionado);
        if(indicadorRobot!=null)indicadorRobot.SetActive(robotSeleccionado);
        if(indicadorDron!=null)indicadorDron.SetActive(!robotSeleccionado);
        dron.EstablecerControl(!robotSeleccionado);
        IgnorarColisionCompaneros();
        if(camara!=null)camara.EstablecerObjetivo(ObtenerPersonajeActual());
    }
    public void SeleccionarRobot(bool estado){if(!RobotAtrapado&&!partidaTerminada)SeleccionarPersonaje(estado);}

    public void IgnorarColisionCompaneros()
    {
        if (robot == null || dron == null)
            return;
        foreach (var a in robot.GetComponentsInChildren<Collider>(true))
            foreach (var b in dron.GetComponentsInChildren<Collider>(true))
                if (a.enabled && b.enabled && a.gameObject.activeInHierarchy && b.gameObject.activeInHierarchy)
                    Physics.IgnoreCollision(a, b, true);
    }

    public Transform ObtenerPersonajeActual()
    {
        if (robotSeleccionado)
        {
            return robot.transform;
        }

        return dron.transform;
    }

    private void MostrarDerrota()
    {
        partidaTerminada = true;
        robot.EstablecerControl(false);
        dron.EstablecerControl(false);
        if (panelDerrota != null)
        {
            panelDerrota.SetActive(MenuJuego.Instancia==null);
        }
        MenuJuego.Instancia?.MostrarDerrota();

        Time.timeScale = 0f;
    }

    public void SuspenderPartida()
    {
        partidaTerminada = true;
        robot.EstablecerControl(false);
        dron.EstablecerControl(false);
        if (combateDron != null)
            combateDron.CancelarApoyo();
        if (indicadorRobot != null)
            indicadorRobot.SetActive(false);
        if (indicadorDron != null)
            indicadorDron.SetActive(false);
    }
    public void OcultarIndicadores(){if(indicadorRobot!=null)indicadorRobot.SetActive(false);if(indicadorDron!=null)indicadorDron.SetActive(false);}

    public void Reintentar()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
