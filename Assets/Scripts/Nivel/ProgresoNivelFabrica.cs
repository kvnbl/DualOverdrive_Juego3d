using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// El estado sobrevive a una recarga por muerte, pero se reinicia al iniciar Play.
[DefaultExecutionOrder(-300)]
public class ProgresoNivelFabrica : MonoBehaviour
{
    [SerializeField] private MovimientoRobot robot, dron;
    [SerializeField] private Transform[] puntosControl = System.Array.Empty<Transform>();
    [SerializeField] private bool mostrarTextos;
    private static string escena;
    private static int checkpoint = -1;
    private static bool sableRecogido;
    private static bool puntoPropioActivo;
    private static Vector3 posicionPropia;
    private static string identificadorPropio;
    private static readonly HashSet<string> mecanismos = new HashSet<string>();
    private static readonly HashSet<string> salas = new HashSet<string>();
    private static readonly HashSet<string> curaciones = new HashSet<string>();
    private static readonly Dictionary<string,int> recuperaciones = new Dictionary<string,int>();
    private string mensaje;
    private float mensajeHasta;
    private GUIStyle estilo;
    private CinematicaVictoria victoria;
    private JefeSpiderTank jefe;
    private float buscarJefe;
    public int CheckpointActual => checkpoint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarSesion()
    {
        escena = null;
        checkpoint = -1;
        sableRecogido = false;
        puntoPropioActivo = false;
        identificadorPropio = null;
        mecanismos.Clear();
        salas.Clear();
        curaciones.Clear();
        recuperaciones.Clear();
    }

    private void Awake()
    {
        string actual = gameObject.scene.path;
        if (escena != actual) { ReiniciarSesion(); escena = actual; }
        victoria = FindFirstObjectByType<CinematicaVictoria>();
        BuscarPersonajes();
    }

    public static ProgresoNivelFabrica ObtenerParaEscena(Scene destino)
    {
        foreach (var gestor in FindObjectsByType<ProgresoNivelFabrica>(FindObjectsSortMode.None))
            if (gestor.gameObject.scene == destino) return gestor;
        var objeto = new GameObject("Progreso del nivel");
        SceneManager.MoveGameObjectToScene(objeto, destino);
        return objeto.AddComponent<ProgresoNivelFabrica>();
    }

    private void BuscarPersonajes()
    {
        if (robot != null && dron != null) return;
        foreach (var actor in FindObjectsByType<MovimientoRobot>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if (actor.gameObject.scene != gameObject.scene) continue;
            if (actor.PuedeVolar && dron == null) dron = actor;
            else if (!actor.PuedeVolar && robot == null) robot = actor;
        }
    }

    public bool TryGetPosicionCheckpoint(out Vector3 posicion)
    {
        if (puntoPropioActivo) { posicion = posicionPropia; return true; }
        if (puntosControl != null && checkpoint >= 0 && checkpoint < puntosControl.Length && puntosControl[checkpoint] != null)
        { posicion = puntosControl[checkpoint].position; return true; }
        posicion = default; return false;
    }

    private void Start()
    {
        BuscarPersonajes();
        if (TryGetPosicionCheckpoint(out Vector3 p))
        {
            Colocar(robot, p + Vector3.up * 1.08f);
            Colocar(dron, p + new Vector3(1.6f, 1.1f, -1.2f));
            if (sableRecogido && robot != null && robot.TryGetComponent(out SableRobot sable)) sable.Equipar();
            if (Camera.main != null && Camera.main.TryGetComponent(out CamaraRobot camara) && robot != null)
                camara.EstablecerObjetivo(robot.transform);
            MostrarMensaje("PUNTO DE CONTROL RESTAURADO");
        }
        else MostrarMensaje("ACCESO CERRADO - BUSCA LA ENTRADA ALTA CON EL DRON", 7f);
    }

    private static void Colocar(MovimientoRobot actor, Vector3 p)
    {
        if (actor == null) return;
        actor.transform.position = p;
        if (actor.TryGetComponent(out Rigidbody rb)) { rb.position = p; rb.linearVelocity = Vector3.zero; }
    }

    public bool MecanismoResuelto(string id) => mecanismos.Contains(id);
    public bool SalaSuperada(string id) => salas.Contains(id);
    public void RegistrarMecanismo(string id) => mecanismos.Add(id);
    public void RegistrarSala(string id) => salas.Add(id);

    public void GuardarCheckpoint(int indice)
    {
        if (indice <= checkpoint || indice < 0 || indice >= puntosControl.Length) return;
        checkpoint = indice;
        puntoPropioActivo = false;
        identificadorPropio = null;
        RestaurarEnCheckpoint();
    }

