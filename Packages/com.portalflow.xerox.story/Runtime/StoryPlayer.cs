using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.Udon;
using VRC.Udon.Common.Interfaces;

namespace PortalFlow.Xerox.Story
{
    /// <summary>Independent per-player interpreter for the baked schema. No authoring DTOs run in Udon.</summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class StoryPlayer : UdonSharpBehaviour
    {
        public string StoryId, ContentHash;
        public int Schema = 1, StartPc;
        public string[] Ids, Scenes, Text, Speakers, Assets;
        public int[] Ops, Next, A, B, C;
        public float[] Numbers;
        public string[] VariableNames, VariableScenes, VariableDefaults;
        public int[] VariableTypes;
        public int[] ConditionOps, ConditionArgs;
        public string[] ConditionStrings;
        public int[] OptionTargets, OptionConditions;
        public string[] OptionLabels;
        public string[] SpriteKeys, AudioKeys;
        public Sprite[] Sprites;
        public AudioClip[] AudioClips;
        public Text DialogueText, SpeakerText, StatusText;
        public Text ChoicePromptText;
        public ScrollRect DialogueScroll;
        public Color[] SpeakerColors;
        public Button AdvanceButton;
        public Button[] ChoiceButtons;
        public Text[] ChoiceTexts;
        public Image Background;
        public Image[] Characters;
        public AudioSource Music, Sound;
        public StoryPersistence Persistence;
        public bool AutoStart;
        public UdonBehaviour SignalTarget;
        public string CompletionEvent = "";
        [HideInInspector] public string LastSignal = "";
        [HideInInspector] public bool StartRequested;
        [HideInInspector] public string GraphEntry = "";
        private bool dispatchingSignal;
        public string ErrorText = "The story could not continue. Please restart it.";
        public string EndText = "The end.", ReadyText = "Ready.", WaitingText = "Restoring your story data...";

        [HideInInspector] public int Pc = -1, Phase, Generation, Depth;
        [HideInInspector] public string ErrorCode = "";
        [HideInInspector] public int[] Values;
        [HideInInspector] public string[] StringValues;
        [HideInInspector] public int[] ReturnPcs;
        [HideInInspector] public bool[] FrameRestores;
        [HideInInspector] public int[] FrameValues;
        [HideInInspector] public string[] FrameStrings;
        [HideInInspector] public string BackgroundKey = "", MusicKey = "";
        [HideInInspector] public bool MusicLoop;
        [HideInInspector] public float MusicVolume = 1;
        [HideInInspector] public string[] CharacterKeys, CharacterExpressions;
        private int[] visibleOptions;
        private int[] stackTypes, stackInts;
        private string[] stackStrings;
        private float waitUntil, inputAfter;
        private int inputFrame;
        private int stepsWithoutInput;
        private bool initialized;

        private void Start()
        {
            if (Phase != 0) return;
            ClearInput();
            if (AutoStart) StartStory();
            else if (StatusText != null) StatusText.text = ReadyText;
        }

        public void StartStory()
        {
            if (Phase != 0 || dispatchingSignal) return;
            StartRequested = true;
            if (Persistence == null) Restart();
            else if (Persistence.Restored) Persistence.Begin();
            else if (StatusText != null) StatusText.text = WaitingText;
        }

        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            int n = VariableNames.Length;
            Values = new int[n]; StringValues = new string[n]; ReturnPcs = new int[32]; FrameRestores = new bool[32];
            FrameValues = new int[n * 32]; FrameStrings = new string[n * 32];
            visibleOptions = new int[8]; stackTypes = new int[64]; stackInts = new int[64]; stackStrings = new string[64];
            CharacterKeys = new string[3]; CharacterExpressions = new string[3];
            for (int i = 0; i < n; i++) SetDefault(i);
            ClearInput();
        }

        public void Restart()
        {
            if (dispatchingSignal || (Persistence != null && !Persistence.Restored)) return;
            ResetAt(StartPc);
        }

