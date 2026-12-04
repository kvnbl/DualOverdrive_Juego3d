using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlataformaFragil : MonoBehaviour
{
    [SerializeField, Min(0.1f)]
    private float avisoAntesDeCaer = 0.75f;
    [SerializeField, Min(1f)]
    private float tiempoReaparicion = 4f;
    private Rigidbody cuerpo;
    private Vector3 origen;
    private Quaternion rotacion;
    private Collider[] colisionadores;
    private bool activada;
    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        origen = transform.position;
        rotacion = transform.rotation;
        colisionadores = GetComponentsInChildren<Collider>();
    }

    private void OnCollisionEnter(Collision colision)
    {
        if (activada || colision.collider.GetComponentInParent<VidaRobot>() == null || colision.transform.position.y < transform.position.y + 0.3f)
            return;
        activada = true;
        StartCoroutine(Caer());
    }

    private IEnumerator Caer()
    {
        yield return new WaitForSeconds(avisoAntesDeCaer);
        foreach (var c in colisionadores)
            c.enabled = false;
        cuerpo.isKinematic = false;
        cuerpo.useGravity = true;
        yield return new WaitForSeconds(tiempoReaparicion);
        cuerpo.linearVelocity = Vector3.zero;
        cuerpo.angularVelocity = Vector3.zero;
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.position = origen;
        cuerpo.rotation = rotacion;
        foreach (var c in colisionadores)
            c.enabled = true;
        activada = false;
    }
}
