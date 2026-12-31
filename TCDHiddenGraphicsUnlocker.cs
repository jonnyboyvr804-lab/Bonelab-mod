using System;
using System.Collections.Generic;
using UnityEngine;

namespace TCDForLife
{
    /// <summary>
    /// Narrow, best-effort unlocker for an already-loaded Graphics UI object.
    ///
    /// It does NOT create a graphics menu. It only activates GameObjects whose
    /// names contain "Graphics" AND whose hierarchy is under Preferences,
    /// Options, or Settings. No other menu branches are intentionally changed.
    ///
    /// Call Tick() from TCDForLifeMod.OnUpdate().
    /// </summary>
    internal static class TCDHiddenGraphicsUnlocker
    {
        private const float ScanIntervalSeconds = 2f;
        private const float ScanWindowSeconds = 30f;

        private static bool started;
        private static bool finished;
        private static float nextScanTime;
        private static float scanDeadline;

        public static void Tick(Action<string> log)
        {
            if (finished || log == null)
                return;

            float now = Time.unscaledTime;

            if (!started)
            {
                started = true;
                nextScanTime = now;
                scanDeadline = now + ScanWindowSeconds;
            }

            if (now < nextScanTime)
                return;

            nextScanTime = now + ScanIntervalSeconds;

            try
            {
                int matchingObjects = 0;
                int activatedObjects = 0;

                // FindObjectsOfTypeAll also includes inactive objects. We filter
                // to live scene objects so prefab assets are not modified.
                foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
                {
                    if (candidate == null)
                        continue;

                    if (!candidate.scene.IsValid())
                        continue;

                    string objectName = candidate.name ?? string.Empty;
                    if (objectName.IndexOf("graphics", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    string hierarchyPath = BuildHierarchyPath(candidate.transform);
                    if (!IsInsideSettingsHierarchy(hierarchyPath))
                        continue;

                    matchingObjects++;

                    if (!candidate.activeSelf)
                    {
                        candidate.SetActive(true);
                        activatedObjects++;
                        log("[TCD Graphics Only] Activated: " + hierarchyPath);
                    }
                }

                if (matchingObjects > 0)
                {
                    finished = true;
                    log("[TCD Graphics Only] Found " + matchingObjects +
                        " Graphics-named object(s) under Preferences/Options/Settings. " +
                        "Activated " + activatedObjects + ". No other menu branch was targeted.");
                    return;
                }

                if (now >= scanDeadline)
                {
                    finished = true;
                    log("[TCD Graphics Only] No live Graphics-named object was found under " +
                        "Preferences/Options/Settings. Nothing was changed. The hidden page may " +
                        "be gated by a separate game flag, named differently, or absent from this build.");
                }
            }
            catch (Exception ex)
            {
                finished = true;
                log("[TCD Graphics Only] Scan stopped safely: " + ex);
            }
        }

        private static bool IsInsideSettingsHierarchy(string path)
        {
            return path.IndexOf("preferences", StringComparison.OrdinalIgnoreCase) >= 0
                || path.IndexOf("options", StringComparison.OrdinalIgnoreCase) >= 0
                || path.IndexOf("settings", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string BuildHierarchyPath(Transform transform)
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
