using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Rigidbody))]
public class PlataformaMovil : MonoBehaviour
{
    [SerializeField]
    private Vector3 recorrido = new Vector3(3, 0, 0);
    [SerializeField, Min(0.5f)]
    private float periodo = 4f;
    [SerializeField]
    private float desfase;
    private Rigidbody cuerpo;
    private Vector3 origen, anterior;
    private readonly HashSet<Rigidbody> pasajeros = new HashSet<Rigidbody>();
    private void Awake()
    {
        cuerpo = GetComponent<Rigidbody>();
        cuerpo.isKinematic = true;
        cuerpo.useGravity = false;
        cuerpo.interpolation = RigidbodyInterpolation.Interpolate;
        cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        origen = anterior = cuerpo.position;
    }

    private void FixedUpdate()
    {
        Vector3 destino = origen + recorrido * Mathf.Sin((Time.time + desfase) * Mathf.PI * 2f / periodo);
        Vector3 delta = destino - anterior;
        foreach (var pasajero in pasajeros)
            if (pasajero != null && !pasajero.isKinematic && pasajero.gameObject.activeInHierarchy && pasajero.position.y > cuerpo.position.y && pasajero.linearVelocity.y < 0.8f)
                pasajero.position += delta;
        cuerpo.MovePosition(destino);
        anterior = destino;
    }

    private void OnCollisionStay(Collision colision)
    {
        if (colision.rigidbody == null || colision.collider.GetComponentInParent<VidaRobot>() == null)
            return;
        bool encima = false;
        foreach (var contacto in colision.contacts)
            if (contacto.point.y > transform.position.y - 0.15f)
            {
                encima = true;
                break;
            }

        if (encima)
            pasajeros.Add(colision.rigidbody);
        else
            pasajeros.Remove(colision.rigidbody);
    }

    private void OnCollisionExit(Collision colision)
    {
        if (colision.rigidbody != null)
            pasajeros.Remove(colision.rigidbody);
    }
}
