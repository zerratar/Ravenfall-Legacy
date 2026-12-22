using Assets.Scripts.Overlay;
using Newtonsoft.Json;
using RavenNest.Models.TcpApi;
using Shinobytes.IO;
using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

public class GameUpdater : MonoBehaviour
{
    public string CheckUpdateUri = "https://localhost:5001/";

    [SerializeField] private TextMeshProUGUI versionText;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private GameProgressBar progressBar;

    /// <summary>
    /// Optional UI Toolkit replacement for the screen above. When assigned, all status, version and
    /// progress output goes here instead of the uGUI fields, which stay wired and working so this
    /// can be reverted by clearing the field. See docs/ui-toolkit-migration.md.
    /// </summary>
    [SerializeField] private MonoBehaviour uiToolkitScreen;

    private Shinobytes.UI.IUpdateScreen toolkitScreen;
    private bool toolkitScreenResolved;

    private Shinobytes.UI.IUpdateScreen ToolkitScreen
    {
        get
        {
            if (!toolkitScreenResolved)
            {
                toolkitScreen = uiToolkitScreen as Shinobytes.UI.IUpdateScreen;
                toolkitScreenResolved = true;
            }
            return toolkitScreen;
        }
    }

    private void SetStatus(string value)
    {
        var screen = ToolkitScreen;
        if (screen != null)
        {
            screen.Status = value;
            return;
        }
        if (label) label.text = value;
    }

    private void SetVersion(string value)
    {
        var screen = ToolkitScreen;
        if (screen != null)
        {
            screen.Version = value;
            return;
        }
        if (versionText) versionText.text = value;
    }

    /// <summary>
    /// Shows or hides the progress bar entirely. On the legacy path this toggles the GameObject,
    /// which is what the original code did.
    /// </summary>
    private void SetProgressVisible(bool value)
    {
        var screen = ToolkitScreen;
        if (screen != null)
        {
            screen.ProgressVisible = value;
            return;
        }
        if (progressBar) progressBar.gameObject.SetActive(value);
    }

    /// <summary>
    /// Legacy GameProgressBar had a separate flag for whether the percentage text is drawn. The
    /// UI Toolkit screen always draws it, so there the equivalent is simply making the bar visible.
    /// </summary>
    private void SetProgressDisplay(bool value)
    {
        var screen = ToolkitScreen;
        if (screen != null)
        {
            screen.ProgressVisible = value;
            return;
        }
        if (progressBar) progressBar.displayProgress = value;
    }

    private void SetProgress(float value)
    {
        var screen = ToolkitScreen;
        if (screen != null)
        {
            screen.Progress = value;
            return;
        }
        if (progressBar) progressBar.Progress = value;
    }

    public bool EditorOnlyStartAsOverlay;

    private GameUpdateHandler gameUpdater;
    private UpdateResult updateResult;
    private bool startingPatcher = false;
    private bool patcherBlocked;
    private Process patcher;
    private float patcherCheckAt;
    private bool loadingScene;
    private int lastAcceptedVersion;

    [NonSerialized] public static bool UpdateWasSkipped;

    private void Awake()
    {
        // Guarded on neither UI directly: SetVersion routes to whichever screen is present, and
        // guarding on the legacy field meant removing the old Canvas would silently stop the
        // version from ever being set.
        SetVersion("VERSION " + Ravenfall.Version);
    }

    private void Start()
    {
        //#if UNITY_STANDALONE_LINUX
        //        Overlay.IsGame = true;
        //        UnityEngine.SceneManagement.SceneManager.LoadScene(1);
        //        UpdateWasSkipped = true;
        //        return;
        //#endif

        // a new updater that came with the last update, waiting in updater\
        if (!Application.isEditor) UpdaterSwap.Apply();

        var args = System.Environment.GetCommandLineArgs();
        var startupArgs = args.Select(x => x.ToLower().Replace("-", "").Trim()).ToArray();

        var forceUpdate = startupArgs.Any(x => x.Contains("forceupdate") || x.Contains("reinstall"));
        var skipUpdate = startupArgs.Any(x => x.Contains("skipupdate") || x.Contains("noupdate"));

        UpdateWasSkipped = skipUpdate;

        this.lastAcceptedVersion = PlayerPrefs.GetInt(CodeOfConductController.CoCLastAcceptedVersion_SettingsName, CodeOfConductController.CoCLastAcceptedVersion_DefaultValue);

        SetProgressVisible(false);

        if (Application.isEditor)
        {
            Shinobytes.Debug.Log("Starting game using args: " + string.Join(",", args) + ", (IsEditor=True)");
            Overlay.IsGame = !EditorOnlyStartAsOverlay;
            StartUpdate(startupArgs, forceUpdate, false, skipUpdate);
        }
        else
        {
            Shinobytes.Debug.Log("Starting game using args: " + string.Join(",", args));
            StartUpdate(startupArgs, forceUpdate, true, skipUpdate);
        }
    }

