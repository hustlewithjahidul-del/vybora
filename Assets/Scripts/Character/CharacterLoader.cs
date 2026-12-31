using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Vybora.Core;
using Vybora.Player;

namespace Vybora.Character
{
    /// <summary>
    /// Loads the active player avatar at runtime. Attempts to load a saved Neural4D GLB
    /// using glTFast (when installed) and validates scale/materials/skeleton compatibility.
    /// Automatically falls back to the articulated VYBORA default character when offline
    /// or when a generated GLB cannot be loaded/animated.
    /// </summary>
    public class CharacterLoader : MonoBehaviour
    {
        [SerializeField] private Transform avatarRoot;
        [SerializeField] private PlayerAnimation playerAnimation;
        [SerializeField] private float targetHeightMeters = 1.78f;

        public bool IsUsingCustomAvatar { get; private set; }
        public string ActiveAvatarStatus { get; private set; } = "Default VYBORA Avatar";

        private void Awake()
        {
            if (avatarRoot == null)
            {
                Transform existing = transform.Find("AvatarVisual");
                avatarRoot = existing != null ? existing : transform;
            }
            if (playerAnimation == null) playerAnimation = GetComponent<PlayerAnimation>();
        }

        private async void Start()
        {
            string savedPath = GameManager.Instance != null ? GameManager.Instance.ActiveAvatarGlbPath : string.Empty;
            if (!string.IsNullOrEmpty(savedPath) && File.Exists(savedPath))
            {
                bool loaded = await TryLoadCustomGlbAsync(savedPath);
                if (!loaded)
                {
                    UseFallbackAvatar("Custom GLB incompatible or failed to load; using fallback avatar.");
                }
            }
            else
            {
                UseFallbackAvatar("Default VYBORA Avatar");
            }
        }

        public async Task<bool> TryLoadCustomGlbAsync(string filePath)
        {
            ModelValidationReport report = ModelValidator.ValidateGlbFile(filePath);
            if (!report.IsValid)
            {
                Debug.LogWarning($"[CharacterLoader] GLB validation failed: {report.Message}");
                return false;
            }

            try
            {
                // Use glTFast dynamically if package com.unity.cloud.gltfast is present in project
                Type gltfType = Type.GetType("GLTFast.GltfImport, glTFast");
                if (gltfType == null)
                {
                    Debug.LogWarning("[CharacterLoader] glTFast runtime package not compiled in; keeping default articulated avatar.");
                    return false;
                }

                object gltfInstance = Activator.CreateInstance(gltfType);
                var loadMethod = gltfType.GetMethod("Load", new[] { typeof(string) });
                if (loadMethod == null) return false;

                string uri = new Uri(filePath).AbsoluteUri;
                var loadTask = (Task<bool>)loadMethod.Invoke(gltfInstance, new object[] { uri });
                bool ok = await loadTask;
                if (!ok) return false;

                ClearAvatarChildren();
                var holder = new GameObject("CustomAvatarGLB");
                holder.transform.SetParent(avatarRoot, false);

                var instMethod = gltfType.GetMethod("InstantiateMainSceneAsync", new[] { typeof(Transform) });
                if (instMethod == null) return false;

                var instTask = (Task<bool>)instMethod.Invoke(gltfInstance, new object[] { holder.transform });
                bool instantiated = await instTask;
                if (!instantiated)
                {
                    Destroy(holder);
                    return false;
                }

                NormalizeModelScaleAndGround(holder.transform, targetHeightMeters);
                Animator anim = holder.GetComponentInChildren<Animator>();
                playerAnimation?.BindAvatar(holder.transform, anim);

                IsUsingCustomAvatar = true;
                ActiveAvatarStatus = report.HasSkinOrRig ? "Custom Neural4D Avatar (Rigged)" : "Custom Neural4D Avatar (Procedural Move)";
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[CharacterLoader] Failed loading GLB '{filePath}': {ex.Message}");
                return false;
            }
        }

        public void UseFallbackAvatar(string reason)
        {
            IsUsingCustomAvatar = false;
            ActiveAvatarStatus = reason;

            // Only build primitive fallback if AvatarVisual has no children yet
            if (avatarRoot.childCount == 0)
            {
                BuildArticulatedFallbackAvatar(avatarRoot);
            }
            Animator anim = avatarRoot.GetComponentInChildren<Animator>();
            playerAnimation?.BindAvatar(avatarRoot, anim);
        }

        private void ClearAvatarChildren()
        {
            for (int i = avatarRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(avatarRoot.GetChild(i).gameObject);
            }
        }

