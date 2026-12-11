using UnityEngine;

public class ProyectilDron : MonoBehaviour
{
    private Vector3 direccion;
    private float velocidad;
    private float distanciaRestante;
    private float danio;
    private LayerMask capas;
    private EfectoBala efecto;
    private MovimientoRobot emisor;
    private float radio=.12f,radioExplosion;
    private GameObject explosion;
    private float escalaExplosion=1.1f;
    public void ConfigurarCarga(float alcance,GameObject fx,float escala=1.1f,float tamano=2.5f,Color? exterior=null,Color? interior=null)
    {
        radio=.35f*(tamano/2.5f);radioExplosion=alcance;explosion=fx;escalaExplosion=escala;transform.localScale=Vector3.one*tamano;
        efecto?.ConfigurarColores(exterior??new Color(.65f,.18f,1),interior??new Color(1,.9f,.35f));
    }
    public void Preparar(GameObject modelo, Vector3 rumbo, float rapidez, float alcance, float cantidadDanio, LayerMask mascara, MovimientoRobot origenDron = null)
    {
        direccion = rumbo.normalized;
        velocidad = Mathf.Max(1f, rapidez);
        distanciaRestante = Mathf.Max(0.1f, alcance);
        danio = cantidadDanio;
        capas = mascara;
        emisor = origenDron;
        transform.rotation = Quaternion.LookRotation(direccion);
        gameObject.layer = 2;
        if (modelo != null)
        {
            var visual = Instantiate(modelo, transform);
            visual.transform.localPosition = Vector3.zero;
            efecto = visual.GetComponent<EfectoBala>();
            foreach (var collider in visual.GetComponentsInChildren<Collider>())
                collider.enabled = false;
        }

        Destroy(gameObject, distanciaRestante / velocidad + 1f);
    }

    private void Update()
    {
        if(Time.timeScale<=0||MenuJuego.BloqueaEntrada)return;
        Avanzar(velocidad*Time.deltaTime);
    }
    private void Avanzar(float distancia)
    {
        float paso = Mathf.Min(distanciaRestante, distancia);
        // Comprobar el trayecto antes de mover la bala.
        if (Physics.SphereCast(transform.position,radio, direccion, out RaycastHit impacto, paso, capas, QueryTriggerInteraction.Ignore))
        {
            var mecanismo = impacto.collider.GetComponentInParent<MecanismoDron>();
            if (mecanismo != null) mecanismo.RecibirImpacto(emisor, 1);
            var nucleo=impacto.collider.GetComponentInParent<NucleoJaula>();
            if(nucleo!=null)nucleo.RecibirImpacto(emisor,danio);
            var enemigo = impacto.collider.GetComponentInParent<VidaEnemigo>();
            if(radioExplosion>0)
            {
                DanioCombate.Area(impacto.point+impacto.normal*.08f,radioExplosion,danio,direccion,false,0,0,false);
                if(explosion!=null){var fx=Instantiate(explosion,impacto.point,Quaternion.identity);fx.transform.localScale*=escalaExplosion;Destroy(fx,4);}
            }
            else if (enemigo != null)DanioCombate.Golpear(enemigo,danio,direccion,false,false,false);
            AudioManager.Reproducir(SonidoJuego.Impacto, impacto.point, 0.5f);
            if (efecto != null) efecto.Impactar(impacto.point, impacto.normal);
            Destroy(gameObject);
            return;
        }

        transform.position += direccion * paso;
        distanciaRestante -= paso;
        if (distanciaRestante <= 0f)
        {
            if (efecto != null) efecto.SoltarEstela();
            Destroy(gameObject);
        }
    }
}
