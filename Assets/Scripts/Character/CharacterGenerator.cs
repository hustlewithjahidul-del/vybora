using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Vybora.Core;

namespace Vybora.Character
{
    public enum AvatarGenStatus
    {
        Idle,
        ValidatingImage,
        Uploading,
        Queued,
        Processing,
        Downloading,
        ValidatingModel,
        Ready,
        Failed
    }

    [Serializable]
    public class BackendCreateTaskResponse
    {
        public string task_id;
        public string status;
        public string file_id;
        public int credits_used;
        public string error;
    }

    [Serializable]
    public class BackendTaskStatusResponse
    {
        public string task_id;
        public string status;
        public string model_url;
        public string thumbnail_url;
        public string model_uuid;
        public float progress;
        public string error;
    }

    /// <summary>
    /// Client for VYBORA's secure avatar-generation backend (which proxies Neural4D OpenAPI v1).
    /// SECURITY: No Neural4D API keys are ever stored or sent from the Android application.
    /// </summary>
    public class CharacterGenerator : MonoBehaviour
    {
        public const long MaxImageBytes = 10 * 1024 * 1024; // 10 MB

        [Header("Polling Settings")]
        [SerializeField] private float pollIntervalSeconds = 5f;
        [SerializeField] private float maxWaitSeconds = 360f;
        [SerializeField] private int maxNetworkRetries = 3;

        public AvatarGenStatus Status { get; private set; } = AvatarGenStatus.Idle;
        public float Progress { get; private set; }
        public string StatusMessage { get; private set; } = "Select a clear front-facing photo (JPG or PNG).";
        public string LastTaskId { get; private set; } = string.Empty;
        public string LastGeneratedGlbPath { get; private set; } = string.Empty;
        public Texture2D PreviewTexture { get; private set; }

        public event Action<AvatarGenStatus, float, string> OnStatusChanged;
        public event Action<string> OnModelReady;

        private byte[] _selectedImageBytes;
        private string _selectedImageName = "avatar.jpg";
        private string _selectedContentType = "image/jpeg";
        private Coroutine _activeRoutine;

        public bool SelectImageFromPath(string filePath, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                error = "Selected image file does not exist.";
                return false;
            }

            byte[] data = File.ReadAllBytes(filePath);
            return SetSelectedImage(data, Path.GetFileName(filePath), out error);
        }

        public bool SetSelectedImage(byte[] imageBytes, string fileName, out string error)
        {
            error = string.Empty;
            SetStatus(AvatarGenStatus.ValidatingImage, 0.05f, "Validating photograph...");

            if (!ValidateImageBytes(imageBytes, fileName, out string mime, out error))
            {
                SetStatus(AvatarGenStatus.Failed, 0f, error);
                return false;
            }

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(imageBytes))
            {
                Destroy(tex);
                error = "Could not decode image data. Please pick a valid JPG or PNG.";
                SetStatus(AvatarGenStatus.Failed, 0f, error);
                return false;
            }

            if (tex.width < 256 || tex.height < 256)
            {
                Destroy(tex);
                error = "Image resolution must be at least 256x256 pixels.";
                SetStatus(AvatarGenStatus.Failed, 0f, error);
                return false;
            }

            if (PreviewTexture != null) Destroy(PreviewTexture);
            PreviewTexture = tex;
            _selectedImageBytes = imageBytes;
            _selectedImageName = string.IsNullOrEmpty(fileName) ? "avatar.jpg" : fileName;
            _selectedContentType = mime;

