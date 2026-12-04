using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Corta los triangulos de una pose estatica y cierra los contornos de interseccion.
public static class CortadorMalla
{
    private const float Epsilon = 0.00001f;
    private struct Vertice
    {
        public Vector3 p, n;
        public Vector2 uv;
        public Color color;
        public static Vertice Interpolar(Vertice a, Vertice b, float t) => new Vertice{p = Vector3.Lerp(a.p, b.p, t), n = Vector3.Lerp(a.n, b.n, t).normalized, uv = Vector2.Lerp(a.uv, b.uv, t), color = Color.Lerp(a.color, b.color, t)};
    }

    private sealed class Parte
    {
        public readonly List<Vector3> posiciones = new List<Vector3>(), normales = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<Color> colores = new List<Color>();
        public readonly List<int>[] indices;
        public Parte(int cantidad)
        {
            indices = new List<int>[cantidad];
            for (int i = 0; i < cantidad; i++)
                indices[i] = new List<int>();
        }

        public void Triangulo(Vertice a, Vertice b, Vertice c, int material)
        {
            if (Vector3.Cross(b.p - a.p, c.p - a.p).sqrMagnitude < 1e-14f)
                return;
            int inicio = posiciones.Count;
            foreach (var v in new[]{a, b, c})
            {
                posiciones.Add(v.p);
                normales.Add(v.n);
                uv.Add(v.uv);
                colores.Add(v.color);
            }

            indices[material].Add(inicio);
            indices[material].Add(inicio + 1);
            indices[material].Add(inicio + 2);
        }

        public Mesh Crear()
        {
            if (posiciones.Count == 0)
                return null;
            var m = new Mesh{name = "MitadCortada", indexFormat = posiciones.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16};
            m.SetVertices(posiciones);
            m.SetNormals(normales);
            m.SetUVs(0, uv);
            m.SetColors(colores);
            m.subMeshCount = indices.Length;
            for (int i = 0; i < indices.Length; i++)
                m.SetTriangles(indices[i], i);
            m.RecalculateBounds();
            return m;
        }
    }

    private struct Segmento
    {
        public Vector3 a, b;
        public Segmento(Vector3 x, Vector3 y)
        {
            a = x;
            b = y;
        }
    }