        // Native Udon graphs set this entry address and send this local event.
        public void EnterGraphNode()
        {
            string address = GraphEntry;
            GraphEntry = "";
            if (dispatchingSignal || Ids == null || string.IsNullOrEmpty(address) ||
                (Persistence != null && !Persistence.Restored)) return;

            string prefix = StoryId + "/";
            if (!address.StartsWith(prefix)) return;
            string nodeId = address.Substring(prefix.Length);
            for (int target = 0; target < Ids.Length; target++)
            {
                if (Ids[target] != nodeId) continue;
                if (!initialized || Phase == 0 || Phase >= 5)
                    ResetAt(target);
                else
                {
                    Generation++;
                    stepsWithoutInput = 0;
                    EnterTarget(target);
                    Pc = target;
                    Phase = 1;
                    Run();
                }
                return;
            }
        }

        private void ResetAt(int target)
        {
            StartRequested = false;
            LastSignal = "";
            Initialize(); Generation++; Depth = 0; stepsWithoutInput = 0; ErrorCode = "";
            for (int i = 0; i < Values.Length; i++) SetDefault(i);
            BackgroundKey = ""; MusicKey = ""; MusicLoop = false; MusicVolume = 1;
            for (int i = 0; i < 3; i++) { CharacterKeys[i] = ""; CharacterExpressions[i] = ""; }
            if (Music != null) Music.Stop(); if (Sound != null) Sound.Stop();
            if (DialogueText != null) DialogueText.text = ""; if (SpeakerText != null) SpeakerText.text = "";
            ApplyPresentation(); Pc = target; Phase = 1; if (StatusText != null) StatusText.text = ReadyText;
            Run();
        }

        private void Update()
        {
            if (Phase == 4 && Time.unscaledTime >= waitUntil) { Pc = Next[Pc]; Phase = 1; Run(); }
            else if (Phase == 1) Run();
        }

