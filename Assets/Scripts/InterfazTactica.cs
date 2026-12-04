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
        if (energiaVuelo != null && dron.movimiento != null)
            energiaVuelo.fillAmount = dron.movimiento.EnergiaVuelo;
        if (estadoDron != null && combateDron != null)
            estadoDron.text = dron.movimiento != null && dron.movimiento.EstaControlado() ? "ENERGÍA DE VUELO" : combateDron.TiempoRecargaApoyo > 0 ? "APOYO  " + combateDron.TiempoRecargaApoyo.ToString("0.0") + " s" : combateDron.ApoyoAutomatico ? "APOYO AUTOMATICO" : "Q  APOYO LISTO";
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
            p.titulo.text = nombre + (seleccionado ? "  •" : "");
            p.titulo.color = seleccionado ? p.color : new Color(0.7f, 0.75f, 0.8f);
        }

        if (p.valor != null)
            p.valor.text = actual + " / " + maximo;
    }
}