        private static void NormalizeModelScaleAndGround(Transform model, float desiredHeight)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers == null || renderers.Length == 0) return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            if (bounds.size.y > 0.05f)
            {
                float scale = desiredHeight / bounds.size.y;
                model.localScale *= Mathf.Clamp(scale, 0.05f, 20f);
            }

            // Recompute bounds to place feet flush on Y=0
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }
            float yOffset = model.parent.position.y - bounds.min.y;
            model.position += new Vector3(0f, yOffset, 0f);
        }

        public static GameObject BuildArticulatedFallbackAvatar(Transform parent)
        {
            var root = new GameObject("DefaultAvatar");
            root.transform.SetParent(parent, false);

            Material skinMat = MakeMat(new Color(0.84f, 0.66f, 0.54f), 0.25f);
            Material jacketMat = MakeMat(new Color(0.11f, 0.27f, 0.44f), 0.35f);
            Material pantsMat = MakeMat(new Color(0.15f, 0.17f, 0.20f), 0.25f);
            Material hairMat = MakeMat(new Color(0.12f, 0.09f, 0.07f), 0.2f);
            Material shoeMat = MakeMat(new Color(0.92f, 0.92f, 0.94f), 0.4f);

            var torso = CreatePart(PrimitiveType.Capsule, "Torso", root.transform, new Vector3(0f, 1.12f, 0f), new Vector3(0.42f, 0.38f, 0.26f), jacketMat);
            CreatePart(PrimitiveType.Sphere, "Head", torso.transform, new Vector3(0f, 1.18f, 0f), new Vector3(0.56f, 0.68f, 0.85f), skinMat);
            CreatePart(PrimitiveType.Sphere, "Hair", torso.transform, new Vector3(0f, 1.32f, -0.08f), new Vector3(0.58f, 0.42f, 0.82f), hairMat);

            var lArmPivot = new GameObject("LeftArmPivot").transform;
            lArmPivot.SetParent(root.transform, false);
            lArmPivot.localPosition = new Vector3(-0.27f, 1.35f, 0f);
            CreatePart(PrimitiveType.Capsule, "LeftArm", lArmPivot, new Vector3(0f, -0.26f, 0f), new Vector3(0.12f, 0.28f, 0.12f), jacketMat);
            CreatePart(PrimitiveType.Sphere, "LeftHand", lArmPivot, new Vector3(0f, -0.52f, 0f), new Vector3(0.10f, 0.10f, 0.10f), skinMat);

            var rArmPivot = new GameObject("RightArmPivot").transform;
            rArmPivot.SetParent(root.transform, false);
            rArmPivot.localPosition = new Vector3(0.27f, 1.35f, 0f);
            CreatePart(PrimitiveType.Capsule, "RightArm", rArmPivot, new Vector3(0f, -0.26f, 0f), new Vector3(0.12f, 0.28f, 0.12f), jacketMat);
            CreatePart(PrimitiveType.Sphere, "RightHand", rArmPivot, new Vector3(0f, -0.52f, 0f), new Vector3(0.10f, 0.10f, 0.10f), skinMat);

            var lLegPivot = new GameObject("LeftLegPivot").transform;
            lLegPivot.SetParent(root.transform, false);
            lLegPivot.localPosition = new Vector3(-0.11f, 0.84f, 0f);
            CreatePart(PrimitiveType.Capsule, "LeftLeg", lLegPivot, new Vector3(0f, -0.38f, 0f), new Vector3(0.15f, 0.40f, 0.15f), pantsMat);
            CreatePart(PrimitiveType.Cube, "LeftShoe", lLegPivot, new Vector3(0f, -0.78f, 0.06f), new Vector3(0.13f, 0.08f, 0.24f), shoeMat);

            var rLegPivot = new GameObject("RightLegPivot").transform;
            rLegPivot.SetParent(root.transform, false);
            rLegPivot.localPosition = new Vector3(0.11f, 0.84f, 0f);
            CreatePart(PrimitiveType.Capsule, "RightLeg", rLegPivot, new Vector3(0f, -0.38f, 0f), new Vector3(0.15f, 0.40f, 0.15f), pantsMat);
            CreatePart(PrimitiveType.Cube, "RightShoe", rLegPivot, new Vector3(0f, -0.78f, 0.06f), new Vector3(0.13f, 0.08f, 0.24f), shoeMat);

            return root;
        }

        private static GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        private static Material MakeMat(Color color, float smoothness)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            else m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }
    }
}