        public void Run()
        {
            if (Phase != 1 || dispatchingSignal) return;
            ClearInput();
            // A per-frame budget yields automatic chains. A separate total budget stops a non-yielding cycle.
            for (int step = 0; step < 128; step++)
            {
                if (Pc < 0 || Pc >= Ops.Length) { Fail("pc"); return; }
                stepsWithoutInput++;
                if (stepsWithoutInput > 10000) { Fail("runaway"); return; }
                int op = Ops[Pc];
                if (op == 0) // SceneStart
                {
                    string scene = Scenes[Pc];
                    for (int v = 0; v < Values.Length; v++) if (VariableScenes[v] == scene) SetDefault(v);
                }
                else if (op == 1)
                {
                    BackgroundKey = Assets[Pc];
                    if (A[Pc] == 1) for (int s = 0; s < 3; s++) { CharacterKeys[s] = ""; CharacterExpressions[s] = ""; }
                    ApplyPresentation();
                }
                else if (op == 2)
                {
                    int slot = A[Pc];
                    for (int s = 0; s < 3; s++) if (CharacterKeys[s] == Assets[Pc]) { CharacterKeys[s] = ""; CharacterExpressions[s] = ""; }
                    CharacterKeys[slot] = Assets[Pc]; CharacterExpressions[slot] = Text[Pc]; ApplyPresentation();
                }
                else if (op == 3 || op == 4)
                {
                    for (int s = 0; s < 3; s++) if (CharacterKeys[s] == Assets[Pc])
                    { if (op == 3) { CharacterKeys[s] = ""; CharacterExpressions[s] = ""; } else CharacterExpressions[s] = Text[Pc]; }
                    ApplyPresentation();
                }
                else if (op == 5) { Phase = 4; waitUntil = Time.unscaledTime + Numbers[Pc]; return; }
                else if (op == 6) { Phase = 2; ShowCurrent(); return; }
                else if (op == 7) { Phase = 3; ShowCurrent(); return; }
                else if (op == 8) { bool result = Evaluate(A[Pc]); if (Phase == 6) return; Pc = result ? B[Pc] : C[Pc]; continue; }
                else if (op == 9)
                {
                    int v = A[Pc], operation = B[Pc];
                    if (VariableTypes[v] == 2) StringValues[v] = Text[Pc];
                    else if (VariableTypes[v] == 0) Values[v] = operation == 3 ? 1 - Values[v] : (Text[Pc] == "true" || Text[Pc] == "True" ? 1 : 0);
                    else
                    {
                        int value = int.Parse(Text[Pc]);
                        if (operation == 0) Values[v] = value;
                        else
                        {
                            long result = (long)Values[v] + (operation == 1 ? (long)value : -(long)value);
                            if (result < int.MinValue || result > int.MaxValue) { Fail("integer_overflow"); return; }
                            Values[v] = (int)result;
                        }
                    }
                }
                else if (op == 10) { EnterTarget(A[Pc]); Pc = A[Pc]; continue; }
                else if (op == 11)
                {
                    if (Depth >= 32) { Fail("call_depth"); return; }
                    ReturnPcs[Depth] = Next[Pc];
                    FrameRestores[Depth] = Scenes[A[Pc]] != Scenes[Pc] || Ops[A[Pc]] == 0;
                    for (int v = 0; v < Values.Length; v++) { FrameValues[Depth * Values.Length + v] = Values[v]; FrameStrings[Depth * Values.Length + v] = StringValues[v]; }
                    Depth++; EnterTarget(A[Pc]); Pc = A[Pc]; continue;
                }
                else if (op == 12)
                {
                    if (Depth == 0) { Fail("return_underflow"); return; }
                    Depth--; Pc = ReturnPcs[Depth];
                    if (FrameRestores[Depth]) for (int v = 0; v < Values.Length; v++) if (VariableScenes[v] != "") { Values[v] = FrameValues[Depth * Values.Length + v]; StringValues[v] = FrameStrings[Depth * Values.Length + v]; }
                    continue;
                }
                else if (op == 14)
                {
                    MusicKey = Assets[Pc]; MusicLoop = A[Pc] == 1; MusicVolume = Numbers[Pc];
                    if (Music != null) { Music.clip = FindAudio(MusicKey); Music.loop = MusicLoop; Music.volume = MusicVolume; Music.Play(); }
                }
                else if (op == 15) { MusicKey = ""; if (Music != null) Music.Stop(); }
                else if (op == 16)
                {
                    AudioClip clip = FindAudio(Assets[Pc]); if (Sound != null && clip != null) Sound.PlayOneShot(clip,Numbers[Pc]);
                    if (B[Pc] == 1 && clip != null) { Phase = 4; waitUntil = Time.unscaledTime + clip.length; return; }
                }
                else if (op == 17)
                {
                    Phase = 5; ClearInput(); if (StatusText != null) StatusText.text = EndText;
                    if (Persistence != null) Persistence.RequestSave();
                    Dispatch(CompletionEvent);
                    return;
                }
                else if (op == 18)
                {
                    string signal = Text[Pc];
                    Pc = Next[Pc];
                    Dispatch(signal);
                    continue;
                }
                else if (op != 13) { Fail("opcode"); return; }
                Pc = Next[Pc];
            }
        }

        private void Dispatch(string eventName)
        {
            if (string.IsNullOrEmpty(eventName)) return;
            LastSignal = eventName;
            if (SignalTarget == null) return;
            dispatchingSignal = true;
            SignalTarget.SendCustomEvent(eventName);
            dispatchingSignal = false;
        }

