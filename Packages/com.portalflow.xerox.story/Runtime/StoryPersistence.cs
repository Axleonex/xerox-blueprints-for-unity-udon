using UdonSharp;
using UnityEngine;
using VRC.SDK3.Data;
using VRC.SDK3.Persistence;
using VRC.SDKBase;

namespace PortalFlow.Xerox.Story
{
    /// <summary>One namespaced PlayerData slot. Saves only stable prompts/endings, after local restoration.</summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StoryPersistence : UdonSharpBehaviour
    {
        public StoryPlayer Player;
        public string Slot = "slot0";
        public bool AllowCompatibleMigration;
        public string[] OldCommandIds, NewCommandIds, OldVariableKeys, NewVariableKeys;
        public string InvalidSaveText = "The saved story could not be restored. Choose Restart to begin again.";
        public string SaveTooLargeText = "This checkpoint is too large to save.";
        [HideInInspector] public bool Restored;
        [HideInInspector] public string LastError = "";
        private bool dirty;
        private string pendingCheckpoint;
        private float nextWrite;

        public override void OnPlayerRestored(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !player.isLocal || Restored) return;
            Restored = true;
            if (Player != null && (Player.AutoStart || Player.StartRequested)) Begin();
        }

        public void Begin()
        {
            if (!Restored || Player == null || Player.Phase != 0) return;
            VRCPlayerApi player = Networking.LocalPlayer;
            if (!Utilities.IsValid(player)) return;
            Player.Initialize();
            Player.StartRequested = false;
            string key = SaveKey();
            if (!PlayerData.HasKey(player,key)) { Player.Restart(); return; }
            string value = PlayerData.GetString(player,key);
            if (!Restore(value) && Player.StatusText != null) Player.StatusText.text = InvalidSaveText;
        }

        public string SaveKey() { return "xerox.story." + Player.StoryId + "." + (string.IsNullOrEmpty(Slot) ? "slot0" : Slot); }
        public void RequestSave()
        {
            if (!Restored || Player == null || (Player.Phase != 2 && Player.Phase != 3 && Player.Phase != 5)) return;
            string checkpoint = Capture();
            if (!string.IsNullOrEmpty(checkpoint)) { pendingCheckpoint = checkpoint; dirty = true; }
        }
        private void Update()
        {
            if (!dirty || !Restored || Time.unscaledTime < nextWrite || !Utilities.IsValid(Networking.LocalPlayer)) return;
            dirty = false; nextWrite = Time.unscaledTime + 2f;
            if (!string.IsNullOrEmpty(pendingCheckpoint)) PlayerData.SetString(SaveKey(),pendingCheckpoint);
        }

        public string Capture()
        {
            if (!Restored || Player == null || Player.Pc < 0 || (Player.Phase != 2 && Player.Phase != 3 && Player.Phase != 5)) return "";
            var root = new DataList();
            root.Add(Player.Schema.ToString()); root.Add(Player.StoryId); root.Add(Player.ContentHash); root.Add(Player.Ids[Player.Pc]); root.Add(Player.Phase.ToString());
            var vars = new DataList();
            for (int v = 0; v < Player.VariableNames.Length; v++)
            {
                vars.Add(Player.VariableScenes[v] + ":" + Player.VariableNames[v]); vars.Add(Player.VariableTypes[v].ToString());
                vars.Add(Player.VariableTypes[v] == 2 ? Player.StringValues[v] : Player.Values[v].ToString());
            }
            root.Add(vars);
            var frames = new DataList();
            for (int f = 0; f < Player.Depth; f++)
            {
                frames.Add(Player.Ids[Player.ReturnPcs[f]]);
                frames.Add(Player.FrameRestores[f] ? "1" : "0");
                var locals = new DataList();
                for (int v = 0; v < Player.VariableNames.Length; v++)
                {
                    locals.Add(Player.VariableScenes[v] + ":" + Player.VariableNames[v]); locals.Add(Player.VariableTypes[v].ToString());
                    locals.Add(Player.VariableTypes[v] == 2 ? Player.FrameStrings[f * Player.Values.Length + v] ?? "" : Player.FrameValues[f * Player.Values.Length + v].ToString());
                }
                frames.Add(locals);
            }
            root.Add(frames); root.Add(Player.BackgroundKey); root.Add(Player.MusicKey); root.Add(Player.MusicLoop ? "1" : "0");
            var stage = new DataList();
            for (int s = 0; s < 3; s++) { stage.Add(Player.CharacterKeys[s] ?? ""); stage.Add(Player.CharacterExpressions[s] ?? ""); }
            root.Add(stage);
            root.Add(Mathf.RoundToInt(Player.MusicVolume * 10000).ToString());
            if (!VRCJson.TrySerializeToJson(root,JsonExportType.Minify,out DataToken encoded)) { LastError = "serialize"; return ""; }
            string json = encoded.String;
            if (Utf8Bytes(json) > 24000) { LastError = "oversized"; if (Player.StatusText != null) Player.StatusText.text = SaveTooLargeText; return ""; }
            LastError = ""; return json;
        }

