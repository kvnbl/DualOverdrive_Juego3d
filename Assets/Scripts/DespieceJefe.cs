using System.Collections.Generic;
using UnityEngine;

public class DespieceJefe : MonoBehaviour
{
    private class Parte
    {
        public Mesh mesh;
        public Matrix4x4 matriz;
        public Material[] materiales;
    }

    private readonly List<Mesh> propios = new List<Mesh>();
    public static void Crear(Transform visual)
    {
        if (visual == null)
            return;
        var raiz = new GameObject("Fragmentos del Spider Tank");
        var gestor = raiz.AddComponent<DespieceJefe>();
        var filtros = visual.GetComponentsInChildren<MeshFilter>();
        Bounds limites = new Bounds(visual.position, Vector3.zero);
        foreach (var r in visual.GetComponentsInChildren<Renderer>())
            limites.Encapsulate(r.bounds);
        Vector3 origen = limites.center;
        Material interior = Resources.Load<Material>("Robot/InteriorMetalJefe");
        int total = 0;
        foreach (var f in filtros)
        {
            var r = f.GetComponent<MeshRenderer>();
            if (r == null || f.sharedMesh == null)
                continue;
            var partes = new List<Parte>{new Parte{mesh = f.sharedMesh, matriz = f.transform.localToWorldMatrix, materiales = r.sharedMaterials}};
            if (filtros.Length <= 4 && f.sharedMesh.isReadable)
                foreach (var normal in new[]{Vector3.right, Vector3.up, Vector3.forward})
                {
                    var siguientes = new List<Parte>();
                    foreach (var p in partes)
                    {
                        CortadorMalla.Cortar(p.mesh, p.matriz, origen, new Plane(normal, origen), out Mesh a, out Mesh b);
                        foreach (var m in new[]{a, b})
                        {
                            if (m == null)
                                continue;
                            gestor.propios.Add(m);
                            var mats = new Material[m.subMeshCount];
                            for (int i = 0; i < mats.Length; i++)
                                mats[i] = i < p.materiales.Length ? p.materiales[i] : interior;
                            siguientes.Add(new Parte{mesh = m, matriz = Matrix4x4.Translate(origen), materiales = mats});
                        }
                    }

                    partes = siguientes;
                }

            foreach (var p in partes)
            {
                if (total++ >= 48)
                    break;
                var g = new GameObject("Pieza " + total);
                g.layer = 2;
                g.transform.SetParent(raiz.transform);
                g.transform.position = origen;
                Mesh mesh = p.mesh;
                if (p.matriz != Matrix4x4.Translate(origen))
                {
                    mesh = Instantiate(p.mesh);
                    gestor.propios.Add(mesh);
                    var vertices = mesh.vertices;
                    var normales = mesh.normals;
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        vertices[i] = p.matriz.MultiplyPoint3x4(vertices[i]) - origen;
                        if (i < normales.Length)
                            normales[i] = p.matriz.inverse.transpose.MultiplyVector(normales[i]).normalized;
                    }

                    mesh.vertices = vertices;
                    if (normales.Length == vertices.Length)
                        mesh.normals = normales;
                    mesh.RecalculateBounds();
                }

                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                g.AddComponent<MeshRenderer>().sharedMaterials = p.materiales;
                var caja = g.AddComponent<BoxCollider>();
                caja.center = mesh.bounds.center;
                caja.size = Vector3.Max(mesh.bounds.size, Vector3.one * 0.08f);
                var cuerpo = g.AddComponent<Rigidbody>();
                cuerpo.mass = 0.7f;
                cuerpo.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                foreach (var actor in FindObjectsByType<VidaRobot>(FindObjectsSortMode.None))
                    foreach (var c in actor.GetComponentsInChildren<Collider>())
                        Physics.IgnoreCollision(caja, c);
                cuerpo.AddExplosionForce(10f, origen - Vector3.up, 20, 2.8f, ForceMode.Impulse);
                cuerpo.AddTorque(Random.onUnitSphere * 3, ForceMode.Impulse);
            }
        }

        Destroy(raiz, 6);
    }

    private void OnDestroy()
    {
        foreach (var m in propios)
            if (m != null)
                Destroy(m);
    }
}
