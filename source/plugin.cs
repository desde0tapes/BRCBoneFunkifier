using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Reptile;
using UnityEngine;

namespace BRCBoneFunkifier
{
    [BepInPlugin("com.desdezerotapes.brcbonefunkifier", "BRC Bone Funkifier", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        // The config entries
        public static ConfigEntry<bool> ModEnabled;
        public static ConfigEntry<float> HeadScale;
        public static ConfigEntry<float> HandLScale;
        public static ConfigEntry<float> HandRScale;
        public static ConfigEntry<float> FootLScale;
        public static ConfigEntry<float> FootRScale;

        private void Awake()
        {
            // Bind the config files
            ModEnabled = Config.Bind(
                "General",
                "Enable Bone Funkifier",
                false,
                "If true, enables bone scaling for head, hands, and feet."
            );

            HeadScale = Config.Bind(
                "Scaling",
                "Head Scale",
                1.0f,
                "Scale multiplier for the head bone."
            );

            HandLScale = Config.Bind(
                "Scaling",
                "Hand Left Scale",
                1.0f,
                "Scale multiplier for the left hand bone (handl)."
            );

            HandRScale = Config.Bind(
                "Scaling",
                "Hand Right Scale",
                1.0f,
                "Scale multiplier for the right hand bone (handr)."
            );

            FootLScale = Config.Bind(
                "Scaling",
                "Foot Left Scale",
                1.0f,
                "Scale multiplier for the left foot bone (footl)."
            );

            FootRScale = Config.Bind(
                "Scaling",
                "Foot Right Scale",
                1.0f,
                "Scale multiplier for the right foot bone (footr)."
            );

            // Initialize and apply Harmony patches
            var harmony = new Harmony("com.desdezerotapes.brcbonefunkifier");
            harmony.PatchAll();

            Logger.LogInfo($"Plugin com.desdezerotapes.brcbonefunkifier is loaded!");
        }
    }

    // Inject our custom controller into the Player when they spawn
    [HarmonyPatch(typeof(Player), "Awake")]
    public class PlayerAwakePatch
    {
        [HarmonyPostfix]
        public static void Postfix(Player __instance)
        {
            if (__instance.gameObject.GetComponent<BoneFunkifierBehavior>() == null)
            {
                __instance.gameObject.AddComponent<BoneFunkifierBehavior>();
            }
        }
    }

    // Notifies our Behavior to update its bone references when swapping characters
    [HarmonyPatch(typeof(Player), "SetCharacter")]
    public class PlayerSetCharacterPatch
    {
        [HarmonyPostfix]
        public static void Postfix(Player __instance)
        {
            var behavior = __instance.gameObject.GetComponent<BoneFunkifierBehavior>();
            if (behavior != null)
            {
                behavior.RefreshBones();
            }
        }
    }

    // Custom Component that applies bone scaling every frame when enabled
    [DefaultExecutionOrder(-50)]
    public class BoneFunkifierBehavior : MonoBehaviour
    {
        private Player player;
        private Animator anim;
        private Dictionary<Transform, Vector3> baseScales = new Dictionary<Transform, Vector3>();

        private Transform headBone;
        private Transform handLBone;
        private Transform handRbone;
        private Transform footLBone;
        private Transform footRbone;

        private bool wasEnabledLastFrame = false;

        void Start()
        {
            player = GetComponent<Player>();
            RefreshBones();
        }

        public void RefreshBones()
        {
            ResetScales();

            anim = GetComponentInChildren<Animator>(false);
            baseScales.Clear();
            headBone = null;
            handLBone = null;
            handRbone = null;
            footLBone = null;
            footRbone = null;

            if (anim != null)
            {
                Transform root = anim.transform;
                headBone = FindChildRecursive(root, "head");
                handLBone = FindChildRecursive(root, "handl");
                handRbone = FindChildRecursive(root, "handr");
                footLBone = FindChildRecursive(root, "footl");
                footRbone = FindChildRecursive(root, "footr");

                if (headBone != null) baseScales[headBone] = headBone.localScale;
                if (handLBone != null) baseScales[handLBone] = handLBone.localScale;
                if (handRbone != null) baseScales[handRbone] = handRbone.localScale;
                if (footLBone != null) baseScales[footLBone] = footLBone.localScale;
                if (footRbone != null) baseScales[footRbone] = footRbone.localScale;
            }
        }

        private Transform FindChildRecursive(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    return child;

                Transform found = FindChildRecursive(child, name);
                if (found != null)
                    return found;
            }
            return null;
        }

        void LateUpdate()
        {
            // Restrict alterations strictly to the local player (ignores online multiplayer folks, NPCs, and AI)
            if (WorldHandler.instance == null || WorldHandler.instance.GetCurrentPlayer() != player)
            {
                if (wasEnabledLastFrame)
                {
                    ResetScales();
                    wasEnabledLastFrame = false;
                }
                return;
            }

            if (!Plugin.ModEnabled.Value)
            {
                if (wasEnabledLastFrame)
                {
                    ResetScales();
                    wasEnabledLastFrame = false;
                }
                return;
            }

            wasEnabledLastFrame = true;

            if (anim == null || !anim.isActiveAndEnabled)
            {
                RefreshBones();
            }

            ApplyScale(headBone, Plugin.HeadScale.Value);
            ApplyScale(handLBone, Plugin.HandLScale.Value);
            ApplyScale(handRbone, Plugin.HandRScale.Value);
            ApplyScale(footLBone, Plugin.FootLScale.Value);
            ApplyScale(footRbone, Plugin.FootRScale.Value);
        }

        private void ApplyScale(Transform bone, float scaleValue)
        {
            if (bone == null) return;

            if (!baseScales.ContainsKey(bone))
            {
                baseScales[bone] = bone.localScale;
            }

            Vector3 baseScale = baseScales[bone];
            bone.localScale = baseScale * scaleValue;
        }

        private void ResetScales()
        {
            foreach (var kvp in baseScales)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.localScale = kvp.Value;
                }
            }
        }
    }
}