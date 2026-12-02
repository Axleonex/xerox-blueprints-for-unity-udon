using System;
using System.Collections.Generic;
using UnityEngine;

namespace PortalFlow.Xerox.Story.Editor
{
    // These values are the wire format consumed by StoryPlayer.
    public enum StoryOp
    {
        Start = 0,
        Background = 1,
        Show = 2,
        Hide = 3,
        Expression = 4,
        Wait = 5,
        Dialogue = 6,
        Choice = 7,
        Branch = 8,
        Set = 9,
        Jump = 10,
        Call = 11,
        Return = 12,
        Label = 13,
        PlayMusic = 14,
        StopMusic = 15,
        PlaySound = 16,
        End = 17,
        Signal = 18
    }

    public enum StoryValueType
    {
        Bool = 0,
        Int = 1,
        String = 2
    }

    [Serializable]
    public sealed class StoryChoice
    {
        public string Label = "";
        public string Target = "";
        public string Condition = "";
    }

    [Serializable]
    public sealed class StoryVariable
    {
        public string Name = "";
        public string Scene = "";
        public string Default = "";
        public StoryValueType Type;
    }

    [Serializable]
    public sealed class StoryNode
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Scene = "main";
        public StoryOp Op;
        public string Next = "";
        public string Target = "";
        public string Else = "";
        public string Text = "";
        public string Speaker = "";
        public string Condition = "";
        public string Variable = "";
        public string Character = "";
        public string Operation = "set";
        public Sprite Sprite;
        public AudioClip Audio;
        public float Number;
        public float Volume = 1;
        public bool Flag;
        public int Slot = 1;
        public Vector2 Position;
        public List<StoryChoice> Choices = new List<StoryChoice>();
    }

    public sealed class StoryAsset : ScriptableObject
    {
        public string StoryId = Guid.NewGuid().ToString("N");
        public string Entry = "";
        public List<StoryNode> Nodes = new List<StoryNode>();
        public List<StoryVariable> Variables = new List<StoryVariable>();
        public bool PersistentCheckpoints;
        public bool AutoStart;
    }
}