        public void ShowCurrent()
        {
            ClearInput(); Generation++; inputAfter = Time.unscaledTime + .15f; inputFrame = Time.frameCount;
            if (Phase == 2)
            {
                if (ChoicePromptText != null) ChoicePromptText.gameObject.SetActive(false);
                if (DialogueText != null) { DialogueText.gameObject.SetActive(true); DialogueText.text = Text[Pc]; }
                if (DialogueScroll != null) { DialogueScroll.gameObject.SetActive(true); if (DialogueScroll.verticalScrollbar != null) DialogueScroll.verticalScrollbar.gameObject.SetActive(true); DialogueScroll.verticalNormalizedPosition = 1; }
                if (SpeakerText != null) { SpeakerText.text = Speakers[Pc]; if (SpeakerColors != null && Pc < SpeakerColors.Length) SpeakerText.color = SpeakerColors[Pc]; }
                if (AdvanceButton != null) AdvanceButton.gameObject.SetActive(true);
            }
            else if (Phase == 3)
            {
                if (DialogueScroll != null) { DialogueScroll.gameObject.SetActive(false); if (DialogueScroll.verticalScrollbar != null) DialogueScroll.verticalScrollbar.gameObject.SetActive(false); }
                if (DialogueText != null) { DialogueText.gameObject.SetActive(ChoicePromptText == null); if (ChoicePromptText == null) DialogueText.text = Text[Pc]; }
                if (ChoicePromptText != null) { ChoicePromptText.gameObject.SetActive(true); ChoicePromptText.text = Text[Pc]; }
                if (SpeakerText != null) SpeakerText.text = "";
                int count = 0;
                for (int option = A[Pc]; option < A[Pc] + B[Pc]; option++)
                {
                    if (!Evaluate(OptionConditions[option])) { if (Phase == 6) return; continue; }
                    visibleOptions[count] = option;
                    if (ChoiceTexts != null && count < ChoiceTexts.Length) ChoiceTexts[count].text = OptionLabels[option];
                    if (ChoiceButtons != null && count < ChoiceButtons.Length) ChoiceButtons[count].gameObject.SetActive(true);
                    count++;
                }
                if (count == 0) { Fail("no_choices"); return; }
            }
            if (Phase == 2 || Phase == 3) { stepsWithoutInput = 0; if (Persistence != null) Persistence.RequestSave(); }
        }

        public void Advance()
        {
            if (Phase != 2 || Time.unscaledTime < inputAfter || Time.frameCount == inputFrame) return;
            Generation++; Pc = Next[Pc]; Phase = 1; Run();
        }
        public void Choice0() { Pick(0); } public void Choice1() { Pick(1); }
        public void Choice2() { Pick(2); } public void Choice3() { Pick(3); }
        public void Choice4() { Pick(4); } public void Choice5() { Pick(5); }
        public void Choice6() { Pick(6); } public void Choice7() { Pick(7); }
        private void Pick(int slot)
        {
            if (Phase != 3 || Time.unscaledTime < inputAfter || Time.frameCount == inputFrame || slot < 0 || slot > 7 || visibleOptions[slot] < 0) return;
            int option = visibleOptions[slot];
            if (!Evaluate(OptionConditions[option]) || Phase == 6) return;
            Generation++; Pc = OptionTargets[option]; Phase = 1; Run();
        }
        private void ClearInput()
        {
            if (ChoicePromptText != null) ChoicePromptText.gameObject.SetActive(false);
            if (AdvanceButton != null) AdvanceButton.gameObject.SetActive(false);
            for (int i = 0; i < 8; i++)
            {
                if (visibleOptions != null) visibleOptions[i] = -1;
                if (ChoiceButtons != null && i < ChoiceButtons.Length && ChoiceButtons[i] != null) ChoiceButtons[i].gameObject.SetActive(false);
            }
        }
        private void SetDefault(int v)
        {
            StringValues[v] = VariableTypes[v] == 2 ? VariableDefaults[v] : "";
            Values[v] = VariableTypes[v] == 1 ? int.Parse(VariableDefaults[v]) : (VariableDefaults[v] == "true" || VariableDefaults[v] == "True" ? 1 : 0);
        }
        private void EnterTarget(int target)
        {
            if (Scenes[target] == Scenes[Pc]) return;
            for (int v = 0; v < Values.Length; v++) if (VariableScenes[v] == Scenes[target]) SetDefault(v);
        }

