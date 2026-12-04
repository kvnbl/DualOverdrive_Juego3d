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
        if (partidaTerminada)
        {
            return;
        }

        bool robotVivo = vidaRobot.EstaVivo();
        bool dronVivo = vidaDron.EstaVivo();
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

        if (robotSeleccionado && robotVivo && dronVivo && accionApoyo.WasPressedThisFrame() && combateDron != null)
            combateDron.IntentarApoyo();
        if (accionCambiar.WasPressedThisFrame() && robotVivo && dronVivo)
        {
            SeleccionarPersonaje(!robotSeleccionado);
        }
    }

    private void LateUpdate()
    {
        indicadorRobot.transform.rotation = camara.transform.rotation;
        indicadorDron.transform.rotation = camara.transform.rotation;
    }

    private void SeleccionarPersonaje(bool seleccionarRobot)
    {
        if (combateDron != null)
            combateDron.CancelarApoyo();
        robotSeleccionado = seleccionarRobot;
        robot.EstablecerControl(robotSeleccionado);
        indicadorRobot.SetActive(robotSeleccionado);
        indicadorDron.SetActive(!robotSeleccionado);
        dron.EstablecerControl(!robotSeleccionado);
        IgnorarColisionCompaneros();
        camara.EstablecerObjetivo(ObtenerPersonajeActual());
    }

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
            panelDerrota.SetActive(true);
        }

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

    public void Reintentar()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