    private async void StartUpdate(string[] args, bool forceUpdate, bool checkIfGame, bool skipUpdate)
    {
        try
        {
            if (checkIfGame)
            {
                Overlay.IsGame = await CheckIfGameAsync(args);
            }

            updateResult = UpdateResult.CheckingForUpdate;

            // a download the game started in the background (BackgroundUpdate) carries on here, its progress on
            // this screen, instead of a second one fighting it over the same file
            var early = BackgroundUpdate.TakeOver();
            if (early.Download != null && !skipUpdate)
            {
                Shinobytes.Debug.Log("Finishing the update download started in the background.");
                gameUpdater = early.Handler;
                if (await early.Download)
                {
                    updateResult = UpdateResult.Success;
                    return;
                }
            }

            Shinobytes.Debug.Log("Checking for updates: " + CheckUpdateUri);
            gameUpdater = new GameUpdateHandler(CheckUpdateUri);

            if (skipUpdate)
            {
                Shinobytes.Debug.Log("Skipping update check.");
                updateResult = UpdateResult.UpToDate;
                return;
            }

            updateResult = await gameUpdater.UpdateAsync(forceUpdate, lastAcceptedVersion);
        }
        catch (Exception ex)
        {

            Shinobytes.Debug.LogError("Failed to updates! " + ex);
        }
    }

    private async Task<bool> CheckIfGameAsync(string[] args)
    {
        // if we contain the "overlay" argument
        // we should always start as an overlay.

        // if we dont contain it. We should assume we start as a game.
        // However, if there already is an instance running. We will assume it is an overlay as well.

        // Note: Final check could be to see whether or not its possible to connect to the overlay server.
        // if its not possible, we can only assume that the existing one is a game otherwise its an overlay.
        // 

        // We don't do that check for now, so players will have to close down both instances if they f' things up.        

        // the first argument is the game's own path, which may well contain "overlay" (a folder name),
        // so only a separate overlay argument (overlay, -overlay or --overlay) counts
        var isGame = args.Skip(1).All(x => !x.TrimStart('-', '/').Equals("overlay", StringComparison.OrdinalIgnoreCase));
        try
        {
            if (isGame)
            {
                try
                {
                    isGame = System.Diagnostics.Process.GetProcesses().Count(x => x.ProcessName.ToLower().Contains("ravenfall") || x.ProcessName.ToLower().Contains("unity editor")) == 1;
                }
                catch (Exception exc)
                {
                    Shinobytes.Debug.LogError("CheckIfGameAsync Error: " + exc);
                }

                if (!isGame)
                {
                    var canConnectToServer = await OverlayClient.TestServerAvailabilityAsync();
                    // finally, check 
                    // if we can't connect to a server, assume the game is not running.

                    isGame = !canConnectToServer;

                }
            }

            return isGame;
        }
        finally
        {
            Shinobytes.Debug.Log("Is Game: " + isGame);
        }
    }

    private void Update()
    {
        if (gameUpdater == null)
        {
            return;
        }

        if (loadingScene)
        {
            return;
        }

        if (versionText)
        {
            SetVersion("VERSION " + Ravenfall.Version);
        }

        if (updateResult != UpdateResult.CheckingForUpdate && !UnityEngine.Application.isEditor && UnityEngine.Debug.isDebugBuild)
        {
            SetStatus(Localization.UI_UPDATE_STARTING);
            loadingScene = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(1);
            return;
        }

        if (updateResult == UpdateResult.CodeOfConductModified)
        {
            loadingScene = true;

            if (Overlay.IsGame)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(3);
                return;
            }


            UnityEngine.SceneManagement.SceneManager.LoadScene(2);
            return;
        }