        public bool Restore(string json)
        {
            // Validate every field into temporary arrays before changing the running story.
            LastError = "invalid_save";
            if (!Restored || Player == null || string.IsNullOrEmpty(json) || json.Length > 24000 || Utf8Bytes(json) > 24000) return false;
            if (!VRCJson.TryDeserializeFromJson(json,out DataToken token) || token.TokenType != TokenType.DataList) return false;
            DataList root = token.DataList;
            if (root.Count != 12 || !Strings(root,0,5) || root[0].String != Player.Schema.ToString() || root[1].String != Player.StoryId) return false;
            bool migrating = root[2].String != Player.ContentHash;
            if (migrating && !AllowCompatibleMigration) { LastError = "version_mismatch"; return false; }
            int pc = Command(root[3].String,migrating); int phase;
            if (pc < 0 || !int.TryParse(root[4].String,out phase) || (phase != 2 && phase != 3 && phase != 5)) return false;
            if ((phase == 2 && Player.Ops[pc] != 6) || (phase == 3 && Player.Ops[pc] != 7) || (phase == 5 && Player.Ops[pc] != 17)) return false;
            if (root[5].TokenType != TokenType.DataList || root[6].TokenType != TokenType.DataList || !Strings(root,7,3) || root[10].TokenType != TokenType.DataList) return false;
            int n = Player.VariableNames.Length;
            int[] values = new int[n]; string[] strings = new string[n];
            if (!ReadVariables(root[5].DataList,values,strings,migrating)) return false;
            DataList frames = root[6].DataList;
            if (frames.Count % 3 != 0 || frames.Count > 96) return false;
            int depth = frames.Count / 3;
            int[] returns = new int[32], frameValues = new int[32*n]; string[] frameStrings = new string[32*n];
            bool[] frameRestores = new bool[32];
            for (int f = 0; f < depth; f++)
            {
                if (frames[f*3].TokenType != TokenType.String || frames[f*3+1].TokenType != TokenType.String || frames[f*3+2].TokenType != TokenType.DataList) return false;
                string scope = frames[f*3+1].String; if (scope != "0" && scope != "1") return false; frameRestores[f] = scope == "1";
                int destination = Command(frames[f*3].String,migrating); if (destination < 0) return false; returns[f] = destination;
                int[] iv = new int[n]; string[] sv = new string[n];
                if (!ReadVariables(frames[f*3+2].DataList,iv,sv,migrating)) return false;
                for (int v = 0; v < n; v++) { frameValues[f*n+v] = iv[v]; frameStrings[f*n+v] = sv[v]; }
            }
            DataList stage = root[10].DataList;
            if (stage.Count != 6 || !Strings(stage,0,6) || (root[9].String != "0" && root[9].String != "1")) return false;
            int volume;
            if (root[11].TokenType != TokenType.String || !int.TryParse(root[11].String,out volume) || volume < 0 || volume > 10000) return false;
            Player.Initialize(); Player.Values = values; Player.StringValues = strings; Player.ReturnPcs = returns;
            Player.FrameValues = frameValues; Player.FrameStrings = frameStrings; Player.Depth = depth;
            Player.FrameRestores = frameRestores;
            Player.BackgroundKey = root[7].String; Player.MusicKey = root[8].String; Player.MusicLoop = root[9].String == "1";
            Player.MusicVolume = volume / 10000f;
            for (int s = 0; s < 3; s++) { Player.CharacterKeys[s] = stage[s*2].String; Player.CharacterExpressions[s] = stage[s*2+1].String; }
            Player.Pc = pc; Player.Phase = phase; Player.ErrorCode = ""; Player.Generation++; dirty = false;
            LastError = ""; Player.RestorePresentation(); return true;
        }

