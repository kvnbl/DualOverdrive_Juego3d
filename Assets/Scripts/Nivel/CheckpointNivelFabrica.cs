using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class CheckpointNivelFabrica : MonoBehaviour
{
    [SerializeField] private ProgresoNivelFabrica progreso;
    [SerializeField] private int indice;
    [SerializeField, Tooltip("Guarda la posicion de este prefab sin agregarlo a la lista del nivel.")]
    private bool usarPosicionPropia;
    [SerializeField] private Transform reaparicion;
    [SerializeField,Min(0),Tooltip("Veces que este checkpoint puede recuperar a un companero caido por partida. Visitarlo con ambos vivos no gasta usos.")]
    private int maximoRecuperaciones=2;
    public int RecuperacionesRestantes=>progreso!=null?progreso.RecuperacionesRestantes(ObtenerId(),maximoRecuperaciones):Mathf.Max(0,maximoRecuperaciones);
    private string ObtenerId(){string id="";for(var t=transform;t!=null;t=t.parent)id=t.GetSiblingIndex()+"/"+id;return id;}
    private MovimientoRobot visitante;
    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
        if (progreso == null) progreso = ProgresoNivelFabrica.ObtenerParaEscena(gameObject.scene);
    }
    private void OnTriggerEnter(Collider otro) => Guardar(otro);
    private void OnTriggerStay(Collider otro) => Guardar(otro);
    private void Guardar(Collider otro)
    {
        var personaje = otro.GetComponentInParent<MovimientoRobot>();
        // Explorar con el dron no traslada al robot al otro lado de un puzzle.
        if (personaje == null || !personaje.EstaControlado() || visitante==personaje) return;
        var control=FindFirstObjectByType<ControlPersonajes>();
        if(personaje.PuedeVolar && (control==null||control.Robot.GetComponent<VidaRobot>().EstaVivo()))return;
        visitante=personaje;
        if (progreso == null) progreso = ProgresoNivelFabrica.ObtenerParaEscena(gameObject.scene);
        if (usarPosicionPropia) progreso.GuardarCheckpointEn(reaparicion != null ? reaparicion : transform);
        else progreso.GuardarCheckpoint(indice);
        if(control==null||control.RobotAtrapado)return;
        string id=ObtenerId();
        bool curar=progreso.ConsumirCuracion(id);
        bool reanimar=(!control.Robot.GetComponent<VidaRobot>().EstaVivo()||!control.Dron.GetComponent<VidaRobot>().EstaVivo())&&progreso.ConsumirRecuperacion(id,maximoRecuperaciones);
        control.RecuperarEnCheckpoint(reaparicion!=null?reaparicion.position:transform.position,curar,reanimar);
        if(curar||reanimar)AudioManager.Reproducir(SonidoJuego.Checkpoint,transform.position);
    }
    private void OnTriggerExit(Collider otro) { if(otro.GetComponentInParent<MovimientoRobot>()==visitante)visitante=null; }
}