        if (updateResult == UpdateResult.UpToDate)
        {
            SetStatus(Localization.UI_UPDATE_UP_TO_DATE);

            loadingScene = true;

            if (Overlay.IsGame)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(1);
                return;
            }

            UnityEngine.SceneManagement.SceneManager.LoadScene(2);
            return;
        }

        if (patcherBlocked)
        {
            DisplayError_PatcherBlocked();
            return;
        }

        if (startingPatcher)
        {
            CheckPatcher();
            return;
        }

        if (updateResult == UpdateResult.Failed)
        {
            DisplayError_Generic();
            return;
        }

        if (updateResult == UpdateResult.Failed_NoInternet)
        {
            // display error message on screen
            DisplayError_NoConnection();
            return;
        }

        var progress = gameUpdater.GetDownloadProgress();
        if (progress == null)
        {
            return;
        }

        if (updateResult == UpdateResult.Success)
        {
            StartPatcher();
            return;
        }

        UpdateProgress((double)progress.BytesDownloaded / progress.FileSize);
    }


    private void DisplayError_Generic()
    {
        if (label)
        {
            SetStatus(Localization.UI_UPDATE_ERROR);
            if (Input.GetKeyDown(KeyCode.Space))
            {
                TryOpenLogFolder();
            }
        }
    }

    private static void TryOpenLogFolder()
    {
        try
        {
            var path = System.IO.Path.GetDirectoryName(Application.consoleLogPath);
            System.Diagnostics.Process.Start("explorer.exe", path);
        }
        catch { }
    }

    private void DisplayError_NoConnection()
    {
        if (label)
        {
            SetStatus(Localization.UI_UPDATE_NO_CONNECTION);
        }
    }

    private void UpdateProgress(double progressPercent)
    {

        if (label)
        {
            var updateInfo = gameUpdater.GetUpdateInfo();
            SetStatus(string.Format(System.Globalization.CultureInfo.InvariantCulture, Localization.UI_UPDATE_DOWNLOADING, updateInfo?.Version));
        }

        if (progressBar)
        {
            progressBar.gameObject.SetActive(true);
            SetProgressDisplay(true);
            SetProgress((float)progressPercent);
        }
    }

#if UNITY_STANDALONE_LINUX
    private const string PatcherFile = "update.sh";
#else
    private const string PatcherFile = "RavenWeave.exe";