    public void GuardarCheckpointEn(Transform punto)
    {
        if (punto == null) return;
        string id = "";
        for (var t = punto; t != null; t = t.parent) id = t.GetSiblingIndex() + ":" + t.name + "/" + id;
        if (puntoPropioActivo && identificadorPropio == id) return;
        puntoPropioActivo = true;
        identificadorPropio = id;
        posicionPropia = punto.position;
        // La fase original se conserva: un prefab nuevo no completa el ascenso ni abre mecanismos.
        RestaurarEnCheckpoint();
    }

    private void RestaurarEnCheckpoint()
    {
        BuscarPersonajes();
        sableRecogido = robot != null && robot.TryGetComponent(out SableRobot sable) && sable.Poseido;
        MostrarMensaje("PUNTO DE CONTROL - ENERGIA RESTAURADA");
    }
    public bool ConsumirCuracion(string id)=>curaciones.Add(gameObject.scene.path+"/"+id);
    public int RecuperacionesRestantes(string id,int limite)
    {
        recuperaciones.TryGetValue(gameObject.scene.path+"/"+id,out int usadas);
        return Mathf.Max(0,limite-usadas);
    }
    public bool ConsumirRecuperacion(string id,int limite)
    {
        if(RecuperacionesRestantes(id,limite)<=0)return false;
        string clave=gameObject.scene.path+"/"+id;
        recuperaciones.TryGetValue(clave,out int usadas);recuperaciones[clave]=usadas+1;return true;
    }
    public void RecuperarPersonajes(Vector3 punto)
    {
        var control=FindFirstObjectByType<ControlPersonajes>();
        if(control!=null){control.RecuperarEnCheckpoint(punto);return;}
        BuscarPersonajes();
        foreach(var actor in new[]{robot,dron})if(actor!=null&&actor.TryGetComponent<VidaRobot>(out var vida))vida.RestaurarVida();
    }

    public void MostrarMensaje(string texto, float segundos = 3.5f)
    {
        mensaje = texto;
        mensajeHasta = Time.time + segundos;
    }

    private bool CompaneroCaido => (robot != null && robot.TryGetComponent(out VidaRobot vr) && !vr.EstaVivo()) ||
        (dron != null && dron.TryGetComponent(out VidaRobot vd) && !vd.EstaVivo());

    public static void ReiniciarProgreso()=>ReiniciarSesion();

    private void OnGUI()
    {
        if (!mostrarTextos) return;
        if (victoria != null && (victoria.EnCurso || victoria.Completada)) return;
        if (Time.time >= buscarJefe && jefe == null)
        {
            jefe = FindFirstObjectByType<JefeSpiderTank>();
            buscarJefe = Time.time + 1f;
        }
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            estilo.normal.textColor = new Color(0.72f, 0.95f, 1f);
        }
        string objetivo = !MecanismoResuelto("entrada") ? "DRON: corta la corriente de la entrada" :
            !SalaSuperada("principal") ? "ROBOT: despeja la sala de procesamiento" :
            !MecanismoResuelto("puente") ? "DRON: activa el puente desde la pasarela alta" :
            !MecanismoResuelto("montacargas") ? "AVANZA POR LAS PRENSAS HASTA MANTENIMIENTO" : "SUBE CON EL ROBOT Y LLEGA AL SPIDER TANK";
        if (jefe != null && jefe.Activo) objetivo = jefe.Derrotado ? "RECOGE EL NUCLEO DEL JEFE" : "SPIDER TANK";
        if (Time.time < mensajeHasta) objetivo = mensaje;
        if (CompaneroCaido) objetivo = "COMPANERO FUERA DE SERVICIO - ESC: PAUSA / REINTENTAR";
        GUI.Label(new Rect((Screen.width - 760) * 0.5f, 20, 760, 32), objetivo, estilo);
        if (jefe == null || !jefe.Activo || jefe.Derrotado) return;
        Rect barra = new Rect((Screen.width - 420) * 0.5f, Screen.height - 72, 420, 16);
        GUI.Box(barra, GUIContent.none);
        Color anterior = GUI.color;
        GUI.color = new Color(1f, 0.35f, 0.08f);
        GUI.DrawTexture(new Rect(barra.x + 2, barra.y + 2, (barra.width - 4) * jefe.PorcentajeVida, barra.height - 4), Texture2D.whiteTexture);
        GUI.color = anterior;
    }
}

