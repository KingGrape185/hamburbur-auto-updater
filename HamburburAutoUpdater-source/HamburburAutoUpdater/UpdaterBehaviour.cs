using System;
using System.Collections;
using System.IO;
using hamburbur.Managers;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace HamburburAutoUpdater;

public sealed class UpdaterBehaviour : MonoBehaviour
{
    private const float AutoCheckIntervalSeconds = 6f * 60f * 60f;
    private const float FirstCheckDelaySeconds   = 15f;

    private const string NotificationSource = "<color=#FF9F1C>Hamburbur Updater</color>";

    public static UpdaterBehaviour Instance { get; private set; }

    public bool AutoUpdate { get; set; }

    private bool  isBusy;
    private float nextAutoCheckTime;

    private void Awake()
    {
        Instance          = this;
        nextAutoCheckTime = Time.unscaledTime + FirstCheckDelaySeconds;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (!AutoUpdate || isBusy)
            return;

        if (Time.unscaledTime < nextAutoCheckTime)
            return;

        nextAutoCheckTime = Time.unscaledTime + AutoCheckIntervalSeconds;

        StartCheck(false);
    }

    public void StartCheck(bool manual)
    {
        if (isBusy)
        {
            if (manual)
                Notify("An update check is already running.");

            return;
        }

        StartCoroutine(CheckRoutine(manual));
    }

    private IEnumerator CheckRoutine(bool manual)
    {
        isBusy = true;

        if (manual)
            Notify("Checking GitHub for the latest hamburbur release...");

        GitHubRelease release = null;
        string        error   = null;

        yield return FetchLatestRelease(value => release = value, value => error = value);

        if (release == null)
        {
            Notify("Could not read the GitHub releases. " + error);

            isBusy = false;

            yield break;
        }

        GitHubAsset asset = ModUpdater.FindAsset(release);
        Version     latest = ModUpdater.ParseVersion(release.tag_name);

        if (asset == null || latest == null)
        {
            Notify($"Release {release.tag_name} has no usable hamburbur.dll.");

            isBusy = false;

            yield break;
        }

        string installedRaw     = ModUpdater.ReadInstalledVersion();
        Version installed       = ModUpdater.ParseVersion(installedRaw);
        string  targetPath      = ModUpdater.GetInstalledAssemblyPath();

        if (targetPath == null)
        {
            Notify("Could not find the installed hamburbur.dll.");

            isBusy = false;

            yield break;
        }

        if (installed != null && latest <= installed)
        {
            if (manual)
                Notify($"hamburbur is up to date. Installed {installed}, latest {latest}.");

            isBusy = false;

            yield break;
        }

        if (installed == null && ModUpdater.MatchesDigest(targetPath, asset.digest))
        {
            if (manual)
                Notify($"hamburbur is up to date. Latest {latest} is already installed.");

            isBusy = false;

            yield break;
        }

        if (string.IsNullOrEmpty(asset.browser_download_url))
        {
            Notify($"Release {release.tag_name} has no download link.");

            isBusy = false;

            yield break;
        }

        string downloadedPath = Path.Combine(ModUpdater.GetCacheDirectory(), Constants.ReleaseAssetName);

        Notify($"hamburbur {release.tag_name} found. Downloading...");

        string downloadError = null;

        yield return DownloadAsset(asset.browser_download_url, downloadedPath, value => downloadError = value);

        if (downloadError != null)
        {
            Notify("Download failed. " + downloadError);

            isBusy = false;

            yield break;
        }

        if (!ModUpdater.LooksLikeAssembly(downloadedPath, out string fileError))
        {
            Notify("Download failed. " + fileError);
            ModUpdater.DeleteCachedDownload(downloadedPath);

            isBusy = false;

            yield break;
        }

        if (!string.IsNullOrEmpty(asset.digest) && !ModUpdater.MatchesDigest(downloadedPath, asset.digest))
        {
            Notify("Download failed. The file does not match the release checksum.");
            ModUpdater.DeleteCachedDownload(downloadedPath);

            isBusy = false;

            yield break;
        }

        InstallOutcome outcome = ModUpdater.TryInstall(downloadedPath, targetPath, out string message);

        Notify($"hamburbur {release.tag_name}: {message}");

        if (outcome == InstallOutcome.Installed)
            ModUpdater.DeleteCachedDownload(downloadedPath);

        isBusy = false;
    }

    private static IEnumerator FetchLatestRelease(Action<GitHubRelease> onSuccess, Action<string> onError)
    {
        using UnityWebRequest request = UnityWebRequest.Get(Constants.LatestReleaseUrl);

        request.SetRequestHeader("User-Agent", "HamburburAutoUpdater/" + Constants.Version);
        request.SetRequestHeader("Accept", "application/vnd.github+json");
        request.timeout = 20;

        yield return request.SendWebRequest();

        if (request.responseCode != 200)
        {
            onError?.Invoke($"GitHub returned HTTP {request.responseCode}. {request.error}");

            yield break;
        }

        GitHubRelease release = null;

        try
        {
            release = JsonUtility.FromJson<GitHubRelease>(request.downloadHandler.text);
        }
        catch (Exception exception)
        {
            Debug.LogError($"[{Constants.Name}] Could not parse the release JSON: {exception}");
        }

        if (release == null || string.IsNullOrEmpty(release.tag_name))
        {
            onError?.Invoke("The release data was empty.");

            yield break;
        }

        onSuccess?.Invoke(release);
    }

    private static IEnumerator DownloadAsset(string url, string path, Action<string> onError)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path) ?? path);

        if (File.Exists(path))
            File.Delete(path);

        using UnityWebRequest request = UnityWebRequest.Get(url);
        DownloadHandlerFile  handler = new(path);

        handler.removeFileOnAbort = true;
        request.downloadHandler  = handler;
        request.SetRequestHeader("User-Agent", "HamburburAutoUpdater/" + Constants.Version);
        request.timeout = 300;

        yield return request.SendWebRequest();

        if (request.responseCode != 200 || !File.Exists(path))
            onError?.Invoke($"GitHub returned HTTP {request.responseCode}. {request.error}");
    }

    private static void Notify(string message)
    {
        Debug.Log($"[{Constants.Name}] {message}");

        try
        {
            NotificationManager.SendNotification(NotificationSource, message, 8f, false, false);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[{Constants.Name}] Could not show a notification: {exception.Message}");
        }
    }
}