#endif

    /// <summary>
    ///     The updater is gone or was not allowed to start (Malwarebytes takes RavenWeave.exe away for some players). The
    ///     game closed itself without a word then, at every start.
    /// </summary>
    private void DisplayError_PatcherBlocked()
    {
        SetProgressVisible(false);
        SetStatus(string.Format(System.Globalization.CultureInfo.InvariantCulture, Localization.UI_UPDATE_BLOCKED, PatcherFile, Ravenfall.Version));

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            patcherBlocked = false;
            StartPatcher();
        }
        else if (Input.GetKeyDown(KeyCode.Space))
        {
            Shinobytes.Debug.Log("Playing without the update, the updater could not start.");
            patcherBlocked = false;
            startingPatcher = false;
            UpdateWasSkipped = true;
            updateResult = UpdateResult.UpToDate;
        }
    }

    private void PatcherFailed(string why)
    {
        Shinobytes.Debug.LogWarning(PatcherFile + " " + why + ". Unable to start the patcher.");
        patcher = null;
        patcherBlocked = true;
    }

    /// <summary>
    ///     The updater waits for the game to close, so one that is gone after a moment was stopped by something; only an
    ///     updater that runs gets to close the game.
    /// </summary>
    private void CheckPatcher()
    {
        if (Time.realtimeSinceStartup < patcherCheckAt) return;
        try
        {
            if (patcher != null && patcher.HasExited)
            {
                PatcherFailed("closed right after it started");
                return;
            }
        }
        catch
        {
            // Windows does not say: it did start
        }

        patcherCheckAt = float.MaxValue;
        Application.Quit();
    }

    private void StartPatcher()
    {
        startingPatcher = true;
        patcherCheckAt = float.MaxValue;

        CreateMetaDataFile();

        if (label)
        {
            SetStatus(Localization.UI_UPDATE_INITIALIZING);
        }

        // 2. start patcher
#if UNITY_STANDALONE_LINUX
        // run update.sh script
        if (File.Exists("./update.sh"))
        {
            var updater = new ProcessStartInfo
            {
                FileName = "/bin/bash",
                Arguments = "-c \"setsid ./update.sh &\"",
                WorkingDirectory = Path.GameFolder,
                UseShellExecute = false,
                CreateNoWindow = false
            };
            Process.Start(updater);
        }
        else
        {
            PatcherFailed("could not be found");
            return;
        }
#else
        if (File.Exists(Path.Combine(Path.GameFolder, "RavenWeave.exe")))
        {
            // The full path and the shell, as Mono did by default: CoreCLR looks a bare file name up elsewhere and
            // never uses the shell unless asked, and 0.9.5 is the first CoreCLR game to start the patcher.
            var updater = new ProcessStartInfo
            {
                FileName = Path.Combine(Path.GameFolder, "RavenWeave.exe"),
                WorkingDirectory = Path.GameFolder,
                UseShellExecute = true,
            };

            try
            {
                patcher = Process.Start(updater);
            }
            catch (Exception exc)
            {
                PatcherFailed("could not be started: " + exc.Message);
                return;
            }
        }
        else
        {
            PatcherFailed("could not be found");
            return;
        }
#endif

        // 3. stop unity game, once the updater has shown it keeps running (CheckPatcher)
        patcherCheckAt = Time.realtimeSinceStartup + 1.5f;
    }

    private void KillRavenBot()
    {
        try
        {
            // 1. stop the bot if its running
            var processes = System.Diagnostics.Process.GetProcesses();
            var botProcess = processes.FirstOrDefault(x =>
            {
                if (x.HasExited)
                {
                    return false;
                }
                string name = "";
                try
                {
                    name = x.ProcessName;
                    if (name.IndexOf("ravenbot", StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
                catch
                {
                    // ignored. we dont have read access to all names.
                }
                return false;
            });

            if (botProcess != null)
            {
                TryStopProcess(botProcess);
            }
        }
        catch (Exception exc)
        {
            // Note: one or more processes has been terminated as this was doing a test.
            // does not necessarily have to be ravenbot, but could be anything. Casting 
            // InvalidOperationException: Process has exited or is inaccessible, so the requested information is not available.
            Shinobytes.Debug.LogWarning("Failed to stop local running RavenBot. This can be ignored. Error: " + exc.Message);
        }
    }

    private void TryStopProcess(System.Diagnostics.Process process)
    {
        try
        {
            if (process.HasExited)
            {
                return;
            }

            process.Refresh();
            if (process.HasExited)
            {
                return;
            }

            process.Kill();
        }
        catch
        {
            Shinobytes.Debug.LogError("Failed to stop the ravenbot before running the patcher.");
        }
    }

    private void CreateMetaDataFile()
    {
        var metadata = new MetaData
        {
            Version = Ravenfall.Version
        };
        var metadataContent = JsonConvert.SerializeObject(metadata);
        File.WriteAllText("metadata.json", metadataContent);
    }
}

public class MetaData
{
    public string Version { get; set; }
    public bool IsAlpha => Version?.IndexOf("a", StringComparison.OrdinalIgnoreCase) >= 0;
    public bool IsBeta => Version?.IndexOf("b", StringComparison.OrdinalIgnoreCase) >= 0;
}
public enum UpdateResult
{
    None,
    UpToDate,
    CodeOfConductModified,
    Success,
    Failed_NoInternet,
    Failed,
    CheckingForUpdate
}
public class GameUpdateHandler
{
    private readonly object mutex = new object();
    private readonly string host;
    private readonly string version;
    private DownloadProgress lastDownloadProgress;
    private UpdateData latestUpdate;
    private HttpClient webClient;
    public GameUpdateHandler(string host)
    {
        this.host = host;
        version = Ravenfall.Version;
        if (!this.host.EndsWith("/")) this.host += "/";

        var handler = new HttpClientHandler();
        handler.CookieContainer = new System.Net.CookieContainer();
        handler.ServerCertificateCustomValidationCallback = (a, b, c, d) => true;
        webClient = new HttpClient(handler);
    }

    public async Task<UpdateResult> UpdateAsync(bool forceUpdate = false, int lastAcceptedCoCVersion = -1)
    {
        Shinobytes.Debug.Log("Downloading update information.");
        latestUpdate = await DownloadUpdateInfoAsync();
        if (latestUpdate == null)
        {
            Shinobytes.Debug.LogError("Updating failed, no response from server.");
            return UpdateResult.Failed_NoInternet;
        }

        var coc = latestUpdate.CodeOfConduct;
        if (coc != null && lastAcceptedCoCVersion != coc.Revision)
        {
            if (Application.isEditor || coc.VisibleInClient)
            {
                CodeOfConductController.CodeOfConduct = coc;

                Shinobytes.Debug.Log("New Code of Conduct available.");
                return UpdateResult.CodeOfConductModified;
            }
        }

        if (GameVersion.GetApplicationVersion() >= latestUpdate.GetVersion() && !forceUpdate)
        {
            Shinobytes.Debug.Log("Client is up to date.");
            return UpdateResult.UpToDate;
        }

        // downloaded in the background already (BackgroundUpdate): straight to the patcher
        if (IsDownloaded(latestUpdate))
        {
            Shinobytes.Debug.Log("Update " + latestUpdate.Version + " was downloaded already.");
            return UpdateResult.Success;
        }

        Shinobytes.Debug.Log("Downloading update " + latestUpdate.DownloadUrl + "..."); ;
        if (await DownloadAsync(latestUpdate))
        {
            Shinobytes.Debug.Log("Update downloaded successfully."); ;
            return UpdateResult.Success;
        }


        return UpdateResult.Failed;
    }

    public DownloadProgress GetDownloadProgress()
    {
        lock (mutex)
        {
            return lastDownloadProgress;
        }
    }

    private const string ReadyFile = "update/ready.json";

    /// <summary>
    /// Downloads the update's file into update/ and notes it as complete (update/ready.json: version, file and size),
    /// so a restart can go straight to the patcher (BackgroundUpdate, the update screen).
    /// </summary>
    public async Task<bool> DownloadAsync(UpdateData update)
    {
        if (update == null || string.IsNullOrEmpty(update.DownloadUrl)) return false;
        try { if (File.Exists(ReadyFile)) File.Delete(ReadyFile); } catch { }
        if (!await DownloadUpdateAsync(update.DownloadUrl, OnDownloadProgressChanged)) return false;
        try
        {
            var path = UpdateFilePath(update);
            var ready = new ReadyUpdate { Version = update.Version, File = update.DownloadUrl.Split('/').LastOrDefault(), Bytes = new System.IO.FileInfo(path).Length };
            File.WriteAllText(ReadyFile, JsonConvert.SerializeObject(ready));
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogWarning("Could not note the update as downloaded: " + exc.Message);
        }
        return true;
    }

    /// <summary>The update's file is in update/ whole: the version and size noted when its download finished.</summary>
    public bool IsDownloaded(UpdateData update)
    {
        try
        {
            if (update == null || !File.Exists(ReadyFile)) return false;
            var ready = JsonConvert.DeserializeObject<ReadyUpdate>(File.ReadAllText(ReadyFile));
            if (ready == null || ready.Version != update.Version) return false;
            var path = UpdateFilePath(update);
            if (!File.Exists(path) || new System.IO.FileInfo(path).Length != ready.Bytes) return false;
            // the update screen waits for a progress before it starts the patcher
            OnDownloadProgressChanged(new DownloadProgress(ready.Bytes, ready.Bytes, 0));
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string UpdateFilePath(UpdateData update) =>
        Shinobytes.IO.Path.GetFilePath("update/" + update.DownloadUrl.Split('/').LastOrDefault());

    private class ReadyUpdate
    {
        public string Version { get; set; }
        public string File { get; set; }
        public long Bytes { get; set; }
    }

    private void OnDownloadProgressChanged(DownloadProgress progress)
    {
        lock (mutex)
        {
            lastDownloadProgress = progress;
        }
    }

    private async Task<bool> DownloadUpdateAsync(
        string downloadUrl,
        Action<DownloadProgress> downloadProgress)
    {
        Shinobytes.Debug.Log("Downloading update file: " + downloadUrl);
        try
        {
            var fileName = downloadUrl.Split('/').LastOrDefault();

#if UNITY_STANDALONE_LINUX
            downloadUrl = downloadUrl.Replace("update.7z", "update-linux.7z");
#endif

            var updateFile = "update/" + fileName;

            if (!Directory.Exists("update"))
            {
                Directory.CreateDirectory("update");
            }

            if (File.Exists(updateFile))
            {
                File.Delete(updateFile);
            }

            updateFile = Shinobytes.IO.Path.GetFilePath(updateFile);

            var start = DateTime.Now;
            WebRequest.DefaultWebProxy = null;
            using (var wc = new WebClient())
            {
                wc.Proxy = null;
                wc.DownloadProgressChanged += (s, e) =>
                {
                    var elapsed = DateTime.Now - start;
                    downloadProgress?.Invoke(new DownloadProgress(e.TotalBytesToReceive, e.BytesReceived, e.BytesReceived / elapsed.TotalSeconds));
                };

                await wc.DownloadFileTaskAsync(downloadUrl, updateFile);
                var el = DateTime.Now - start;
                Shinobytes.Debug.Log("Download took " + el.TotalSeconds + " seconds.");
            }

            return true;
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Unable to download update: " + exc.Message);
            return false;
        }
    }
    public async Task<UpdateData> DownloadUpdateInfoAsync()
    {
        try
        {
            var url = host + "api/version/check";
            Shinobytes.Debug.Log("HTTP GET: " + url);

            var update = await webClient.GetStringAsync(url);

            //var req = (HttpWebRequest)HttpWebRequest.Create(url);
            //req.Method = HttpMethod.Get.Method;
            //req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/77.0.3865.90 Safari/537.36";
            //req.ServerCertificateValidationCallback += (sender, certificate, chain, errors) => true;

            //using (var res = await req.GetResponseAsync())
            //using (var stream = res.GetResponseStream())
            //using (var sr = new System.IO.StreamReader(stream))
            {
                //var update = await sr.ReadToEndAsync();
                var updateData = JsonConvert.DeserializeObject<UpdateData>(update);

                Shinobytes.Debug.Log("Update Info Downloaded. Latest version available: " + updateData.Version + ", current version: " + version);

                if (updateData.Version == version)
                {
                    return updateData;
                }

                try
                {
                    if (!Directory.Exists("update"))
                    {
                        Directory.CreateDirectory("update");
                    }

                    File.WriteAllText("update/update.json", update);
                }
                catch (Exception exc)
                {
                    Shinobytes.Debug.LogError("Unable to save update json: " + exc.Message);
                }

                return updateData;
            }
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("Error downloading update information: " + exc.Message);
            // Ignore request issues.
        }
        return null;
    }

    public UpdateData GetUpdateInfo()
    {
        return latestUpdate;
    }
}


public class UpdateData
{
    public string DownloadUrl { get; set; }
    public string Version { get; set; }
    public bool IsAlpha => Version?.IndexOf("a", StringComparison.OrdinalIgnoreCase) >= 0;
    public bool IsBeta => Version?.IndexOf("b", StringComparison.OrdinalIgnoreCase) >= 0;
    public DateTime Released { get; set; }
    public RavenNest.Models.CodeOfConduct CodeOfConduct { get; set; }
    public Version GetVersion()
    {
        if (GameVersion.TryParse(Version, out var version))
            return version;

        return new Version();
    }
}

public static class GameVersion
{
    public static Version GetApplicationVersion()
    {
        if (TryParse(Ravenfall.Version, out var version))
        {
            return version;
        }
        return new Version();
    }

    public static bool TryParse(string input, out Version version)
    {
        if (string.IsNullOrEmpty(input))
        {
            version = null;
            return false;
        }

        var versionToLower = input.ToLower();
        var versionString = versionToLower.Replace("a-alpha", "").Replace("v", "").Replace("a", "").Replace("b", "");
        return System.Version.TryParse(versionString, out version);
    }
}