            SetStatus(AvatarGenStatus.Idle, 0.1f, $"Photo ready ({tex.width}x{tex.height}, {imageBytes.Length / 1024} KB).");
            return true;
        }

        public void StartGeneration()
        {
            if (_selectedImageBytes == null || _selectedImageBytes.Length == 0)
            {
                SetStatus(AvatarGenStatus.Failed, 0f, "Please select a JPG or PNG photograph first.");
                return;
            }

            string baseUrl = GameManager.Instance != null ? GameManager.Instance.BackendBaseUrl : string.Empty;
            if (string.IsNullOrWhiteSpace(baseUrl) || baseUrl.Contains("example.com"))
            {
                SetStatus(AvatarGenStatus.Failed, 0f,
                    "Backend URL not configured. Set your VYBORA backend URL in Settings or use the Default Avatar offline.");
                return;
            }

            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(GenerateWorkflowRoutine(baseUrl.TrimEnd('/')));
        }

        public void RetryLastTask()
        {
            string baseUrl = GameManager.Instance != null ? GameManager.Instance.BackendBaseUrl : string.Empty;
            if (!string.IsNullOrEmpty(LastTaskId) && !string.IsNullOrWhiteSpace(baseUrl) && !baseUrl.Contains("example.com"))
            {
                if (_activeRoutine != null) StopCoroutine(_activeRoutine);
                _activeRoutine = StartCoroutine(PollAndDownloadRoutine(baseUrl.TrimEnd('/'), LastTaskId));
            }
            else
            {
                StartGeneration();
            }
        }

        public void UseFallbackAvatar()
        {
            LastGeneratedGlbPath = string.Empty;
            SaveManager.Instance?.SaveAvatarReference("default_fallback", string.Empty);
            SetStatus(AvatarGenStatus.Ready, 1f, "Default VYBORA avatar selected (offline ready).");
            OnModelReady?.Invoke(string.Empty);
        }

        /// <summary>
        /// Opens Android's system photo picker using ACTION_GET_CONTENT/OPEN_DOCUMENT intent.
        /// In Editor/desktop builds, looks for a local sample image or notifies the user.
        /// </summary>
        public void OpenSystemPhotoPicker()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.OPEN_DOCUMENT");
                intent.Call<AndroidJavaObject>("addCategory", "android.intent.category.OPENABLE");
                intent.Call<AndroidJavaObject>("setType", "image/*");
                string[] mimeTypes = { "image/jpeg", "image/png" };
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.MIME_TYPES", mimeTypes);
                activity.Call("startActivityForResult", intent, 9042);
                SetStatus(AvatarGenStatus.Idle, 0f, "Choose a JPG or PNG portrait from your device.");
            }
            catch (Exception ex)
            {
                SetStatus(AvatarGenStatus.Failed, 0f, $"Could not open Android photo picker: {ex.Message}");
            }
#else
            string samplePath = Path.Combine(Application.persistentDataPath, "sample_avatar.jpg");
            if (File.Exists(samplePath))
            {
                SelectImageFromPath(samplePath, out _);
            }
            else
            {
                SetStatus(AvatarGenStatus.Idle, 0f,
                    $"Place a JPG/PNG at '{samplePath}' to test in Editor, or use Android device photo picker.");
            }