        private bool ReadVariables(DataList data, int[] values, string[] strings, bool migrating)
        {
            if (data.Count % 3 != 0 || data.Count > 384 || !Strings(data,0,data.Count)) return false;
            int n = Player.VariableNames.Length; bool[] seen = new bool[n];
            for (int v = 0; v < n; v++)
            {
                strings[v] = Player.VariableTypes[v] == 2 ? Player.VariableDefaults[v] : "";
                if (Player.VariableTypes[v] == 1) int.TryParse(Player.VariableDefaults[v],out values[v]);
                else values[v] = Player.VariableDefaults[v] == "true" || Player.VariableDefaults[v] == "True" ? 1 : 0;
            }
            for (int i = 0; i < data.Count; i += 3)
            {
                string key = data[i].String;
                if (migrating && OldVariableKeys != null) for (int m = 0; m < OldVariableKeys.Length; m++)
                    if (OldVariableKeys[m] == key && NewVariableKeys != null && m < NewVariableKeys.Length) { key = NewVariableKeys[m]; break; }
                int index = -1;
                for (int v = 0; v < n; v++) if (Player.VariableScenes[v] + ":" + Player.VariableNames[v] == key) index = v;
                // Removed/renamed variables require explicit mappings; never silently discard state.
                if (index < 0 || seen[index] || data[i+1].String != Player.VariableTypes[index].ToString()) return false;
                seen[index] = true;
                if (Player.VariableTypes[index] == 2) strings[index] = data[i+2].String;
                else
                {
                    int number;
                    if (!int.TryParse(data[i+2].String,out number) || (Player.VariableTypes[index] == 0 && number != 0 && number != 1)) return false;
                    values[index] = number;
                }
            }
            if (!migrating) for (int v = 0; v < n; v++) if (!seen[v]) return false;
            return true;
        }
        private bool Strings(DataList data, int start, int count)
        {
            for (int i = start; i < start+count; i++) if (i < 0 || i >= data.Count || data[i].TokenType != TokenType.String) return false;
            return true;
        }
        private int Command(string id, bool migrating)
        {
            if (migrating && OldCommandIds != null) for (int m = 0; m < OldCommandIds.Length; m++)
                if (OldCommandIds[m] == id && NewCommandIds != null && m < NewCommandIds.Length) { id = NewCommandIds[m]; break; }
            for (int i = 0; i < Player.Ids.Length; i++) if (Player.Ids[i] == id) return i;
            return -1;
        }
        private int Utf8Bytes(string value)
        {
            int bytes = 0;
            for (int i = 0; i < value.Length; i++)
            { int c = value[i]; if (c < 128) bytes++; else if (c < 2048) bytes += 2; else if (c >= 0xd800 && c <= 0xdbff && i+1 < value.Length && value[i+1] >= 0xdc00 && value[i+1] <= 0xdfff) { bytes += 4; i++; } else bytes += 3; }
            return bytes;
        }
    }
}