        public bool Evaluate(int start)
        {
            if (start == -1) return true;
            int ip = start, sp = 0;
            for (int step = 0; step < 256; step++)
            {
                if (ip < 0 || ip >= ConditionOps.Length) { Fail("condition_pc"); return false; }
                int op = ConditionOps[ip], arg = ConditionArgs[ip];
                if (op == 99)
                { if (sp != 1 || stackTypes[0] != 0) { Fail("condition_result"); return false; } return stackInts[0] != 0; }
                if (op <= 3)
                {
                    if (sp >= 64) { Fail("condition_stack"); return false; }
                    if (op == 3) { stackTypes[sp] = VariableTypes[arg]; stackInts[sp] = Values[arg]; stackStrings[sp] = StringValues[arg]; }
                    else { stackTypes[sp] = op; stackInts[sp] = arg; stackStrings[sp] = ConditionStrings[ip]; }
                    sp++;
                }
                else if (op == 4) { if (sp < 1) { Fail("condition_stack"); return false; } stackInts[sp-1] = 1 - stackInts[sp-1]; }
                else if (op == 20 || op == 21)
                {
                    if (sp < 1) { Fail("condition_stack"); return false; }
                    if ((op == 20 && stackInts[sp-1] == 0) || (op == 21 && stackInts[sp-1] != 0)) { ip = arg; continue; }
                    sp--;
                }
                else if (op >= 10 && op <= 15)
                {
                    if (sp < 2 || stackTypes[sp-2] != stackTypes[sp-1]) { Fail("condition_type"); return false; }
                    sp--; int l = stackInts[sp-1], r = stackInts[sp];
                    bool equal = stackTypes[sp] == 2 ? stackStrings[sp-1] == stackStrings[sp] : l == r;
                    bool result = op == 10 ? equal : op == 11 ? !equal : op == 12 ? l < r : op == 13 ? l <= r : op == 14 ? l > r : l >= r;
                    stackTypes[sp-1] = 0; stackInts[sp-1] = result ? 1 : 0;
                }
                else { Fail("condition_opcode"); return false; }
                ip++;
            }
            Fail("condition_budget"); return false;
        }

        public void ApplyPresentation()
        {
            if (Background != null) { Background.sprite = FindSprite(BackgroundKey); Background.enabled = Background.sprite != null; }
            if (Characters != null) for (int i = 0; i < Characters.Length && i < 3; i++)
            {
                Characters[i].sprite = FindSprite(CharacterKeys[i] + ":" + CharacterExpressions[i]);
                Characters[i].enabled = Characters[i].sprite != null;
            }
        }
        public void RestorePresentation()
        {
            ApplyPresentation();
            if (Music != null) { Music.Stop(); Music.clip = FindAudio(MusicKey); Music.loop = MusicLoop; Music.volume = MusicVolume; if (Music.clip != null) Music.Play(); }
            if (Sound != null) Sound.Stop();
            if (Phase == 2 || Phase == 3) ShowCurrent();
            else if (Phase == 5 && StatusText != null) StatusText.text = EndText;
        }
        private Sprite FindSprite(string key)
        {
            if (SpriteKeys == null || string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < SpriteKeys.Length; i++) if (SpriteKeys[i] == key) return Sprites[i];
            return null;
        }
        private AudioClip FindAudio(string key)
        {
            if (AudioKeys == null || string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < AudioKeys.Length; i++) if (AudioKeys[i] == key) return AudioClips[i];
            return null;
        }
        public void Fail(string code)
        {
            ErrorCode = code; Phase = 6; ClearInput(); Generation++;
            if (StatusText != null) StatusText.text = ErrorText;
            Debug.LogError("Xerox story: " + code);
        }
    }
}
