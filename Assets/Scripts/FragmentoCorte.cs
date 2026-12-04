using System.Collections.Generic;
using UnityEngine;

public class FragmentoCorte : MonoBehaviour
{
    private readonly List<Material> materiales = new List<Material>();
    private readonly List<Mesh> mallas = new List<Mesh>();
    private void OnDestroy()
    {
        foreach (var m in materiales)
            if (m != null)
                Destroy(m);
        foreach (var m in mallas)
            if (m != null)
                Destroy(m);
    }

    private sealed class Pose
    {
        public Renderer renderer;
        public Mesh mesh;
        public Matrix4x4 matriz;
        public bool temporal;
    }

    // La pose se convierte a coordenadas del mundo antes del corte.
    public static Mesh CapturarPoseMundial(SkinnedMeshRenderer skin)
    {
        Mesh fuente = skin.sharedMesh;
        if (fuente == null || !fuente.isReadable)
        {
            var copia = new Mesh();
            skin.BakeMesh(copia, true);
            Vector3[] puntos = copia.vertices;
            // BakeMesh ya compensa la escala del objeto en Unity 6.
            Matrix4x4 mundo = Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one);
            for (int i = 0; i < puntos.Length; i++)
                puntos[i] = mundo.MultiplyPoint3x4(puntos[i]);
            copia.vertices = puntos;
            copia.RecalculateNormals();
            copia.RecalculateBounds();
            return copia;
        }

        var mesh = Instantiate(fuente);
        var vertices = fuente.vertices;
        var normales = fuente.normals;
        var pesos = fuente.boneWeights;
        var enlaces = fuente.bindposes;
        var huesos = skin.bones;
        var matrices = new Matrix4x4[enlaces.Length];
        var matricesNormales = new Matrix4x4[enlaces.Length];
        for (int i = 0; i < enlaces.Length; i++)
        {
            matrices[i] = i < huesos.Length && huesos[i] != null ? huesos[i].localToWorldMatrix * enlaces[i] : skin.localToWorldMatrix;
            matricesNormales[i] = matrices[i].inverse.transpose;
        }

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 normal = normales.Length == vertices.Length ? normales[i] : Vector3.up;
            if (pesos.Length != vertices.Length || matrices.Length == 0)
            {
                vertices[i] = skin.localToWorldMatrix.MultiplyPoint3x4(vertices[i]);
                if (normales.Length == vertices.Length)
                    normales[i] = skin.localToWorldMatrix.inverse.transpose.MultiplyVector(normal).normalized;
                continue;
            }

