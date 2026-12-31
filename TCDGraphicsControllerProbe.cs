using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace TCDForLife
{
    /// <summary>
    /// Diagnostic only. Locates BONELAB's own graphics-settings controller
    /// and reports its UI hierarchy. It does not activate or disable objects.
    ///
    /// Call Tick() from TCDForLifeMod.OnUpdate().
    /// </summary>
    internal static class TCDGraphicsControllerProbe
    {
        private const float ScanInterval = 3f;
        private const float ScanDuration = 180f;

        private static bool started;
        private static bool finished;
        private static float nextScan;
        private static float stopAt;

        private static readonly HashSet<int> ReportedObjects = new HashSet<int>();

        public static void Tick(Action<string> log)
        {
            if (finished || log == null)
                return;

            float now = Time.unscaledTime;

            if (!started)
            {
                started = true;
                nextScan = now;
                stopAt = now + ScanDuration;
                log("[TCD Graphics Probe] Started. Read-only scan; no menus will be changed.");
            }

            if (now < nextScan)
                return;

            nextScan = now + ScanInterval;

            try
            {
                bool foundAny = false;

                foundAny |= ScanType(
                    "Il2CppSLZ.Bonelab.Control_UI_InGameData",
                    new string[] {
                        "OnlyOnForCustom",
                        "isEnvironmentUI",
                        "txt_GraphicsQuality",
                        "AdvFovSettingsMenuButton",
                        "SimpleFovSettings"
                    },
                    log);

                foundAny |= ScanType(
                    "Il2CppSLZ.Bonelab.PreferencesPanelView",
                    new string[] { "defaultPage", "pages" },
                    log);

                foundAny |= ScanType(
                    "Il2CppSLZ.Bonelab.PopUpMenuView",
                    new string[] {
                        "isActive",
                        "preferencesPanelView",
                        "levelsPanelView",
                        "avatarsPanelView"
                    },
                    log);

                if (now >= stopAt)
                {
                    finished = true;
                    log(foundAny
                        ? "[TCD Graphics Probe] Scan finished. No game objects were modified."
                        : "[TCD Graphics Probe] Scan finished, but the BONELAB UI controller types were not found in loaded scenes.");
                }
            }
            catch (Exception ex)
            {
                finished = true;
                log("[TCD Graphics Probe] Stopped safely: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static bool ScanType(string fullTypeName, string[] properties, Action<string> log)
        {
            Type targetType = FindLoadedType(fullTypeName);
            if (targetType == null)
                return false;

            UnityEngine.Object[] objects = Resources.FindObjectsOfTypeAll(targetType);
            if (objects == null || objects.Length == 0)
                return false;

            bool found = false;

            for (int i = 0; i < objects.Length; i++)
            {
                Component component = objects[i] as Component;
                if (component == null)
                    continue;

                GameObject go = component.gameObject;
                if (go == null || !go.scene.IsValid())
                    continue;

                found = true;
                int id = component.GetInstanceID();

                if (!ReportedObjects.Add(id))
                    continue;

                log("[TCD Graphics Probe] COMPONENT: " + fullTypeName);
                log("  GameObject: " + go.name);
                log("  ActiveSelf: " + go.activeSelf + "; ActiveInHierarchy: " + go.activeInHierarchy);
                log("  Path: " + BuildPath(go.transform));

                for (int p = 0; p < properties.Length; p++)
                    LogProperty(component, properties[p], log);

                DumpRelevantChildren(go.transform, log);
            }

            return found;
        }

        private static Type FindLoadedType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

            for (int i = 0; i < assemblies.Length; i++)
            {
                try
                {
                    Type type = assemblies[i].GetType(fullName, false);
                    if (type != null)
                        return type;
                }
                catch
                {
                    // Ignore assemblies that cannot resolve a requested type.
                }
            }

            return null;
        }

        private static void LogProperty(Component component, string propertyName, Action<string> log)
        {
            try
            {
                PropertyInfo property = component.GetType().GetProperty(
                    propertyName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                if (property == null)
                {
                    log("  Property " + propertyName + ": <not exposed>");
                    return;
                }

                object value = property.GetValue(component, null);
                string description = value == null ? "null" : value.ToString();

                Component valueComponent = value as Component;
                GameObject valueObject = value as GameObject;

                if (valueComponent != null)
                    description = valueComponent.gameObject.name + " [" + BuildPath(valueComponent.transform) + "]";
                else if (valueObject != null)
                    description = valueObject.name + " [" + BuildPath(valueObject.transform) + "]";

                log("  " + propertyName + ": " + description);
            }
            catch (Exception ex)
            {
                log("  " + propertyName + ": <read failed: " + ex.GetType().Name + ">");
            }
        }

        private static void DumpRelevantChildren(Transform root, Action<string> log)
        {
            if (root == null)
                return;

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            int reported = 0;

            for (int i = 0; i < children.Length; i++)
            {
                Transform child = children[i];
                if (child == null)
                    continue;

                string name = child.name ?? string.Empty;
                string lower = name.ToLowerInvariant();

                bool relevant =
                    lower.Contains("graphic") ||
                    lower.Contains("render") ||
                    lower.Contains("quality") ||
                    lower.Contains("shadow") ||
                    lower.Contains("foveat") ||
                    lower.Contains("setting") ||
                    lower.Contains("prefer") ||
                    lower.Contains("grid") ||
                    lower.Contains("page");

                if (!relevant)
                    continue;

                log("  UI node: " + BuildPath(child) +
                    " [activeSelf=" + child.gameObject.activeSelf + "]");
                reported++;

                if (reported >= 80)
                {
                    log("  UI node list capped at 80 matching objects.");
                    break;
                }
            }

            if (reported == 0)
                log("  No Graphics/Settings-named descendants were found under this controller.");
        }

        private static string BuildPath(Transform transform)
        {
            List<string> parts = new List<string>();
            Transform current = transform;

            while (current != null)
            {
                parts.Add(current.name ?? "(unnamed)");
                current = current.parent;
            }

            parts.Reverse();
            return string.Join("/", parts.ToArray());
        }
    }
}
