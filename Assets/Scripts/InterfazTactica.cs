using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InterfazTactica : MonoBehaviour
{
    [Serializable]
    public class PanelVida
    {
        public VidaRobot vida;
        public MovimientoRobot movimiento;
        public Image relleno, retraso, marco;
        public TMP_Text titulo, valor;
        public Color color = new Color(1, 0.6f, 0.15f);
        [NonSerialized]
        public float cantidad = 1;
        [NonSerialized]
        public float anterior = 1, espera;
    }

    public PanelVida robot = new PanelVida(), dron = new PanelVida();
    public Image energiaVuelo;
    public TMP_Text estadoDron;
    public CombateDron combateDron;
    public RectTransform mira;
    public GameObject panelJefe;
    public Image vidaJefe;
    public TMP_Text avisoCaptura;
    public TMP_Text estadoCombate;
    public Image energiaConjunta,cargaAtaque;
    public Image resistenciaJefe;public TMP_Text estadoResistencia;
    public TMP_Text estadoAsistencia;public Image progresoAsistencia;
    private JefeSpiderTank jefe;
    private ControlPersonajes control;
    private float buscarJefe;
    public static InterfazTactica Activa { get; private set; }

    private void OnEnable() => Activa = this;
    private void OnDisable()
    {
        if (Activa == this)
            Activa = null;
    }

    private void Update()
    {
        Actualizar(robot, "ROBOT");
        Actualizar(dron, "DRON");
        var coop=CombateCooperativo.Activa;
        if(coop!=null)
        {
            if(energiaConjunta!=null)energiaConjunta.fillAmount=coop.EnergiaConjunta;
            if(estadoAsistencia!=null){estadoAsistencia.text=coop.EstadoAsistenciaManual;estadoAsistencia.color=coop.AsistenciaManualLista?new Color(.35f,1,.8f):Color.white;}
            if(progresoAsistencia!=null){progresoAsistencia.fillAmount=coop.PreparandoAsistencia&&coop.AsistenciaManualLista?coop.CargaAsistencia:coop.DisponibilidadAsistenciaManual;progresoAsistencia.color=coop.AsistenciaManualLista?Color.cyan:new Color(.3f,.4f,.5f);}
            if(cargaAtaque!=null){cargaAtaque.transform.parent.gameObject.SetActive(coop.Cargando);cargaAtaque.fillAmount=coop.Carga;}
            if(estadoCombate!=null){var s=robot.movimiento!=null?robot.movimiento.GetComponent<SableRobot>():null;estadoCombate.text=(s!=null&&s.Equipado?"ESPADA":"PUNOS")+"  F: CAMBIAR\n"+(coop.GolpesCombo>1?coop.GolpesCombo+" GOLPES  |  ":"")+(coop.EnergiaConjunta>=.999f?"X: COOPERATIVO LISTO":"COOPERATIVO "+Mathf.RoundToInt(coop.EnergiaConjunta*100)+"%");}
        }
        if(control==null)control=FindFirstObjectByType<ControlPersonajes>();
        if(jefe==null&&Time.unscaledTime>=buscarJefe){buscarJefe=Time.unscaledTime+.5f;jefe=FindFirstObjectByType<JefeSpiderTank>();}
        if(panelJefe!=null)panelJefe.SetActive(jefe!=null&&jefe.Activo&&!jefe.Derrotado);
        if(vidaJefe!=null&&jefe!=null)vidaJefe.fillAmount=jefe.PorcentajeVida;
        if(jefe!=null&&jefe.TryGetComponent<ResistenciaJefe>(out var resistencia)){if(resistenciaJefe!=null)resistenciaJefe.fillAmount=resistencia.Porcentaje;if(estadoResistencia!=null)estadoResistencia.text=resistencia.Desprotegido?"VULNERABLE  "+resistencia.GolpesRestantes:"RESISTENCIA";}
        if(mira!=null){mira.gameObject.SetActive(Time.timeScale>0&&control!=null&&control.ObtenerPersonajeActual().gameObject.activeInHierarchy);}
        if(avisoCaptura!=null)avisoCaptura.gameObject.SetActive(control!=null&&control.RobotAtrapado);
        if (energiaVuelo != null && dron.movimiento != null)
            energiaVuelo.fillAmount = dron.movimiento.EnergiaVuelo;
        if(estadoDron!=null)estadoDron.text=dron.vida!=null&&!dron.vida.EstaVivo()?"DRON CAIDO":dron.movimiento!=null&&dron.movimiento.EstaControlado()?"VUELO":"DRON ACTIVO";
        if(dron.movimiento!=null&&dron.movimiento.EstaControlado()&&dron.movimiento.TryGetComponent<EscudoDron>(out var escudo)&&estadoCombate!=null)estadoCombate.text="ESCUDO "+Mathf.RoundToInt(escudo.Energia*100)+"%\n"+(coop!=null&&coop.EnergiaConjunta>=.999f?"X: COOPERATIVO LISTO":"CLIC: DISPARO  |  MANTENER: CARGA");
    }

    private void Actualizar(PanelVida p, string nombre)
    {
        if (p.vida == null)
            return;
        int actual = p.vida.ObtenerVidaActual(), maximo = Mathf.Max(1, p.vida.ObtenerVidaMaxima());
        float fraccion = (float)actual / maximo;
        if (fraccion < p.anterior)
            p.espera = Time.unscaledTime + 0.45f;
        if (fraccion > p.cantidad)
            p.cantidad = fraccion;
        if (Time.unscaledTime >= p.espera)
            p.cantidad = Mathf.MoveTowards(p.cantidad, fraccion, Time.unscaledDeltaTime * 0.65f);
        p.anterior = fraccion;
        bool seleccionado = p.movimiento != null && p.movimiento.EstaControlado() && p.vida.EstaVivo();
        if (p.relleno != null)
        {
            p.relleno.fillAmount = fraccion;
            p.relleno.color = fraccion <= 0.3f ? new Color(1, 0.25f, 0.18f) : p.color;
        }

        if (p.retraso != null)
            p.retraso.fillAmount = p.cantidad;
        if (p.marco != null)
            p.marco.color = seleccionado ? Color.white : new Color(0.7f, 0.75f, 0.8f);
        if (p.titulo != null)
        {
            p.titulo.text = nombre;
            p.titulo.color = seleccionado ? p.color : new Color(0.7f, 0.75f, 0.8f);
        }

        if (p.valor != null)
            p.valor.text = actual + " / " + maximo;
    }
}
