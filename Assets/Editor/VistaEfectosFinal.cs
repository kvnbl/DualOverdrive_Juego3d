#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Copias transitorias: no se guardan ni se ejecutan durante la partida.
[InitializeOnLoad]
public static class VistaEfectosFinal
{
    static readonly string[] opciones={"Humo y chispas","Solo humo","Solo chispas","Polvo de aterrizaje","Explosion final","Electricidad del equipo"};
    static readonly List<GameObject> copias=new List<GameObject>();
    static SecuenciaFinalJefe secuencia;
    static bool visible,reproducir,enDestino,pendiente=true;
    static int efecto;
    static float tiempo=1;
    static double ultimaActualizacion;
    static string firma;
    public static int CantidadCopias=>copias.Count;

    static VistaEfectosFinal()
    {
        SceneView.duringSceneGui+=Dibujar;
        EditorApplication.update+=Actualizar;
        AssemblyReloadEvents.beforeAssemblyReload+=Ocultar;
        EditorApplication.quitting+=Ocultar;
        EditorApplication.playModeStateChanged+=e=>Ocultar();
        Selection.selectionChanged+=()=>{if(!SeleccionValida())Ocultar();};
        Undo.undoRedoPerformed+=()=>{pendiente=true;SceneView.RepaintAll();};
        EditorApplication.projectChanged+=()=>{pendiente=true;};
    }

