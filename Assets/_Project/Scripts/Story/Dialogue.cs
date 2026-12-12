using System;
using System.Collections.Generic;
using NightShift.SaveSystem;

namespace NightShift.Story
{
    /// <summary>One spoken line: Swiss German as spoken, English as subtitle.</summary>
    public class DLine
    {
        public string speaker, swiss, english;
        public float pause;                 // silence before the line (seconds)
        public Func<bool> cond;             // line only spoken if true
    }

    /// <summary>A player answer. The English label is what the player picks; Robin then says the Swiss reply.</summary>
    public class DChoice
    {
        public string label;                // short, in character
        public string replySwiss, replyEnglish;
        public string next;
        public string tone;                 // "friendly" / "neutral" / "closed" (shown as a quiet hint)
        public Func<bool> cond;
        public readonly List<string> flags = new List<string>();
        public readonly List<KeyValuePair<string, int>> counters = new List<KeyValuePair<string, int>>();
        public string journal;
    }

    public class DNode
    {
        public string id;
        public readonly List<DLine> lines = new List<DLine>();
        public readonly List<DChoice> choices = new List<DChoice>();
        public string next;                 // when there are no choices
        public readonly List<string> flags = new List<string>();
        public readonly List<string> journal = new List<string>();
        public readonly List<KeyValuePair<string, int>> counters = new List<KeyValuePair<string, int>>();
        public Action onEnter;
    }

    public class Conversation
    {
        public string id;
        public string start = "start";
        public Func<string> startSelector;  // optional: choose a start node from memory/flags
        public readonly Dictionary<string, DNode> nodes = new Dictionary<string, DNode>();
        public string StartNode => startSelector != null ? startSelector() ?? start : start;

        // ---------------------------------------------------------------- authoring helpers (fluent)
        private DNode cur;
        private DChoice curChoice;

        public Conversation(string id) { this.id = id; }

        public Conversation Node(string nodeId)
        {
            cur = new DNode { id = nodeId };
            nodes[nodeId] = cur; curChoice = null;
            return this;
        }

        public Conversation Say(string speaker, string swiss, string english, float pause = 0f, Func<bool> cond = null)
        {
            cur.lines.Add(new DLine { speaker = speaker, swiss = swiss, english = english, pause = pause, cond = cond });
            return this;
        }

        public Conversation Choice(string label, string replySwiss, string replyEnglish, string next, string tone = "neutral", Func<bool> cond = null)
        {
            curChoice = new DChoice { label = label, replySwiss = replySwiss, replyEnglish = replyEnglish, next = next, tone = tone, cond = cond };
            cur.choices.Add(curChoice);
            return this;
        }

        /// <summary>Applies to the last choice if one was just added, otherwise to the node.</summary>
        public Conversation Flag(string flag) { if (curChoice != null) curChoice.flags.Add(flag); else cur.flags.Add(flag); return this; }
        public Conversation Counter(string name, int delta) { (curChoice != null ? curChoice.counters : cur.counters).Add(new KeyValuePair<string, int>(name, delta)); return this; }
        public Conversation Journal(string id) { if (curChoice != null) curChoice.journal = id; else cur.journal.Add(id); return this; }
        public Conversation Then(string next) { cur.next = next; return this; }
        public Conversation OnEnter(Action a) { cur.onEnter = a; return this; }
    }

    /// <summary>Registry of all conversations (authored in DialogueContent).</summary>
    public static class DialogueDatabase
    {
        private static Dictionary<string, Conversation> all;
        public static Dictionary<string, Conversation> All
        {
            get
            {
                if (all == null) { all = new Dictionary<string, Conversation>(); foreach (var c in DialogueContent.Build()) all[c.id] = c; }
                return all;
            }
        }
        public static bool Exists(string id) => All.ContainsKey(id);

        public static bool Talked(string id) => SaveManager.HasFlag("talked_" + id);
        public static int Trust(string who) => SaveManager.GetCounter(who + "_trust");
    }
}
