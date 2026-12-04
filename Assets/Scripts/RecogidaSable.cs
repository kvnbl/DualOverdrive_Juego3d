using UnityEngine;

[RequireComponent(typeof(Collider))]
public class RecogidaSable : MonoBehaviour
{
    [SerializeField]
    private Transform visual;
    [SerializeField]
    private AudioClip sonido;
    private Vector3 posicionVisual;
    private bool recogido;
    private void Start()
    {
        if (visual != null)
            posicionVisual = visual.localPosition;
    }

    private void Update()
    {
        if (visual == null)
            return;
        visual.localPosition = posicionVisual + Vector3.up * (Mathf.Sin(Time.time * 2f) * 0.1f);
        visual.Rotate(Vector3.up, 55f * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter(Collider otro) => IntentarRecoger(otro);
    private void OnTriggerStay(Collider otro) => IntentarRecoger(otro);
    private void IntentarRecoger(Collider otro)
    {
        if (recogido)
            return;
        SableRobot sable = otro.GetComponentInParent<SableRobot>();
        MovimientoRobot movimiento = otro.GetComponentInParent<MovimientoRobot>();
        if (sable == null || movimiento == null || !movimiento.EstaControlado() || !sable.Equipar())
            return;
        recogido = true;
        if (AudioManager.Existe)
            AudioManager.Reproducir(SonidoJuego.RecogerEspada, transform.position);
        else if (sonido != null)
            AudioSource.PlayClipAtPoint(sonido, transform.position, 0.7f);
        Destroy(gameObject);
    }
}
