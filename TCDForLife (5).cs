using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using BoneLib;
using BoneLib.BoneMenu;
using Il2CppSLZ.Marrow;
using Il2CppSLZ.Marrow.Data;
using Il2CppSLZ.Marrow.Combat;
using Il2CppSLZ.Marrow.PuppetMasta;
using Il2CppSLZ.Marrow.Pool;
using Il2CppSLZ.Marrow.Warehouse;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(TCDForLife.TCDForLifeMod), "TCD FOR LIFE", "2.4.0", "TCD")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace TCDForLife
{
    internal enum SpawnCategory
    {
        Guns, Melee, NPCs, Vehicles, Gadgets, Money, Props, Misc
    }

    internal enum HandGunType
    {
        Pistol, Shotgun, Rifle
    }

    internal sealed class SpawnEntry
    {
        public string Title { get; private set; }
        public string Barcode { get; private set; }
        public string SourceName { get; private set; }
        public SpawnCategory Category { get; private set; }

        public SpawnEntry(string title, string barcode, string sourceName, SpawnCategory category)
        {
            Title = title;
            Barcode = barcode;
            SourceName = sourceName;
            Category = category;
        }
    }

    public class TCDForLifeMod : MelonMod
    {
        private static bool godModeEnabled;
        private static bool flightEnabled;
        private static float flightSpeed = 3f;
        private static bool hasWaypoint;
        private static Vector3 waypointPosition;
        private bool flightErrorLogged;

        private static bool fingerGunEnabled;
        private static HandGunType fingerGunMode = HandGunType.Pistol;
        private static float gunFireRate = 10f;

        private float nextLeftShot;
        private float nextRightShot;

        private readonly List<GameObject> tracers = new List<GameObject>();
        private readonly List<float> tracerExpiry = new List<float>();
        private static Material tracerMaterial;

        private static readonly List<SpawnEntry> spawnEntries = new List<SpawnEntry>();
        private static readonly Queue<string> spawnQueue = new Queue<string>();

        private static int queuedSpawnCount;
        private const int SpawnBatchPerFixedUpdate = 2;
        private const int SpawnPageSize = 20;
        private const int MaximumQueuedSpawns = 10000;
        private bool spawnPagesBuilt;

        public override void OnInitializeMelon()
        {
            CreateMainMenu();
            InstallGodModeHooks();
            LoggerInstance.Msg("TCD FOR LIFE 2.4 initialized.");
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            hasWaypoint = false;
            LoggerInstance.Msg("TCD: Waypoint cleared for new level.");
        }

        private void CreateMainMenu()
        {
            // Only this page is registered under BoneLib's root. Every feature is nested below it.
            Page main = Page.Root.CreatePage("TCD FOR LIFE", Color.white);

            Page playerPage = main.CreatePage("Player Features", Color.white);
            CreatePlayerPage(playerPage);

            Page movementPage = main.CreatePage("Movement Features", Color.cyan);
            CreateMovementPage(movementPage);

            Page fingerGunPage = main.CreatePage("Finger Gun", Color.yellow);
            CreateFingerGunPage(fingerGunPage);

            Page weaponPage = main.CreatePage("Weapon Features", Color.yellow);
            CreateWeaponPage(weaponPage);

            Page spawnPage = main.CreatePage("Spawn Mod", Color.green);
            CreateSpawnPage(spawnPage);

            main.CreateFunction("About", Color.white, ShowInfo);
        }

        private void CreateFingerGunPage(Page page)
        {
            page.CreateBool("Enable Finger Gun", Color.green, false, value =>
            {
                fingerGunEnabled = value;
                nextLeftShot = 0f;
                nextRightShot = 0f;
                LoggerInstance.Msg(value
                    ? "Finger Gun ON. Point your controller, hold grip and squeeze trigger."
                    : "Finger Gun OFF.");
            });

            page.CreateFunction("Select Pistol - Both Hands", Color.white, () =>
            {
                fingerGunMode = HandGunType.Pistol;
                LoggerInstance.Msg("Finger Gun mode selected: Pistol.");
            });

            page.CreateFunction("Select Shotgun - Both Hands", Color.white, () =>
            {
                fingerGunMode = HandGunType.Shotgun;
                LoggerInstance.Msg("Finger Gun mode selected: Shotgun.");
            });

            page.CreateFunction("Select Rifle - Both Hands", Color.white, () =>
            {
                fingerGunMode = HandGunType.Rifle;
                LoggerInstance.Msg("Finger Gun mode selected: Rifle.");
            });

            page.CreateFunction("Fire Rate +1", Color.white, () =>
            {
                gunFireRate = Mathf.Clamp(gunFireRate + 1f, 1f, 30f);
                LoggerInstance.Msg("Finger Gun fire rate: " + gunFireRate.ToString("0") + " shots/sec");
            });

            page.CreateFunction("Fire Rate -1", Color.white, () =>
            {
                gunFireRate = Mathf.Clamp(gunFireRate - 1f, 1f, 30f);
                LoggerInstance.Msg("Finger Gun fire rate: " + gunFireRate.ToString("0") + " shots/sec");
            });

            page.CreateFunction("Reset Fire Rate (10)", Color.white, () =>
            {
                gunFireRate = 10f;
                LoggerInstance.Msg("Finger Gun fire rate reset to 10 shots/sec.");
            });

            page.CreateFunction("Controls: point, hold Grip + Trigger", Color.gray, () => { });
            page.CreateFunction("Both hands use the selected firing mode", Color.gray, () => { });
            page.CreateFunction("NPC damage + visible tracers", Color.gray, () => { });
        }

        private void UpdateFingerGun()
        {
            RigManager rig = Player.RigManager;
            if (rig == null || rig.controllerRig == null)
                return;

            ControllerRig controllers = rig.controllerRig;
            if (controllers.leftController == null || controllers.rightController == null)
                return;

            float now = Time.time;
            float delay = 1f / Mathf.Clamp(gunFireRate, 1f, 30f);

            bool leftGrip = controllers.leftController.GetGripForce() > 0.5f;
            bool rightGrip = controllers.rightController.GetGripForce() > 0.5f;

            // Use both the digital and analog trigger readings for controller compatibility.
            bool leftTrigger = controllers.leftController.GetPrimaryInteractionButton() ||
                               controllers.leftController.GetPrimaryInteractionButtonAxis() > 0.5f;
            bool rightTrigger = controllers.rightController.GetPrimaryInteractionButton() ||
                                controllers.rightController.GetPrimaryInteractionButtonAxis() > 0.5f;

            if (leftGrip && leftTrigger && now >= nextLeftShot)
            {
                FireFingerGun(controllers.leftController.transform);
                nextLeftShot = now + delay;
            }

            if (rightGrip && rightTrigger && now >= nextRightShot)
            {
                FireFingerGun(controllers.rightController.transform);
                nextRightShot = now + delay;
            }
        }

        private void FireFingerGun(Transform hand)
        {
            if (hand == null)
                return;

            Vector3 muzzle = hand.position + hand.forward * 0.18f;

            if (fingerGunMode == HandGunType.Shotgun)
            {
                // Eight short-range pellets with a spread pattern.
                for (int i = 0; i < 8; i++)
                {
                    Vector3 direction = hand.forward +
                        hand.right * UnityEngine.Random.Range(-0.10f, 0.10f) +
                        hand.up * UnityEngine.Random.Range(-0.10f, 0.10f);

                    FireHitscan(muzzle, direction, 8f, 35f, new Color(1f, 0.55f, 0.15f));
                }
            }
            else if (fingerGunMode == HandGunType.Rifle)
            {
                FireHitscan(muzzle, hand.forward, 14f, 120f, new Color(0.3f, 0.9f, 1f));
            }
            else
            {
                FireHitscan(muzzle, hand.forward, 24f, 80f, new Color(1f, 0.9f, 0.25f));
            }
        }

        private void FireHitscan(Vector3 origin, Vector3 direction, float damage, float range, Color tracerColor)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return;

            direction.Normalize();
            Vector3 end = origin + direction * range;
            RaycastHit[] hits = Physics.RaycastAll(
                origin,
                direction,
                range,
                ~0,
                QueryTriggerInteraction.Ignore);

            // RaycastAll is not distance-sorted. Sort first, then ignore the player's
            // own colliders so the shot can reach an NPC instead of hitting the hand/body.
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            RigManager playerRig = Player.RigManager;
            PhysicsRig playerPhysicsRig = Player.PhysicsRig;

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider == null || IsPlayerCollider(hit.collider, playerRig, playerPhysicsRig))
                    continue;

                end = hit.point;
                ApplyNpcDamage(hit, origin, direction, damage);
                break;
            }

            CreateTracer(origin, end, tracerColor);
        }

        private bool IsPlayerCollider(Collider collider, RigManager playerRig, PhysicsRig playerPhysicsRig)
        {
            if (collider == null)
                return true;

            Transform hitTransform = collider.transform;
            if (hitTransform == null)
                return false;

            if (playerRig != null &&
                (hitTransform == playerRig.transform || hitTransform.IsChildOf(playerRig.transform)))
                return true;

            if (playerPhysicsRig != null &&
                (hitTransform == playerPhysicsRig.transform || hitTransform.IsChildOf(playerPhysicsRig.transform)))
                return true;

            return false;
        }

        private void ApplyNpcDamage(RaycastHit hit, Vector3 origin, Vector3 direction, float damage)
        {
            if (hit.collider == null)
                return;

            try
            {
                BehaviourBaseNav target = hit.collider.GetComponentInParent<BehaviourBaseNav>();
                if (target == null || target.health == null || target.puppetMaster == null)
                    return;

                int muscleIndex = -1;
                if (hit.rigidbody != null)
                    muscleIndex = target.puppetMaster.GetMuscleIndex(hit.rigidbody);

                if (muscleIndex < 0)
                    muscleIndex = target.puppetMaster.GetMuscleIndex(hit.collider.transform);

                if (muscleIndex < 0)
                    return;

                Attack attack = new Attack();
                attack.damage = damage;
                attack.origin = origin;
                attack.direction = direction;
                attack.normal = hit.normal;
                attack.collider = hit.collider;
                attack.attackType = AttackType.Piercing;

                target.health.TakeDamage(muscleIndex, attack);
            }
            catch (Exception ex)
            {
                LoggerInstance.Warning("Finger Gun NPC damage failed: " + ex.Message);
            }
        }

        private void CreateTracer(Vector3 start, Vector3 end, Color color)
        {
            GameObject tracerObject = new GameObject("TCD Finger Gun Tracer");
            LineRenderer line = tracerObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = 0.012f;
            line.endWidth = 0.003f;
            line.startColor = color;
            line.endColor = color;

            if (tracerMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null)
                    shader = Shader.Find("Unlit/Color");
                if (shader != null)
                    tracerMaterial = new Material(shader);
            }

            if (tracerMaterial != null)
                line.sharedMaterial = tracerMaterial;

            line.SetPosition(0, start);
            line.SetPosition(1, end);

            tracers.Add(tracerObject);
            tracerExpiry.Add(Time.time + 0.06f);
        }

        private void CleanupTracers()
        {
            for (int i = tracers.Count - 1; i >= 0; i--)
            {
                if (tracers[i] == null || Time.time >= tracerExpiry[i])
                {
                    if (tracers[i] != null)
                        UnityEngine.Object.Destroy(tracers[i]);

                    tracers.RemoveAt(i);
                    tracerExpiry.RemoveAt(i);
                }
            }
        }

        private void CreatePlayerPage(Page page)
        {
            page.CreateBool("God Mode", Color.green, false, value =>
            {
                godModeEnabled = value;
                LoggerInstance.Msg("TCD God Mode: " + (value ? "ON" : "OFF"));
            });
        }

        private void CreateMovementPage(Page page)
        {
            page.CreateBool("Joystick Flight", Color.cyan, false, value =>
            {
                flightEnabled = value;
                flightErrorLogged = false;
                LoggerInstance.Msg("TCD Flight: " + (value ? "ON" : "OFF"));
            });

            page.CreateFunction("Flight Speed +0.5", Color.white, () => ChangeFlightSpeed(0.5f));
            page.CreateFunction("Flight Speed -0.5", Color.white, () => ChangeFlightSpeed(-0.5f));
            page.CreateFunction("Reset Flight Speed", Color.white, ResetFlightSpeed);
            page.CreateFunction("Save Waypoint", Color.magenta, SaveWaypoint);
            page.CreateFunction("Teleport to Waypoint", Color.magenta, TeleportToWaypoint);
        }

        private void CreateWeaponPage(Page page)
        {
            page.CreateBool("Infinite Ammo (placeholder)", Color.white, false, value =>
                LogNotImplemented("Infinite Ammo", value));

            page.CreateBool("Infinite Magazines (placeholder)", Color.white, false, value =>
                LogNotImplemented("Infinite Magazines", value));

            page.CreateBool("Rapid Fire (placeholder)", Color.white, false, value =>
                LogNotImplemented("Rapid Fire", value));

            page.CreateBool("Rainbow Bullet Tracers (placeholder)", Color.white, false, value =>
                LogNotImplemented("Rainbow Bullet Tracers", value));
        }

        private void CreateSpawnPage(Page page)
        {
            page.CreateFunction("Load Spawn Catalogue", Color.white, () =>
            {
                LoadSpawnCatalogue();
                if (spawnEntries.Count > 0)
                    CreateCategoryPages(page);
            });

            page.CreateFunction("Show Spawn Queue Count", Color.white, () =>
                LoggerInstance.Msg("TCD spawn queue contains " + queuedSpawnCount + " object(s)."));

            page.CreateFunction("Clear Spawn Queue", Color.red, ClearSpawnQueue);
        }

        private void LoadSpawnCatalogue()
        {
            try
            {
                spawnEntries.Clear();

                AssetWarehouse warehouse = AssetWarehouse.Instance;

                if (warehouse == null)
                {
                    LoggerInstance.Warning("TCD Spawn: AssetWarehouse is not ready.");
                    return;
                }

                Il2CppSystem.Collections.Generic.List<SpawnableCrate> crates =
                    warehouse.GetCrates<SpawnableCrate>();

                if (crates == null)
                    return;

                for (int i = 0; i < crates.Count; i++)
                {
                    SpawnableCrate crate = crates[i];

                    if (crate == null || crate.Barcode == null ||
                        string.IsNullOrEmpty(crate.Barcode.ID))
                        continue;

                    string title = string.IsNullOrEmpty(crate.Title)
                        ? crate.Barcode.ID
                        : crate.Title;

                    string source = crate.Pallet == null
                        ? "Unknown Pallet"
                        : crate.Pallet.Title;

                    SpawnCategory category =
                        Categorize(title, crate.Barcode.ID, crate.Tags);

                    spawnEntries.Add(new SpawnEntry(
                        title, crate.Barcode.ID, source, category));
                }

                LoggerInstance.Msg("TCD Spawn: loaded " + spawnEntries.Count + " objects.");
            }
            catch (Exception ex)
            {
                LoggerInstance.Error("TCD Spawn catalogue failed: " + ex);
            }
        }

        private static SpawnCategory Categorize(
            string title,
            string barcode,
            Il2CppSystem.Collections.Generic.List<string> tags)
        {
            string text = (title + " " + barcode).ToLowerInvariant();

            if (tags != null)
            {
                for (int i = 0; i < tags.Count; i++)
                    text += " " + tags[i].ToLowerInvariant();
            }

            if (ContainsAny(text, "money", "cash", "coin", "credit"))
                return SpawnCategory.Money;

            if (ContainsAny(text, "npc", "enemy", "nullbody", "ford", "avatar", "agent", "zombie"))
                return SpawnCategory.NPCs;

            if (ContainsAny(text, "vehicle", "car", "truck", "jeep", "quad", "hover"))
                return SpawnCategory.Vehicles;

            if (ContainsAny(text, "gun", "pistol", "rifle", "shotgun", "smg", "revolver", "weapon", "firearm"))
                return SpawnCategory.Guns;

            if (ContainsAny(text, "melee", "sword", "knife", "bat", "axe", "hammer", "crowbar"))
                return SpawnCategory.Melee;

            if (ContainsAny(text, "gadget", "tool", "device", "utility", "spawn gun", "grappler"))
                return SpawnCategory.Gadgets;

            if (ContainsAny(text, "prop", "crate", "barrel", "chair", "table", "box", "object"))
                return SpawnCategory.Props;

            return SpawnCategory.Misc;
        }

        private static bool ContainsAny(string text, params string[] words)
        {
            for (int i = 0; i < words.Length; i++)
                if (text.Contains(words[i]))
                    return true;

            return false;
        }

        private void CreateCategoryPages(Page spawnPage)
        {
            if (spawnEntries.Count == 0)
            {
                LoggerInstance.Warning("TCD Spawn: catalogue is empty. Load it first.");
                return;
            }

            if (spawnPagesBuilt)
            {
                LoggerInstance.Warning("TCD Spawn: category pages already exist in this menu session.");
                return;
            }

            Page categoriesPage = spawnPage.CreatePage("Browse Categories", Color.green);

            CreateCategoryPage(categoriesPage, SpawnCategory.Guns);
            CreateCategoryPage(categoriesPage, SpawnCategory.Melee);
            CreateCategoryPage(categoriesPage, SpawnCategory.NPCs);
            CreateCategoryPage(categoriesPage, SpawnCategory.Vehicles);
            CreateCategoryPage(categoriesPage, SpawnCategory.Gadgets);
            CreateCategoryPage(categoriesPage, SpawnCategory.Money);
            CreateCategoryPage(categoriesPage, SpawnCategory.Props);
            CreateCategoryPage(categoriesPage, SpawnCategory.Misc);

            spawnPagesBuilt = true;
        }

        private void CreateCategoryPage(Page root, SpawnCategory category)
        {
            int count = 0;
            for (int i = 0; i < spawnEntries.Count; i++)
                if (spawnEntries[i].Category == category)
                    count++;

            Page categoryPage = root.CreatePage(category + " (" + count + ")", Color.white);
            int pageNumber = 0;
            int itemOnPage = 0;
            Page itemPage = null;

            for (int i = 0; i < spawnEntries.Count; i++)
            {
                SpawnEntry entry = spawnEntries[i];
                if (entry.Category != category)
                    continue;

                if (itemPage == null || itemOnPage >= SpawnPageSize)
                {
                    pageNumber++;
                    itemOnPage = 0;
                    itemPage = categoryPage.CreatePage("Page " + pageNumber, Color.white);
                }

                itemOnPage++;
                Page amountPage = itemPage.CreatePage(entry.Title, Color.white);
                CreateAmountPage(amountPage, entry);
            }

            if (count == 0)
                categoryPage.CreateFunction("No matching objects", Color.gray, () => { });
        }

        private void CreateAmountPage(Page page, SpawnEntry entry)
        {
            page.CreateFunction("Source: " + entry.SourceName, Color.gray, () => { });
            page.CreateFunction("Spawn 1", Color.green, () => QueueSpawn(entry, 1));
            page.CreateFunction("Spawn 10", Color.green, () => QueueSpawn(entry, 10));
            page.CreateFunction("Spawn 20", Color.green, () => QueueSpawn(entry, 20));
            page.CreateFunction("Spawn 50", Color.green, () => QueueSpawn(entry, 50));
            page.CreateFunction("Spawn 1,000", Color.yellow, () => QueueSpawn(entry, 1000));
            page.CreateFunction("Spawn 10,000", Color.red, () => QueueSpawn(entry, 10000));
        }

        private void QueueSpawn(SpawnEntry entry, int amount)
        {
            if (entry == null || string.IsNullOrEmpty(entry.Barcode))
                return;

            if (queuedSpawnCount + amount > MaximumQueuedSpawns)
            {
                LoggerInstance.Warning("TCD Spawn: queue limit is 10,000 objects.");
                return;
            }

            for (int i = 0; i < amount; i++)
                spawnQueue.Enqueue(entry.Barcode);

            queuedSpawnCount += amount;

            LoggerInstance.Msg("TCD Spawn: queued " + amount + " x " + entry.Title);
        }

        private void ClearSpawnQueue()
        {
            spawnQueue.Clear();
            queuedSpawnCount = 0;
            LoggerInstance.Msg("TCD Spawn: queue cleared.");
        }

        private void ProcessSpawnQueue()
        {
            if (spawnQueue.Count == 0)
                return;

            Camera camera = Camera.main;
            if (camera == null)
                return;

            int processed = 0;

            while (processed < SpawnBatchPerFixedUpdate && spawnQueue.Count > 0)
            {
                string barcode = spawnQueue.Dequeue();
                queuedSpawnCount--;

                try
                {
                    Spawnable spawnable = new Spawnable
                    {
                        crateRef = new SpawnableCrateReference(barcode),
                        policyData = null
                    };

                    AssetSpawner.Register(spawnable);

                    Il2CppSystem.Nullable<Vector3> scale =
                        new Il2CppSystem.Nullable<Vector3>(Vector3.one);
                    scale.hasValue = false;

                    Il2CppSystem.Nullable<int> groupId =
                        new Il2CppSystem.Nullable<int>(0);
                    groupId.hasValue = false;

                    Vector3 position =
                        camera.transform.position +
                        camera.transform.forward.normalized * 2.5f;

                    AssetSpawner.Spawn(
                        spawnable,
                        position,
                        camera.transform.rotation,
                        scale,
                        null,
                        false,
                        groupId,
                        null,
                        null);
                }
                catch (Exception ex)
                {
                    LoggerInstance.Error("TCD Spawn failed: " + ex.Message);
                    ClearSpawnQueue();
                    return;
                }

                processed++;
            }
        }

        private void InstallGodModeHooks()
        {
            try
            {
                MethodInfo prefixMethod = typeof(TCDForLifeMod).GetMethod(
                    nameof(GodModePrefix),
                    BindingFlags.Static | BindingFlags.Public);

                HarmonyMethod prefix = new HarmonyMethod(prefixMethod);

                PatchDamageMethod("TAKEDAMAGE", prefix);
                PatchDamageMethod("ApplyKillDamage", prefix);
            }
            catch (Exception ex)
            {
                LoggerInstance.Error("TCD God Mode hook setup failed: " + ex);
            }
        }

        private void PatchDamageMethod(string methodName, HarmonyMethod prefix)
        {
            MethodInfo target = AccessTools.Method(typeof(Player_Health), methodName);

            if (target == null)
            {
                LoggerInstance.Warning("Could not find Player_Health." + methodName);
                return;
            }

            try
            {
                HarmonyInstance.Patch(target, prefix, null, null, null, null);
                LoggerInstance.Msg("God Mode hook installed: " + methodName);
            }
            catch (Exception ex)
            {
                LoggerInstance.Error("Could not patch " + methodName + ": " + ex);
            }
        }

        public static bool GodModePrefix()
        {
            return !godModeEnabled;
        }

        public override void OnFixedUpdate()
        {
            ProcessSpawnQueue();
            CleanupTracers();

            if (fingerGunEnabled)
            {
                try
                {
                    UpdateFingerGun();
                }
                catch (Exception ex)
                {
                    fingerGunEnabled = false;
                    LoggerInstance.Error("TCD Finger Gun error: " + ex);
                }
            }

            if (!flightEnabled)
                return;

            try
            {
                UpdateFlight();
            }
            catch (Exception ex)
            {
                flightEnabled = false;

                if (!flightErrorLogged)
                {
                    flightErrorLogged = true;
                    LoggerInstance.Error("Flight stopped: " + ex);
                }
            }
        }

        private void UpdateFlight()
        {
            RigManager rigManager = Player.RigManager;
            PhysicsRig physicsRig = Player.PhysicsRig;

            if (rigManager == null || physicsRig == null)
                return;

            ControllerRig controllers = rigManager.controllerRig;

            if (controllers == null ||
                controllers.leftController == null ||
                controllers.rightController == null)
                return;

            Camera camera = Camera.main;

            if (camera == null || physicsRig.selfRbs == null)
                return;

            Vector2 movement = controllers.leftController.GetThumbStickAxis();
            Vector2 heightInput = controllers.rightController.GetThumbStickAxis();

            if (movement.magnitude < 0.2f)
                movement = Vector2.zero;

            float vertical = heightInput.y;

            if (Mathf.Abs(vertical) < 0.2f)
                vertical = 0f;

            Vector3 forward = camera.transform.forward;
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.001f)
                return;

            forward.Normalize();

            Vector3 right = camera.transform.right;
            right.y = 0f;
            right.Normalize();

            Vector3 velocity = Vector3.ClampMagnitude(
                forward * movement.y +
                right * movement.x +
                Vector3.up * vertical,
                1f) * flightSpeed;

            var bodies = physicsRig.selfRbs.GetEnumerator();

            while (bodies.MoveNext())
            {
                Rigidbody body = bodies.Current;

                if (body != null && !body.isKinematic)
                    body.velocity = velocity;
            }
        }

        private void ChangeFlightSpeed(float amount)
        {
            flightSpeed = Mathf.Clamp(flightSpeed + amount, 0.5f, 10f);
            LoggerInstance.Msg("TCD Flight Speed: " + flightSpeed.ToString("0.0"));
        }

        private void ResetFlightSpeed()
        {
            flightSpeed = 3f;
            LoggerInstance.Msg("TCD Flight Speed reset to 3.0");
        }

        private void SaveWaypoint()
        {
            PhysicsRig physicsRig = Player.PhysicsRig;

            if (physicsRig == null || physicsRig.rbFeet == null)
            {
                LoggerInstance.Warning("Cannot save waypoint: player feet unavailable.");
                return;
            }

            waypointPosition = physicsRig.rbFeet.position;
            hasWaypoint = true;

            LoggerInstance.Msg("TCD Waypoint saved: " + waypointPosition);
        }

        private void TeleportToWaypoint()
        {
            if (!hasWaypoint)
            {
                LoggerInstance.Warning("No waypoint has been saved in this level.");
                return;
            }

            RigManager rigManager = Player.RigManager;

            if (rigManager == null)
                return;

            try
            {
                bool success = rigManager.Teleport(waypointPosition, false);

                if (success)
                    LoggerInstance.Msg("TCD: Teleported to saved waypoint.");
                else
                    LoggerInstance.Warning("Waypoint teleport failed.");
            }
            catch (Exception ex)
            {
                LoggerInstance.Error("Waypoint teleport error: " + ex);
            }
        }

        private void LogNotImplemented(string feature, bool enabled)
        {
            LoggerInstance.Warning(feature + " is currently a placeholder.");
        }

        private void ShowInfo()
        {
            LoggerInstance.Msg("==============================");
            LoggerInstance.Msg("TCD FOR LIFE 2.4");
            LoggerInstance.Msg("Finger Gun: grip + trigger, Pistol / Shotgun / Rifle hitscan modes");
            LoggerInstance.Msg("Flight and Waypoints: retained");
            LoggerInstance.Msg("Spawn Catalogue: retained");
            LoggerInstance.Msg("==============================");
        }
    }
}
