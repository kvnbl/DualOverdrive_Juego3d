using System.Collections.Generic;
using UnityEngine;

public class MisilAreaJefe : MonoBehaviour
{
    private Vector3 origen, destino, anterior;
    private float tiempo, duracion, radio;
    private bool terminado;
    private int danio = 2;
    private GameObject aviso;
    [SerializeField,Min(.1f)] private float escalaExplosion=2.5f;
    public static void Lanzar(Vector3 desde, Vector3 hacia, float alcanceExplosion, float segundos = 0.95f, int dano = 2)
    {
        var g = new GameObject("MisilAreaJefe");
        g.transform.position = desde;
        var m = g.AddComponent<MisilAreaJefe>();
        m.origen = m.anterior = desde;
        m.destino = hacia;
        m.radio = alcanceExplosion;
        m.duracion = segundos;
        m.danio = Mathf.Max(1, dano);
        m.aviso=AvisoAtaque.Circulo(hacia,alcanceExplosion,segundos).gameObject;
        var prefab = Resources.Load<GameObject>("Robot/MisilJefeVisual");
        if (prefab != null)
            Instantiate(prefab, g.transform);
        else
        {
            var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(cuerpo.GetComponent<Collider>());
            cuerpo.transform.SetParent(g.transform, false);
            cuerpo.transform.localScale = new Vector3(0.3f, 0.5f, 0.3f);
            cuerpo.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var mat = Resources.Load<Material>("Robot/ProyectilSimple");
            if (mat != null)
                cuerpo.GetComponent<Renderer>().sharedMaterial = mat;
        }

        AudioManager.Reproducir(SonidoJuego.MisilJefe, desde);
    }

    private void Update()
    {
        if (terminado)
            return;
        tiempo += Time.deltaTime;
        float t = Mathf.Clamp01(tiempo / duracion);
        Vector3 p = Vector3.Lerp(origen, destino, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 5f);
        Vector3 paso = p - anterior;
        if (paso.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(paso);
            if (Physics.Raycast(anterior, paso.normalized, out RaycastHit hit, paso.magnitude, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
            {
                Impactar(hit.point);
                return;
            }
        }

        transform.position = p;
        anterior = p;
        if (t >= 1)
            Impactar(destino);
    }

    private void Impactar(Vector3 posicion)
    {
        if (terminado)
            return;
        terminado = true;
        if(aviso!=null) Destroy(aviso);
        var explosion=Resources.Load<GameObject>("Robot/ExplosionMisil");
        if(explosion!=null) { var fx=Instantiate(explosion,posicion,Quaternion.identity); fx.transform.localScale*=escalaExplosion*Mathf.Max(.9f,radio/3); Destroy(fx,4f); }
        AudioManager.Reproducir(SonidoJuego.Explosion, posicion);
        var golpeados = new HashSet<VidaRobot>();
        foreach (var col in Physics.OverlapSphere(posicion, radio, 1 << 3, QueryTriggerInteraction.Ignore))
        {
            var vida = col.GetComponentInParent<VidaRobot>();
            var mover = col.GetComponentInParent<MovimientoRobot>();
            if (vida == null || mover == null || !mover.EstaControlado() || !golpeados.Add(vida) || mover.transform.position.y - posicion.y > 2f)
                continue;
            Vector3 fin = col.bounds.center;
            if (!Physics.Linecast(posicion + Vector3.up * 0.2f, fin, CapasJuego.Escenario, QueryTriggerInteraction.Ignore))
                vida.RecibirDanio(danio);
        }

        Destroy(gameObject);
    }
    private void OnDestroy() { if(aviso!=null) Destroy(aviso); }
}