            BoneWeight peso = pesos[i];
            Vector3 p = Vector3.zero, n = Vector3.zero;
            Acumular(peso.boneIndex0, peso.weight0, vertices[i], normal, matrices, matricesNormales, ref p, ref n);
            Acumular(peso.boneIndex1, peso.weight1, vertices[i], normal, matrices, matricesNormales, ref p, ref n);
            Acumular(peso.boneIndex2, peso.weight2, vertices[i], normal, matrices, matricesNormales, ref p, ref n);
            Acumular(peso.boneIndex3, peso.weight3, vertices[i], normal, matrices, matricesNormales, ref p, ref n);
            vertices[i] = p;
            if (normales.Length == vertices.Length)
                normales[i] = n.normalized;
        }

        mesh.vertices = vertices;
        if (normales.Length == vertices.Length)
            mesh.normals = normales;
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void Acumular(int indice, float peso, Vector3 p, Vector3 n, Matrix4x4[] matrices, Matrix4x4[] normales, ref Vector3 posicion, ref Vector3 normal)
    {
        if (peso <= 0f || indice < 0 || indice >= matrices.Length)
            return;
        posicion += matrices[indice].MultiplyPoint3x4(p) * peso;
        normal += normales[indice].MultiplyVector(n) * peso;
    }

    public static void Crear(GameObject enemigo, Vector3 direccion, Vector3 normalCorte = default)
    {
        var fuentes = new List<Pose>();
        Bounds limites = default;
        bool primero = true;
        foreach (var r in enemigo.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer)))
                continue;
            Mesh mesh = null;
            bool temporal = false;
            if (r is SkinnedMeshRenderer skin)
            {
                mesh = CapturarPoseMundial(skin);
                temporal = true;
            }
            else if (r.TryGetComponent(out MeshFilter filtro))
                mesh = filtro.sharedMesh;
            if (mesh == null)
                continue;
            if (!mesh.isReadable)
            {
                Debug.LogWarning("Activa Read/Write en el modelo para poder cortarlo: " + r.name, r);
                if (temporal)
                    Destroy(mesh);
                continue;
            }

            Matrix4x4 matriz = r is SkinnedMeshRenderer ? Matrix4x4.identity : r.localToWorldMatrix;
            foreach (var vertice in mesh.vertices)
            {
                Vector3 p = matriz.MultiplyPoint3x4(vertice);
                if (primero)
                {
                    limites = new Bounds(p, Vector3.zero);
                    primero = false;
                }
                else
                    limites.Encapsulate(p);
            }

            fuentes.Add(new Pose{renderer = r, mesh = mesh, matriz = matriz, temporal = temporal});
        }

        if (fuentes.Count == 0)
            return;
        Vector3 normal = normalCorte.sqrMagnitude > 0.01f ? normalCorte.normalized : Vector3.up;
        Vector3 origen = limites.center;
        var plano = new Plane(normal, origen);
        var mitades = new[]{new GameObject("Enemigo_MitadSuperior"), new GameObject("Enemigo_MitadInferior")};
        var gestores = new FragmentoCorte[2];
        for (int i = 0; i < 2; i++)
        {
            mitades[i].transform.position = origen;
            mitades[i].layer = 2;
            gestores[i] = mitades[i].AddComponent<FragmentoCorte>();
            Destroy(mitades[i], 2.2f);
        }

        Material interior = Resources.Load<Material>("Robot/InteriorCorte");
        foreach (var pose in fuentes)
        {
            Renderer r = pose.renderer;
            Mesh positiva = null, negativa = null;
            try
            {
                CortadorMalla.Cortar(pose.mesh, pose.matriz, origen, plano, out positiva, out negativa);
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex, r);
            }
            finally
            {
                if (pose.temporal)
                    Destroy(pose.mesh);
            }

            var partes = new[]{positiva, negativa};
            for (int i = 0; i < 2; i++)
            {
                if (partes[i] == null)
                    continue;
                var pieza = new GameObject(r.name + "_Cortado");
                pieza.layer = 2;
                pieza.transform.SetParent(mitades[i].transform, false);
                pieza.AddComponent<MeshFilter>().sharedMesh = partes[i];
                gestores[i].mallas.Add(partes[i]);
                var originales = r.sharedMaterials;
                var copias = new Material[partes[i].subMeshCount];
                for (int j = 0; j < copias.Length; j++)
                {
                    Material baseMaterial = j == copias.Length - 1 ? interior : (j < originales.Length ? originales[j] : null);
                    if (baseMaterial == null && originales.Length > 0)
                        baseMaterial = originales[0];
                    if (baseMaterial != null)
                    {
                        copias[j] = new Material(baseMaterial);
                        gestores[i].materiales.Add(copias[j]);
                    }
                }

                pieza.AddComponent<MeshRenderer>().sharedMaterials = copias;
            }
        }

        var colisionesPersonajes = new List<Collider>();
        foreach (var c in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            if (c.enabled && (c.GetComponentInParent<MovimientoRobot>() != null || c.GetComponentInParent<VidaEnemigo>() != null))
                colisionesPersonajes.Add(c);
        var colisionesMitades = new List<Collider>();
        for (int i = 0; i < 2; i++)
        {
            if (mitades[i].transform.childCount == 0)
            {
                Destroy(mitades[i]);
                continue;
            }

            var rs = mitades[i].GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (var r in rs)
                b.Encapsulate(r.bounds);
            var colision = mitades[i].AddComponent<BoxCollider>();
            colision.center = mitades[i].transform.InverseTransformPoint(b.center);
            colision.size = Vector3.Max(b.size, Vector3.one * 0.03f);
            foreach (var c in colisionesPersonajes)
                Physics.IgnoreCollision(colision, c);
            colisionesMitades.Add(colision);
            var rb = mitades[i].AddComponent<Rigidbody>();
            rb.mass = 0.5f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            float signo = i == 0 ? 1f : -1f;
            mitades[i].transform.position += normal * (0.035f * signo);
            rb.linearVelocity = direccion.normalized * 1.5f + normal * (signo * 2.4f) + Vector3.up * 2.6f;
            rb.angularVelocity = Vector3.Cross(normal, direccion.normalized + Vector3.up) * signo * 3f;
        }

        if (colisionesMitades.Count == 2)
            Physics.IgnoreCollision(colisionesMitades[0], colisionesMitades[1]);
    }
}
