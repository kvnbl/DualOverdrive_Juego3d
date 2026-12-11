using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class EscombrosFinal
{
    public static void Expulsar(GameObject[] piezas,Vector3 origen,Transform contenedor,int maximo,float fuerza,float elevacion,float duracion,GameObject polvo,float giro=70)
    {
        var usados=new HashSet<Renderer>();int total=0;
        foreach(var pieza in piezas)
        {
            if(pieza==null||!pieza.activeInHierarchy)continue;
            foreach(var r in pieza.GetComponentsInChildren<MeshRenderer>())
            {
                if(!r.enabled||!usados.Add(r)||total>=maximo)continue;var f=r.GetComponent<MeshFilter>();if(f==null||f.sharedMesh==null)continue;
                // Hornear la matriz completa conserva las formas con padres escalados y rotados.
                if(!f.sharedMesh.isReadable)continue;
                Vector3 pivote=r.bounds.center;var mesh=Object.Instantiate(f.sharedMesh);mesh.name="Escombro";
                var matriz=f.transform.localToWorldMatrix;var normal=matriz.inverse.transpose;var vertices=mesh.vertices;var normales=mesh.normals;var tangentes=mesh.tangents;float signo=matriz.determinant<0?-1:1;
                for(int i=0;i<vertices.Length;i++){vertices[i]=matriz.MultiplyPoint3x4(vertices[i])-pivote;if(i<normales.Length)normales[i]=normal.MultiplyVector(normales[i]).normalized;if(i<tangentes.Length){var t=matriz.MultiplyVector(new Vector3(tangentes[i].x,tangentes[i].y,tangentes[i].z)).normalized;tangentes[i]=new Vector4(t.x,t.y,t.z,tangentes[i].w*signo);}}
                mesh.vertices=vertices;if(normales.Length==vertices.Length)mesh.normals=normales;if(tangentes.Length==vertices.Length)mesh.tangents=tangentes;
                if(signo<0)for(int s=0;s<mesh.subMeshCount;s++)if(mesh.GetTopology(s)==MeshTopology.Triangles){var indices=mesh.GetIndices(s);for(int i=0;i<indices.Length;i+=3){int n=indices[i];indices[i]=indices[i+1];indices[i+1]=n;}mesh.SetIndices(indices,MeshTopology.Triangles,s,false);}
                mesh.RecalculateBounds();
                var g=new GameObject("Escombro"){layer=2};g.transform.SetParent(contenedor,true);g.transform.position=pivote;g.AddComponent<MeshFilter>().sharedMesh=mesh;var copia=g.AddComponent<MeshRenderer>();copia.sharedMaterials=r.sharedMaterials;copia.shadowCastingMode=ShadowCastingMode.Off;
                var rb=g.AddComponent<Rigidbody>();rb.mass=5;rb.interpolation=RigidbodyInterpolation.Interpolate;Vector3 dir=Vector3.ProjectOnPlane(r.bounds.center-origen,Vector3.up).normalized;if(dir.sqrMagnitude<.01f)dir=Vector3.right;rb.linearVelocity=dir*fuerza+Vector3.up*elevacion;rb.angularVelocity=Random.onUnitSphere*giro*Mathf.Deg2Rad;
                g.AddComponent<EscombroTemporal>().Preparar(duracion,mesh);total++;
                if(polvo!=null&&total<=8){var fx=Object.Instantiate(polvo,r.bounds.center,Quaternion.identity,contenedor);fx.transform.localScale*=2;Object.Destroy(fx,5);}
            }
            pieza.SetActive(false);
        }
    }
}
public sealed class EscombroTemporal : MonoBehaviour
{
    Mesh propia;
    public void Preparar(float segundos,Mesh mesh){propia=mesh;Destroy(gameObject,segundos);}
    void OnDestroy(){if(propia!=null)Destroy(propia);}
}