#endif
        }

        private IEnumerator GenerateWorkflowRoutine(string baseUrl)
        {
            // Step 1: Upload image securely to VYBORA backend -> Neural4D POST /openapi/v1/files + /3dmodels/generations
            SetStatus(AvatarGenStatus.Uploading, 0.15f, "Uploading photograph to VYBORA server...");

            var form = new WWWForm();
            form.AddBinaryData("image", _selectedImageBytes, _selectedImageName, _selectedContentType);

            BackendCreateTaskResponse created = null;
            string lastError = null;

            for (int attempt = 1; attempt <= maxNetworkRetries; attempt++)
            {
                using var req = UnityWebRequest.Post($"{baseUrl}/api/v1/avatar/generate", form);
                req.timeout = 90;
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    SetStatus(AvatarGenStatus.Uploading, Mathf.Lerp(0.15f, 0.30f, req.uploadProgress),
                        $"Uploading photo... {Mathf.RoundToInt(req.uploadProgress * 100f)}%");
                    yield return null;
                }

                if (req.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        created = JsonUtility.FromJson<BackendCreateTaskResponse>(req.downloadHandler.text);
                        break;
                    }
                    catch (Exception ex)
                    {
                        lastError = $"Invalid server response: {ex.Message}";
                    }
                }
                else
                {
                    lastError = $"Upload failed ({req.responseCode}): {req.error}";
                }

                if (attempt < maxNetworkRetries) yield return new WaitForSeconds(2f * attempt);
            }

            if (created == null || string.IsNullOrEmpty(created.task_id))
            {
                SetStatus(AvatarGenStatus.Failed, 0f, created?.error ?? lastError ?? "Failed to start avatar generation.");
                yield break;
            }

            LastTaskId = created.task_id;
            SetStatus(AvatarGenStatus.Queued, 0.35f, $"Task queued ({LastTaskId}). Generating 3D character...");
            yield return PollAndDownloadRoutine(baseUrl, LastTaskId);
        }

        private IEnumerator PollAndDownloadRoutine(string baseUrl, string taskId)
        {
            float elapsed = 0f;
            string modelUrl = string.Empty;

            while (elapsed < maxWaitSeconds)
            {
                yield return new WaitForSeconds(pollIntervalSeconds);
                elapsed += pollIntervalSeconds;

                string escapedId = UnityWebRequest.EscapeURL(taskId);
                using var req = UnityWebRequest.Get($"{baseUrl}/api/v1/avatar/status/{escapedId}");
                req.timeout = 30;
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    SetStatus(AvatarGenStatus.Processing, 0.45f, "Temporary network hiccup, retrying status check...");
                    continue;
                }

                BackendTaskStatusResponse info;
                try
                {
                    info = JsonUtility.FromJson<BackendTaskStatusResponse>(req.downloadHandler.text);
                }
                catch
                {
                    continue;
                }

                if (info == null) continue;

                if (info.status == "succeeded")
                {
                    modelUrl = info.model_url;
                    break;
                }

                if (info.status == "failed")
                {
                    SetStatus(AvatarGenStatus.Failed, 0f, info.error ?? "3D character generation failed.");
                    yield break;
                }

                float pct = Mathf.Lerp(0.35f, 0.78f, Mathf.Clamp01(elapsed / 180f));
                AvatarGenStatus phase = info.status == "queued" ? AvatarGenStatus.Queued : AvatarGenStatus.Processing;
                SetStatus(phase, pct, $"Neural4D status: {info.status} ({Mathf.RoundToInt(elapsed)}s)...");
            }

            if (string.IsNullOrEmpty(modelUrl))
            {
                SetStatus(AvatarGenStatus.Failed, 0f, "Generation timed out. Tap Retry to resume polling this task.");
                yield break;
            }

            string downloadUrl = modelUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? modelUrl
                : $"{baseUrl}{modelUrl}";

            SetStatus(AvatarGenStatus.Downloading, 0.82f, "Downloading 3D character GLB...");
            using var dlReq = UnityWebRequest.Get(downloadUrl);
            dlReq.timeout = 120;
            var dlOp = dlReq.SendWebRequest();
            while (!dlOp.isDone)
            {
                SetStatus(AvatarGenStatus.Downloading, Mathf.Lerp(0.82f, 0.94f, dlReq.downloadProgress),
                    $"Downloading model... {Mathf.RoundToInt(dlReq.downloadProgress * 100f)}%");
                yield return null;
            }

            if (dlReq.result != UnityWebRequest.Result.Success)
            {
                SetStatus(AvatarGenStatus.Failed, 0f, $"GLB download failed: {dlReq.error}");
                yield break;
            }

            SetStatus(AvatarGenStatus.ValidatingModel, 0.96f, "Validating GLB format and rigging compatibility...");
            byte[] glbBytes = dlReq.downloadHandler.data;
            ModelValidationReport report = ModelValidator.ValidateGlbBytes(glbBytes);
            if (!report.IsValid)
            {
                SetStatus(AvatarGenStatus.Failed, 0f, $"Generated model failed validation: {report.Message}");
                yield break;
            }

            string avatarDir = Path.Combine(Application.persistentDataPath, "Avatars");
            Directory.CreateDirectory(avatarDir);
            string glbPath = Path.Combine(avatarDir, $"{taskId}.glb");
            File.WriteAllBytes(glbPath, glbBytes);

            LastGeneratedGlbPath = glbPath;
            SaveManager.Instance?.SaveAvatarReference(taskId, glbPath);

            string rigNote = report.HasSkinOrRig
                ? "Rig detected."
                : "Static mesh detected; using compatible animation wrapper/fallback.";
            SetStatus(AvatarGenStatus.Ready, 1f, $"Avatar saved ({glbBytes.Length / 1024} KB). {rigNote}");
            OnModelReady?.Invoke(glbPath);
            _activeRoutine = null;
        }

        public static bool ValidateImageBytes(byte[] bytes, string fileName, out string contentType, out string error)
        {
            contentType = string.Empty;
            error = string.Empty;

            if (bytes == null || bytes.Length < 12)
            {
                error = "Selected file is empty or corrupted.";
                return false;
            }

            if (bytes.Length > MaxImageBytes)
            {
                error = "Photograph exceeds 10 MB limit.";
                return false;
            }

            string ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
            bool isJpegMagic = bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
            bool isPngMagic = bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;

            if ((ext == ".jpg" || ext == ".jpeg") && isJpegMagic)
            {
                contentType = "image/jpeg";
                return true;
            }
            if (ext == ".png" && isPngMagic)
            {
                contentType = "image/png";
                return true;
            }
            if (isJpegMagic)
            {
                contentType = "image/jpeg";
                return true;
            }
            if (isPngMagic)
            {
                contentType = "image/png";
                return true;
            }

            error = "Only valid JPG, JPEG, and PNG photographs are supported.";
            return false;
        }

        private void SetStatus(AvatarGenStatus status, float progress, string message)
        {
            Status = status;
            Progress = Mathf.Clamp01(progress);
            StatusMessage = message;
            OnStatusChanged?.Invoke(status, Progress, message);
        }
    }
}