    public static void Cortar(Mesh fuente, Matrix4x4 matriz, Vector3 origen, Plane plano, out Mesh positiva, out Mesh negativa)
    {
        var vertices = fuente.vertices;
        var normales = fuente.normals;
        var uv = fuente.uv;
        var colores = fuente.colors;
        var transformacionNormal = matriz.inverse.transpose;
        var datos = new Vertice[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
            datos[i] = new Vertice{p = matriz.MultiplyPoint3x4(vertices[i]), n = normales.Length == vertices.Length ? transformacionNormal.MultiplyVector(normales[i]).normalized : Vector3.up, uv = uv.Length == vertices.Length ? uv[i] : Vector2.zero, color = colores.Length == vertices.Length ? colores[i] : Color.white};
        var pos = new Parte(fuente.subMeshCount + 1);
        var neg = new Parte(fuente.subMeshCount + 1);
        var segmentos = new List<Segmento>();
        for (int sub = 0; sub < fuente.subMeshCount; sub++)
        {
            if (fuente.GetTopology(sub) != MeshTopology.Triangles)
                continue;
            int[] tris = fuente.GetTriangles(sub);
            for (int k = 0; k < tris.Length; k += 3)
            {
                var triangulo = new[]{datos[tris[k]], datos[tris[k + 1]], datos[tris[k + 2]]};
                Recortar(triangulo, plano, 1, pos, sub, origen);
                Recortar(triangulo, plano, -1, neg, sub, origen);
                var cortes = new List<Vector3>(3);
                bool tienePos = false, tieneNeg = false;
                for (int i = 0; i < 3; i++)
                {
                    var a = triangulo[i];
                    var b = triangulo[(i + 1) % 3];
                    float da = plano.GetDistanceToPoint(a.p), db = plano.GetDistanceToPoint(b.p);
                    tienePos |= da > Epsilon;
                    tieneNeg |= da < -Epsilon;
                    if (Mathf.Abs(da) <= Epsilon)
                        AgregarUnico(cortes, a.p);
                    if (da * db < 0f)
                        AgregarUnico(cortes, Vector3.Lerp(a.p, b.p, da / (da - db)));
                }

                if ((tienePos || tieneNeg) && cortes.Count == 2 && (cortes[0] - cortes[1]).sqrMagnitude > Epsilon * Epsilon)
                    segmentos.Add(new Segmento(cortes[0], cortes[1]));
            }
        }

        Cerrar(segmentos, plano.normal, origen, pos, neg, fuente.subMeshCount);
        positiva = pos.Crear();
        negativa = neg.Crear();
    }

    private static void Recortar(Vertice[] tri, Plane plano, int signo, Parte parte, int material, Vector3 origen)
    {
        var poligono = new List<Vertice>(4);
        for (int i = 0; i < 3; i++)
        {
            Vertice a = tri[i], b = tri[(i + 1) % 3];
            float da = plano.GetDistanceToPoint(a.p) * signo, db = plano.GetDistanceToPoint(b.p) * signo;
            if (da >= 0f)
                poligono.Add(a);
            if ((da > 0f && db < 0f) || (da < 0f && db > 0f))
                poligono.Add(Vertice.Interpolar(a, b, da / (da - db)));
        }

        for (int i = 0; i < poligono.Count; i++)
        {
            var v = poligono[i];
            v.p -= origen;
            poligono[i] = v;
        }

        for (int i = 1; i < poligono.Count - 1; i++)
            parte.Triangulo(poligono[0], poligono[i], poligono[i + 1], material);
    }

    private static void AgregarUnico(List<Vector3> puntos, Vector3 p)
    {
        foreach (var v in puntos)
            if ((v - p).sqrMagnitude < 1e-8f)
                return;
        puntos.Add(p);
    }

    private static int Nodo(List<Vector3> puntos, Vector3 p)
    {
        for (int i = 0; i < puntos.Count; i++)
            if ((puntos[i] - p).sqrMagnitude < 1e-8f)
                return i;
        puntos.Add(p);
        return puntos.Count - 1;
    }

    private static void Cerrar(List<Segmento> segmentos, Vector3 normal, Vector3 origen, Parte pos, Parte neg, int material)
    {
        var puntos = new List<Vector3>();
        var aristas = new List<Vector2Int>();
        var unicas = new HashSet<ulong>();
        foreach (var s in segmentos)
        {
            int a = Nodo(puntos, s.a), b = Nodo(puntos, s.b);
            if (a == b)
                continue;
            ulong clave = ((ulong)(uint)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);
            if (unicas.Add(clave))
                aristas.Add(new Vector2Int(a, b));
        }

        var usadas = new bool[aristas.Count];
        for (int i = 0; i < aristas.Count; i++)
        {
            if (usadas[i])
                continue;
            usadas[i] = true;
            var contorno = new List<int>{aristas[i].x, aristas[i].y};
            int inicio = aristas[i].x, actual = aristas[i].y;
            for (int intento = 0; intento < aristas.Count && actual != inicio; intento++)
            {
                int siguiente = -1;
                for (int j = 0; j < aristas.Count; j++)
                    if (!usadas[j] && (aristas[j].x == actual || aristas[j].y == actual))
                    {
                        siguiente = j;
                        break;
                    }

                if (siguiente < 0)
                    break;
                usadas[siguiente] = true;
                actual = aristas[siguiente].x == actual ? aristas[siguiente].y : aristas[siguiente].x;
                if (actual != inicio)
                    contorno.Add(actual);
            }

            if (actual == inicio && contorno.Count >= 3)
                Tapar(contorno, puntos, normal, origen, pos, neg, material);
        }
    }

    private static float Cruz(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    private static void Tapar(List<int> contorno, List<Vector3> puntos, Vector3 normal, Vector3 origen, Parte pos, Parte neg, int material)
    {
        Vector3 u = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 v = Vector3.Cross(normal, u);
        var poligono = new List<Vector3>();
        foreach (int i in contorno)
            poligono.Add(puntos[i]);
        bool cambio = true;
        while (cambio && poligono.Count > 3)
        {
            cambio = false;
            for (int i = 0; i < poligono.Count; i++)
            {
                Vector3 a = poligono[(i + poligono.Count - 1) % poligono.Count], b = poligono[i], c = poligono[(i + 1) % poligono.Count];
                if (Vector3.Cross(b - a, c - b).sqrMagnitude < 1e-10f)
                {
                    poligono.RemoveAt(i);
                    cambio = true;
                    break;
                }
            }
        }

        var xy = new List<Vector2>();
        foreach (var p in poligono)
            xy.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)));
        float area = 0;
        for (int i = 0; i < xy.Count; i++)
            area += Cruz(xy[i], xy[(i + 1) % xy.Count]);
        if (area < 0)
        {
            poligono.Reverse();
            xy.Reverse();
        }

        var indices = new List<int>();
        for (int i = 0; i < xy.Count; i++)
            indices.Add(i);
        int limite = indices.Count * indices.Count;
        while (indices.Count >= 3 && limite-- > 0)
        {
            bool encontrado = false;
            for (int i = 0; i < indices.Count; i++)
            {
                int a = indices[(i + indices.Count - 1) % indices.Count], b = indices[i], c = indices[(i + 1) % indices.Count];
                if (Cruz(xy[b] - xy[a], xy[c] - xy[b]) <= 1e-8f)
                    continue;
                bool contiene = false;
                foreach (int j in indices)
                    if (j != a && j != b && j != c && Cruz(xy[b] - xy[a], xy[j] - xy[a]) >= -1e-8f && Cruz(xy[c] - xy[b], xy[j] - xy[b]) >= -1e-8f && Cruz(xy[a] - xy[c], xy[j] - xy[c]) >= -1e-8f)
                    {
                        contiene = true;
                        break;
                    }

                if (contiene)
                    continue;
                Vertice va = new Vertice{p = poligono[a] - origen, n = normal, uv = xy[a], color = Color.white};
                Vertice vb = new Vertice{p = poligono[b] - origen, n = normal, uv = xy[b], color = Color.white};
                Vertice vc = new Vertice{p = poligono[c] - origen, n = normal, uv = xy[c], color = Color.white};
                neg.Triangulo(va, vb, vc, material);
                va.n = vb.n = vc.n = -normal;
                pos.Triangulo(va, vc, vb, material);
                indices.RemoveAt(i);
                encontrado = true;
                break;
            }

            if (!encontrado)
                break;
        }
    }
}