    public static void Inspector(SecuenciaFinalJefe sec)
    {
        EditorGUILayout.LabelField("Vista previa de efectos",EditorStyles.boldLabel);
        using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            EditorGUI.BeginChangeCheck();
            bool mostrar=EditorGUILayout.Toggle("Mostrar efectos en Scene",visible&&secuencia==sec);
            int anterior=efecto;
            efecto=EditorGUILayout.Popup("Efecto",efecto,opciones);
            if(anterior!=efecto)tiempo=efecto==3||efecto==4?.3f:1;
            enDestino=EditorGUILayout.Toggle("Jefe en punto de aterrizaje",enDestino);
            reproducir=EditorGUILayout.Toggle("Reproducir vista previa",reproducir);
            tiempo=EditorGUILayout.Slider("Tiempo del efecto",tiempo,0,4);
            if(EditorGUI.EndChangeCheck())
            {
                secuencia=sec;visible=mostrar;pendiente=true;
                if(!visible)Limpiar();else Reconstruir();
                SceneView.RepaintAll();
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Enfocar efectos"))
                {
                    secuencia=sec;visible=true;Reconstruir();
                    if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.Frame(Limites(),false);
                }
                if(GUILayout.Button("Ocultar vista previa"))Ocultar();
            }
        }
        EditorGUILayout.HelpBox("Fuera de Play: activa la vista previa. Los manejadores Humo y Chispas permiten mover y rotar sus emisores; los cambios quedan en el componente y admiten Ctrl+Z. Ajusta sus escalas debajo. Desactiva Reproducir para revisar un instante con el deslizador.",MessageType.Info);
    }

    static bool SeleccionValida()=>secuencia!=null&&Selection.activeTransform!=null&&Selection.activeTransform.GetComponentInParent<SecuenciaFinalJefe>()==secuencia;
    static Transform Punto(SerializedObject so,string campo)=>so.FindProperty(campo).objectReferenceValue as Transform;
    static Transform BaseJefe(SerializedObject so)
    {
        var referencia=Punto(so,"referenciaJefe");
        var punto=referencia!=null?referencia.GetComponent<PuntoSpawnEnemigo>():null;
        if(punto!=null&&punto.EnemigoEnEscena!=null)return punto.EnemigoEnEscena.transform;
        return referencia;
    }
    static Transform Ancla(SerializedObject so)=>enDestino?Punto(so,"destinoJefe"):BaseJefe(so);

    static string Firma(SerializedObject so)
    {
        var a=Ancla(so);string s=efecto+"/"+enDestino+"/"+(a!=null?a.localToWorldMatrix.ToString("R"):"");
        foreach(string n in new[]{"humo","chispas","polvo","explosion","electricidad","control","escalaHumoJefe","escalaChispasJefe","escalaExplosionFinal","posicionHumoJefe","posicionChispasJefe","rotacionHumoJefe","rotacionChispasJefe","posicionRobot","posicionDron"})
        {
            var p=so.FindProperty(n);
            if(p.propertyType==SerializedPropertyType.ObjectReference){var o=p.objectReferenceValue;s+="/"+(o!=null?o.GetInstanceID():0);if(o is Transform t)s+=t.localToWorldMatrix.ToString("R");}
            else if(p.propertyType==SerializedPropertyType.Vector3)s+="/"+p.vector3Value.ToString("R");
            else s+="/"+p.floatValue.ToString("R");
        }
        return s;
    }

    static void Crear(GameObject prefab,Vector3 posicion,Quaternion rotacion,float escala)
    {
        if(prefab==null)return;
        // El padre inactivo impide Awake/OnEnable de los scripts del paquete.
        var contenedor=new GameObject("Vista previa de efecto"){hideFlags=HideFlags.HideAndDontSave};contenedor.SetActive(false);
        var g=Object.Instantiate(prefab,contenedor.transform,false);
        foreach(var script in g.GetComponentsInChildren<MonoBehaviour>(true))if(script!=null)Object.DestroyImmediate(script);
        foreach(var c in g.GetComponentsInChildren<Component>(true))
        {
            if(c==null||c is Transform||c is ParticleSystem||c is Renderer||c is MeshFilter)continue;
            Object.DestroyImmediate(c);
        }
        foreach(var t in contenedor.GetComponentsInChildren<Transform>(true)){t.gameObject.hideFlags=HideFlags.HideAndDontSave;t.gameObject.layer=2;}
        g.transform.SetPositionAndRotation(posicion,rotacion);g.transform.localScale=Vector3.Scale(prefab.transform.localScale,Vector3.one*escala);
        foreach(var ps in g.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main=ps.main;main.playOnAwake=false;main.stopAction=ParticleSystemStopAction.None;
            ps.useAutoRandomSeed=false;ps.randomSeed=123;
        }
        copias.Add(contenedor);contenedor.SetActive(true);g.SetActive(true);
    }

    public static void Reconstruir()
    {
        Limpiar();if(!visible||secuencia==null||EditorApplication.isPlayingOrWillChangePlaymode)return;
        var so=new SerializedObject(secuencia);var ancla=Ancla(so);
        GameObject Prefab(string n)=>so.FindProperty(n).objectReferenceValue as GameObject;
        if(ancla!=null)
        {
            if(efecto==0||efecto==1)Crear(Prefab("humo"),ancla.position+ancla.rotation*so.FindProperty("posicionHumoJefe").vector3Value,ancla.rotation*Quaternion.Euler(so.FindProperty("rotacionHumoJefe").vector3Value),so.FindProperty("escalaHumoJefe").floatValue);
            if(efecto==0||efecto==2)Crear(Prefab("chispas"),ancla.position+ancla.rotation*so.FindProperty("posicionChispasJefe").vector3Value,ancla.rotation*Quaternion.Euler(so.FindProperty("rotacionChispasJefe").vector3Value),so.FindProperty("escalaChispasJefe").floatValue);
            if(efecto==4)Crear(Prefab("explosion"),ancla.position+Vector3.up*2,Quaternion.identity,so.FindProperty("escalaExplosionFinal").floatValue);
        }
        if(efecto==3&&Punto(so,"destinoJefe")!=null)Crear(Prefab("polvo"),Punto(so,"destinoJefe").position,Quaternion.identity,5);
        if(efecto==5)foreach(string n in new[]{"posicionRobot","posicionDron"})if(Punto(so,n)!=null)Crear(Prefab("electricidad"),Punto(so,n).position,Quaternion.identity,n=="posicionRobot"?.95f:.65f);
        firma=Firma(so);Simular(true);pendiente=false;
    }
    static void Simular(bool reiniciar)
    {
        foreach(var g in copias)if(g!=null)foreach(var ps in g.GetComponentsInChildren<ParticleSystem>())
            ps.Simulate(reiniciar?tiempo:.05f,false,reiniciar,true);
    }
    static void Actualizar()
    {
        if(!visible)return;
        if(EditorApplication.isPlayingOrWillChangePlaymode||!SeleccionValida()){Ocultar();return;}
        double ahora=EditorApplication.timeSinceStartup;if(ahora-ultimaActualizacion<.05)return;ultimaActualizacion=ahora;
        var so=new SerializedObject(secuencia);
        if(pendiente||Firma(so)!=firma){Reconstruir();SceneView.RepaintAll();}
        else if(reproducir)
        {
            tiempo+=.05f;bool reiniciar=tiempo>4;if(reiniciar)tiempo=0;
            Simular(reiniciar);SceneView.RepaintAll();
        }
    }
    static void Manejador(SerializedObject so,Transform ancla,bool humo)
    {
        string p=humo?"posicionHumoJefe":"posicionChispasJefe",r=humo?"rotacionHumoJefe":"rotacionChispasJefe";
        Vector3 posicion=ancla.position+ancla.rotation*so.FindProperty(p).vector3Value;
        Quaternion giro=ancla.rotation*Quaternion.Euler(so.FindProperty(r).vector3Value);
        Handles.color=humo?Color.cyan:Color.yellow;Handles.Label(posicion+Vector3.up*.3f,humo?"Humo":"Chispas");
        EditorGUI.BeginChangeCheck();
        if(Tools.current==Tool.Rotate)giro=Handles.RotationHandle(giro,posicion);
        else posicion=Handles.PositionHandle(posicion,Tools.pivotRotation==PivotRotation.Local?ancla.rotation:Quaternion.identity);
        if(EditorGUI.EndChangeCheck())
        {
            so.FindProperty(p).vector3Value=Quaternion.Inverse(ancla.rotation)*(posicion-ancla.position);
            so.FindProperty(r).vector3Value=(Quaternion.Inverse(ancla.rotation)*giro).eulerAngles;
            so.ApplyModifiedProperties();pendiente=true;
        }
    }
    static void Dibujar(SceneView vista)
    {
        if(!visible||!SeleccionValida()||EditorApplication.isPlayingOrWillChangePlaymode)return;
        var so=new SerializedObject(secuencia);var a=Ancla(so);if(a==null)return;
        if(efecto==0||efecto==1)Manejador(so,a,true);
        if(efecto==0||efecto==2)Manejador(so,a,false);
    }
    static Bounds Limites()
    {
        var b=new Bounds(secuencia.transform.position,Vector3.one*8);bool primero=true;
        foreach(var g in copias)if(g!=null)foreach(var r in g.GetComponentsInChildren<Renderer>())
        {if(primero){b=r.bounds;primero=false;}else b.Encapsulate(r.bounds);}
        if(b.size.sqrMagnitude<1)b.size=Vector3.one*8;return b;
    }
    static void Limpiar(){foreach(var g in copias)if(g!=null)Object.DestroyImmediate(g);copias.Clear();}
    public static void Ocultar(){visible=false;reproducir=false;firma=null;Limpiar();SceneView.RepaintAll();}
}
#endif
