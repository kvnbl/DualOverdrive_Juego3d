#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Juego3d.RobotHumanoidTools
{
    public static class ActualizarInspectorSeguro
    {
        private static bool solicitado, enTransicion, reconstruyendo;
        private static double revisarDespues;
        private static Object[] seleccionAnterior;
        private const BindingFlags Acceso = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [InitializeOnLoadMethod]
        private static void Inicializar()
        {
            EditorApplication.playModeStateChanged -= AlCambiarPlay;
            EditorApplication.playModeStateChanged += AlCambiarPlay;
            EditorApplication.update -= Revisar;
            EditorApplication.update += Revisar;
            AssemblyReloadEvents.beforeAssemblyReload -= AntesDeRecargar;
            AssemblyReloadEvents.beforeAssemblyReload += AntesDeRecargar;
            revisarDespues = EditorApplication.timeSinceStartup + 0.5;
        }

        private static void AlCambiarPlay(PlayModeStateChange estado)
        {
            if (estado == PlayModeStateChange.ExitingPlayMode || estado == PlayModeStateChange.ExitingEditMode)
            {
                // Los objetos de Play se destruyen al volver a la escena guardada.
                Selection.objects = Selection.objects.Where(o => o != null && EditorUtility.IsPersistent(o)).ToArray();
                foreach (var ventana in Inspectores())
                {
                    var tracker = Tracker(ventana);
                    if (tracker == null) continue;
                    bool temporal = !Valido(tracker) || tracker.activeEditors.Any(e => e != null && e.targets.Any(t => t != null && !EditorUtility.IsPersistent(t)));
                    if (temporal)
                    {
                        Desbloquear(ventana, tracker);
                        Tracker(ventana)?.ForceRebuild();
                    }
                }
                var compartido = ActiveEditorTracker.sharedTracker;
                if (!Valido(compartido) || compartido.activeEditors.Any(e => e != null && e.targets.Any(t => t != null && !EditorUtility.IsPersistent(t))))
                {
                    VaciarBloqueo(compartido);
                    compartido.isLocked = false;
                    compartido.ForceRebuild();
                }
                seleccionAnterior = null;
                enTransicion = true;
                return;
            }
            enTransicion = false;
            Solicitar();
        }

        private static void AntesDeRecargar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                AlCambiarPlay(PlayModeStateChange.ExitingEditMode);
        }

        [MenuItem("Tools/Combate/Actualizar Inspector")]
        public static void Solicitar()
        {
            solicitado = true;
            revisarDespues = EditorApplication.timeSinceStartup + 0.5;
        }

        private static EditorWindow[] Inspectores() => Resources.FindObjectsOfTypeAll<EditorWindow>()
            .Where(v => v != null && v.GetType().Name == "InspectorWindow").ToArray();

        private static ActiveEditorTracker Tracker(EditorWindow ventana) =>
            ventana.GetType().GetProperty("tracker", Acceso)?.GetValue(ventana) as ActiveEditorTracker;

        private static bool Valido(ActiveEditorTracker tracker)
        {
            try { return tracker.activeEditors.All(e => e != null && e.targets != null && e.targets.All(t => t != null)); }
            catch (MissingReferenceException) { return false; }
            catch (NullReferenceException) { return false; }
        }

        private static void Desbloquear(EditorWindow ventana, ActiveEditorTracker tracker)
        {
            VaciarBloqueo(tracker);
            ventana.GetType().GetMethod("ClearSerializedLockedObjects", Acceso)?.Invoke(ventana, null);
            tracker.isLocked = false;
            var bloqueo = ventana.GetType().GetProperty("isLocked", Acceso);
            if (bloqueo != null && bloqueo.CanWrite) bloqueo.SetValue(ventana, false);
        }

        private static void VaciarBloqueo(ActiveEditorTracker tracker) =>
            typeof(ActiveEditorTracker).GetMethod("SetObjectsLockedByThisTracker", Acceso)
                ?.Invoke(tracker, new object[] { new List<Object>() });

        private static bool Estable() => !enTransicion && !EditorApplication.isCompiling && !EditorApplication.isUpdating &&
            EditorApplication.isPlaying == EditorApplication.isPlayingOrWillChangePlaymode;

        private static void Revisar()
        {
            if (!Estable() || reconstruyendo || EditorApplication.timeSinceStartup < revisarDespues) return;
            revisarDespues = EditorApplication.timeSinceStartup + 0.5;
            var ventanas = Inspectores();
            bool hayInvalidos = ventanas.Any(v => Tracker(v) is ActiveEditorTracker t && !Valido(t));
            if (!solicitado && !hayInvalidos) return;
            solicitado = false;
            reconstruyendo = true;
            seleccionAnterior = Selection.objects.Where(o => o != null).ToArray();
            Selection.objects = Array.Empty<Object>();
            foreach (var ventana in ventanas)
            {
                var tracker = Tracker(ventana);
                if (tracker == null) continue;
                if (!Valido(tracker)) { Desbloquear(ventana, tracker); tracker = Tracker(ventana); }
                if (tracker == null) continue;
                if (!tracker.isLocked) tracker.ForceRebuild();
                ventana.Repaint();
            }
            EditorApplication.delayCall -= Restaurar;
            EditorApplication.delayCall += Restaurar;
        }

        private static void Restaurar()
        {
            if (!Estable()) { EditorApplication.delayCall += Restaurar; return; }
            if (Selection.objects.Length == 0 && seleccionAnterior != null)
                Selection.objects = seleccionAnterior.Where(o => o != null).ToArray();
            seleccionAnterior = null;
            foreach (var ventana in Inspectores())
            {
                var tracker = Tracker(ventana);
                if (tracker != null && !tracker.isLocked) tracker.ForceRebuild();
                ventana.Repaint();
            }
            reconstruyendo = false;
            bool valido = Inspectores().All(v => Tracker(v) is not ActiveEditorTracker t || Valido(t));
            File.WriteAllText("Temp/InspectorSeguro.result.txt", valido
                ? "OK: todos los Inspectores tienen referencias vivas; se liberan objetivos temporales al salir de Play."
                : "REVISAR: queda un objetivo invalido en el Inspector.");
        }
    }
}
#endif
