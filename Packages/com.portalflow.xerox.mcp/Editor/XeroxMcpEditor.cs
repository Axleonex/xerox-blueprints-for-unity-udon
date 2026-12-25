using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace PortalFlow.Xerox.Mcp
{
    [InitializeOnLoad]
    public static class XeroxMcpEditor
    {
        private const string Enabled = "Xerox.Mcp.Enabled";
        private const string Writable = "Xerox.Mcp.Writable";
        private const string MenuRoot = "Tools/Xerox/MCP/";
        private static string endpoint;
        private static string mailbox;
        private static double nextPoll;
        private static double nextHeartbeat;
        public static bool CanWrite => SessionState.GetBool(Writable, false);

        static XeroxMcpEditor()
        {
            if (SessionState.GetBool(Enabled, false))
                EditorApplication.delayCall += Restore;
        }

        private static void Restore()
        {
            if (SessionState.GetBool(Enabled, false))
                StartSession(CanWrite);
        }

        [MenuItem(MenuRoot + "Start Read Only")]
        public static void StartReadOnly() => StartSession(false);

        [MenuItem(MenuRoot + "Start With Editing")]
        public static void StartWithEditing() => StartSession(true);

        [MenuItem(MenuRoot + "Stop")]
        public static void Stop()
        {
            Close();
            SessionState.SetBool(Enabled, false);
            SessionState.SetBool(Writable, false);
        }

        public static void StartSession(bool writable)
        {
            Close();
            var project = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            RequireLocalPath(project, false);
            var root = Path.Combine(project, "Library", "XeroxMcp");
            RequireLocalPath(root, true);
            var nonce = Guid.NewGuid().ToString("N");
            mailbox = Path.Combine(root, nonce);
            Directory.CreateDirectory(mailbox);
            RequireLocalPath(mailbox, true);
            endpoint = Path.Combine(root, "endpoint.json");
            using (var process = Process.GetCurrentProcess())
                Publish(endpoint, new JObject
                {
                    ["session"] = nonce, ["pid"] = process.Id,
                    ["schema"] = 1, ["editing"] = writable
                });
            SessionState.SetBool(Enabled, true);
            SessionState.SetBool(Writable, writable);
            nextPoll = nextHeartbeat = 0;
            EditorApplication.update += Pump;
            EditorApplication.quitting += Close;
            AssemblyReloadEvents.beforeAssemblyReload += Close;
            Debug.Log("Xerox MCP is active for this Unity project (" + (writable ? "editing" : "read only") + ").");
        }

        private static void RequireLocalPath(string path, bool rejectReparsePoint)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) || path.StartsWith(@"\\", StringComparison.Ordinal))
                throw new InvalidOperationException("The Xerox MCP project and mailbox must use a local filesystem path.");
            if (rejectReparsePoint)
            {
                var item = new DirectoryInfo(path);
                if (item.Exists && (item.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("The Xerox MCP mailbox must be a real local directory, not a symbolic link or junction.");
            }
        }

        private static void Close()
        {
            EditorApplication.update -= Pump;
            EditorApplication.quitting -= Close;
            AssemblyReloadEvents.beforeAssemblyReload -= Close;
            if (endpoint != null)
            {
                try { File.Delete(endpoint); }
                catch (IOException error) { Debug.LogWarning("Xerox MCP could not remove its endpoint: " + error.Message); }
            }
            endpoint = mailbox = null;
        }

        private static void Publish(string path, JObject message)
        {
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, message.ToString(Formatting.None));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        private static void Pump()
        {
            var now = EditorApplication.timeSinceStartup;
            if (now < nextPoll || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;
            nextPoll = now + 0.15;
            try
            {
                if (now >= nextHeartbeat)
                {
                    File.SetLastWriteTimeUtc(endpoint, DateTime.UtcNow);
                    nextHeartbeat = now + 2;
                }
                var request = Directory.EnumerateFiles(mailbox, "*.request.json").OrderBy(File.GetCreationTimeUtc).FirstOrDefault();
                if (request != null) Respond(request);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException error)
            {
                Stop();
                Debug.LogWarning("Xerox MCP stopped: " + error.Message);
            }
        }

        private static void Respond(string request)
        {
            var id = Path.GetFileName(request).Split('.')[0];
            if (!Guid.TryParseExact(id, "N", out _)) return;
            var working = Path.Combine(mailbox, id + ".working.json");
            File.Move(request, working);
            try
            {
                JObject response;
                try
                {
                    if (new FileInfo(working).Length > 1024 * 1024)
                        throw new ArgumentException("Request exceeds 1 MiB.");
                    var message = JObject.Parse(File.ReadAllText(working));
                    if (message.Value<string>("id") != id ||
                        !long.TryParse(message.Value<string>("deadline_ms"), out long expiry) ||
                        expiry <= DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                        return;
                    response = XeroxMcpTools.Run(message.Value<string>("tool"), message["args"] as JObject ?? new JObject());
                }
                catch (Exception error)
                {
                    response = new JObject { ["error"] = error.GetBaseException().Message };
                    if (error is XeroxMcpException typed)
                    {
                        response["error_code"] = typed.Code;
                        if (typed.Details != null) response["error_details"] = typed.Details;
                    }
                }
                Publish(Path.Combine(mailbox, id + ".response.json"), response);
            }
            finally { File.Delete(working); }
        }
    }
}
