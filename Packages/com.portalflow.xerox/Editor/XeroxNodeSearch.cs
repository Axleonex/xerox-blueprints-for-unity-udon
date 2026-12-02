using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PortalFlow.Xerox.Editor
{
    [Serializable]
    public sealed class XeroxNodeHelp
    {
        public string id;
        public string title;
        public string aliases;
        public string summary;
        public string example;
        public string sync;
        public string source;
    }

    public sealed class XeroxNodeEntry
    {
        public string Id { get; }
        public string Title { get; }
        public string Category { get; }
        public IReadOnlyList<XeroxNodePin> Pins { get; }
        public XeroxNodeHelp Help { get; }
        public bool CanPlace { get; }
        public XeroxLibraryMatch Library { get; }
        internal string[] SearchTerms { get; }

        public XeroxNodeEntry(string id, string title, string category, IReadOnlyList<XeroxNodePin> pins,
            XeroxNodeHelp help, bool canPlace, XeroxLibraryMatch library = null)
        {
            Id = id;
            Title = title;
            Category = category;
            Pins = pins;
            Help = help;
            CanPlace = canPlace;
            Library = library;
            SearchTerms = library?.IsReference == true && pins.Count == 0 ? Array.Empty<string>()
                : XeroxNodeSearch.Words(title + " " + category + " " + id + " " + help?.aliases);
        }
    }

    [Serializable]
    public sealed class XeroxLibraryMatch
    {
        public string id;
        public string title;
        public string bolt;
        public string boltScope;
        public bool boltRuntimeScenario;
        public string blueprints;
        public string blueprintScope;
        public string referenceStatus;
        public bool IsReference => !string.IsNullOrEmpty(referenceStatus);
        private string[] boltTerms;
        private string[] blueprintTerms;

        internal string[] Terms(bool blueprint) => blueprint
            ? blueprintTerms ??= XeroxNodeSearch.Words(blueprints ?? "")
            : boltTerms ??= XeroxNodeSearch.Words(bolt ?? "");
    }

    public sealed class XeroxNodePin
    {
        public string Name { get; }
        public Type Type { get; }
        public bool Output { get; }
        public bool Flow { get; }

        public XeroxNodePin(string name, Type type, bool output, bool flow = false)
        {
            Name = name;
            Type = type;
            Output = output;
            Flow = flow;
        }

        public bool Matches(XeroxNodePin source)
        {
            if (Output == source.Output || Flow != source.Flow)
                return false;
            if (Flow)
                return true;
            if (Type == null || source.Type == null)
                return false;
            return source.Output ? Type.IsAssignableFrom(source.Type) : source.Type.IsAssignableFrom(Type);
        }

        public override string ToString() => $"{(Output ? "Out" : "In")} · {Name} · {(Flow ? "Flow" : Type?.Name ?? "?")}";
    }

    public sealed class XeroxNodeSearch
    {
        [Serializable] private sealed class HelpTable { public XeroxNodeHelp[] entries; }
        [Serializable] private sealed class LibraryTable { public XeroxLibraryMatch[] entries; }
        private static readonly Regex Tokens = new Regex(@"[A-Za-z0-9]+", RegexOptions.Compiled);
        private static readonly Regex CamelCase = new Regex(@"([a-z0-9])([A-Z])", RegexOptions.Compiled);
        private static readonly HashSet<string> CommonWords = new HashSet<string>
        {
            "a", "an", "the", "this", "to", "for", "on", "in", "of", "what", "how", "do", "i"
        };
        private sealed class SearchIntent
        {
            private readonly (string id, bool prefix)[] targets;
            private readonly string[][] concepts;

            public SearchIntent(string targets, params string[] concepts)
            {
                this.targets = targets.Split(';').Select(id => (id, id.EndsWith("__", StringComparison.Ordinal))).ToArray();
                this.concepts = concepts.Select(group => group.Split('|')).ToArray();
            }

            public bool Recognizes(HashSet<string> terms) =>
                concepts.All(concept => concept.Any(terms.Contains));

            public bool Includes(string id)
            {
                foreach (var target in targets)
                    if (target.prefix ? id.StartsWith(target.id, StringComparison.Ordinal) : id.Equals(target.id, StringComparison.Ordinal))
                        return true;
                return false;
            }
        }

        // Concepts represent independently required parts of an intent. Alternatives in a
        // concept let creators use their own terms without matching unrelated types by prefix.
        private static readonly SearchIntent[] Intents =
        {
            new SearchIntent("UnityEngineCharacterController.__SimpleMove__", "character", "controller", "velocity|speed", "move|drive"),
            new SearchIntent("UnityEngineColor.__Lerp__", "color|colors", "blend|interpolate"),
            new SearchIntent("UnityEngineComponent.__GetComponentInChildren__;UnityEngineGameObject.__GetComponentInChildren__",
                "component", "child|children|descendant", "find|get|lookup"),
            new SearchIntent("UnityEngineInput.__GetKeyDown__", "key|keyboard", "press|pressed", "check|detect"),
            new SearchIntent("UnityEngineLayerMask.__NameToLayer__", "layer", "name", "index"),
            new SearchIntent("UnityEngineMaterial.__SetColor__SystemString_UnityEngineColor__SystemVoid",
                "material", "color", "name", "set|change"),
            new SearchIntent("UnityEngineMesh.__get_vertexCount__", "mesh", "vertex|vertices", "count|many"),
            new SearchIntent("UnityEngineParticleSystem.__Play__", "particle|particles", "play|start"),
            new SearchIntent("UnityEnginePhysics2D.__OverlapPoint__", "2d", "collider|colliders", "point", "overlap|overlapping"),
            new SearchIntent("UnityEnginePhysics.__CheckSphere__", "sphere", "collider|colliders", "overlap|overlaps|within"),
            new SearchIntent("UnityEngineRigidbody.__AddForce__", "rigidbody", "force", "add|apply"),
            new SearchIntent("UnityEngineQuaternion.__Slerp__", "rotation|rotations|quaternion|quaternions", "interpolate|blend"),
            new SearchIntent("UnityEngineSpriteRenderer.__set_flipX__", "sprite", "flip", "horizontal|horizontally"),
            new SearchIntent("SystemString.__Contains__", "string|substring", "contains|substring"),
            new SearchIntent("UnityEngineTime.__get_deltaTime__", "frame", "time|duration", "elapsed|previous|last"),
            new SearchIntent("UnityEngineVector3.__Distance__", "distance", "3d|vector", "point|points|vector|vectors"),
            new SearchIntent("SystemInt32Array.__get_Length__SystemInt32", "array", "integer|int", "count|length"),
            new SearchIntent("UnityEngineMathf.__Clamp__SystemSingle_SystemSingle_SystemSingle__SystemSingle",
                "float|decimal", "minimum|range", "keep|restrict|limit"),
            new SearchIntent("UnityEngineMathf.__Clamp__SystemInt32_SystemInt32_SystemInt32__SystemInt32",
                "integer|int", "minimum|range", "keep|restrict|limit"),
            new SearchIntent("UnityEngineVector3.__ctor__SystemSingle_SystemSingle_SystemSingle__UnityEngineVector3",
                "vector", "x", "y", "z", "build|make|create"),
            new SearchIntent("Branch", "path|paths|branch|branches", "boolean|condition", "choose|pick|based"),
            new SearchIntent("Block", "execution|outputs", "order|sequence", "run|execute"),
            new SearchIntent("xerox.flow.StringSwitch", "string", "output|branch", "pick|choose|switch"),
            new SearchIntent("UnityEngineAudioSource.__Play__SystemVoid", "audio", "source", "play|playback"),
            new SearchIntent("xerox.behavior.syncedDoor", "door", "sync|syncs|synced|networked|shared"),
            new SearchIntent("UnityEngineCamera.__WorldToScreenPoint__", "world", "position|coordinate", "screen|display", "convert|project"),
            new SearchIntent("UnityEngineGameObject.__SetActive__", "object", "on|off|enable|disable", "turn|enable|disable"),
        };

        private static SearchIntent FindIntent(string[] terms)
        {
            if (terms.Length < 2) return null;
            var words = new HashSet<string>(terms, StringComparer.Ordinal);
            return Intents.FirstOrDefault(intent => intent.Recognizes(words));
        }


        private readonly XeroxNodeEntry[] entries;
        private readonly Dictionary<string, XeroxNodeEntry> exact;
        private readonly Lazy<XeroxNodeEntry[]> references;
        private readonly Lazy<XeroxNodeEntry[]> boltEntries;
        private readonly Lazy<XeroxNodeEntry[]> blueprintEntries;

        public XeroxNodeSearch(IEnumerable<XeroxNodeEntry> nodes, Func<XeroxNodeEntry[]> loadReferences = null)
        {
            entries = nodes.OrderBy(node => node.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(node => node.Id, StringComparer.Ordinal).ToArray();
            exact = entries.ToDictionary(node => node.Id, StringComparer.Ordinal);
            if (loadReferences != null) references = new Lazy<XeroxNodeEntry[]>(loadReferences);
            boltEntries = new Lazy<XeroxNodeEntry[]>(() => entries.Where(entry =>
                entry.Library?.bolt != null || HasAlias(entry, "Bolt")).ToArray());
            blueprintEntries = new Lazy<XeroxNodeEntry[]>(() => entries.Where(entry =>
                entry.Library?.blueprints != null || HasAlias(entry, "Blueprint")).ToArray());
        }

        public IReadOnlyList<XeroxNodeEntry> Entries => entries;

        public XeroxNodeEntry Exact(string id) =>
            id != null && exact.TryGetValue(id, out var entry) ? entry : null;

        public IReadOnlyList<XeroxNodeEntry> Find(string query, XeroxNodePin source = null, int limit = 100)
        {
            string phrase = query?.Trim() ?? "";
            bool bolt = SourceQuery(phrase, "Bolt", out var libraryPhrase);
            bool blueprint = !bolt && (SourceQuery(phrase, "Blueprint", out libraryPhrase) ||
                SourceQuery(phrase, "Blueprints", out libraryPhrase));
            var terms = Words(bolt || blueprint ? libraryPhrase : phrase);
            var intent = bolt && IsQualifiedBoltSignature(libraryPhrase) ? null : FindIntent(terms);
            var results = new List<(XeroxNodeEntry entry, int rank)>();
            foreach (var entry in bolt ? boltEntries.Value : blueprint ? blueprintEntries.Value : entries)
            {
                if (source != null && (!entry.CanPlace || !entry.Pins.Any(pin => pin.Matches(source))))
                    continue;
                int score = Score(entry, phrase, terms, bolt || blueprint, blueprint, libraryPhrase, intent);
                if (score > 0 || phrase.Length == 0)
                    results.Add((entry, score));
            }

            if ((bolt || blueprint) && source == null && libraryPhrase.Length > 0 && references != null)
            {
                foreach (var entry in references.Value)
                {
                    var match = entry.Library;
                    string label = blueprint ? match.blueprints : match.bolt;
                    if (string.IsNullOrEmpty(label)) continue;
                    if (label.IndexOf(libraryPhrase, StringComparison.OrdinalIgnoreCase) >= 0)
                        results.Add((entry, 4900));
                    else if (MatchesAll(terms, match.Terms(blueprint)))
                        results.Add((entry, 4000));
                }
            }

            return results.OrderByDescending(result => result.rank)
                .ThenBy(result => result.entry.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(result => result.entry.Id, StringComparer.Ordinal)
                .Take(limit).Select(result => result.entry).ToArray();
        }

        private static bool IsQualifiedBoltSignature(string phrase) =>
            phrase.IndexOf('.') > 0 &&
            (phrase.EndsWith("@any", StringComparison.OrdinalIgnoreCase) ||
                phrase.EndsWith("@get", StringComparison.OrdinalIgnoreCase) ||
                phrase.EndsWith("@set", StringComparison.OrdinalIgnoreCase));

        private static bool SourceQuery(string phrase, string source, out string remainder)
        {
            remainder = "";
            if (phrase.Equals(source, StringComparison.OrdinalIgnoreCase)) return true;
            if (!phrase.StartsWith(source + " ", StringComparison.OrdinalIgnoreCase)) return false;
            remainder = phrase.Substring(source.Length + 1).Trim();
            return true;
        }

        private static int Score(XeroxNodeEntry entry, string phrase, string[] terms,
            bool libraryQuery, bool blueprint, string libraryPhrase, SearchIntent intent)
        {
            if (phrase.Length == 0)
                return entry.Help == null ? 0 : 1;
            if (entry.Id.Equals(phrase, StringComparison.OrdinalIgnoreCase))
                return 10000;
            if (entry.Title.Equals(phrase, StringComparison.OrdinalIgnoreCase))
                return 9000;
            if (entry.Help?.aliases != null && entry.Help.aliases.IndexOf(phrase, StringComparison.OrdinalIgnoreCase) >= 0)
                return 8000;

            if (libraryQuery)
            {
                var match = entry.Library;
                string label = blueprint ? match?.blueprints : match?.bolt;
                if (!string.IsNullOrEmpty(label))
                {
                    if (libraryPhrase.Length == 0) return 1;
                    if (blueprint && label.Equals(libraryPhrase, StringComparison.OrdinalIgnoreCase)) return 7100;
                    if (label.IndexOf(libraryPhrase, StringComparison.OrdinalIgnoreCase) >= 0) return 7000;
                }

                if (intent?.Includes(entry.Id) == true) return 6500;
                if (!string.IsNullOrEmpty(label) && MatchesAll(terms, match.Terms(blueprint))) return 6000;

                string sourceName = blueprint ? "Blueprint" : "Bolt";
                return HasAlias(entry, sourceName) &&
                    MatchesAll(terms, entry.SearchTerms) ? 5500 : 0;
            }

            if (intent?.Includes(entry.Id) == true) return 7500;

            int matches = 0;
            foreach (string term in terms)
            {
                foreach (string word in entry.SearchTerms)
                {
                    if (!word.StartsWith(term, StringComparison.Ordinal))
                        continue;
                    matches++;
                    break;
                }
            }

            return matches == 0 ? 0 : matches * 50 + (matches == terms.Length ? 100 : 0) +
                (entry.Help != null ? 5 : 0);
        }

        private static bool HasAlias(XeroxNodeEntry entry, string source) =>
            entry.Help?.aliases?.IndexOf(source, StringComparison.OrdinalIgnoreCase) >= 0;

        private static bool MatchesAll(string[] terms, string[] words)
        {
            if (terms.Length == 0) return false;
            foreach (string term in terms)
            {
                bool found = false;
                foreach (string word in words)
                {
                    if (!word.StartsWith(term, StringComparison.Ordinal)) continue;
                    found = true;
                    break;
                }
                if (!found) return false;
            }
            return true;
        }

        internal static string[] Words(string value) => Tokens.Matches(CamelCase.Replace(value, "$1 $2"))
            .Cast<Match>().Select(match => match.Value.ToLowerInvariant())
            .Where(word => !CommonWords.Contains(word)).Distinct().ToArray();

        public static IReadOnlyDictionary<string, XeroxNodeHelp> LoadHelp()
        {
            var resource = Resources.Load<TextAsset>("XeroxNodeHelp.en");
            var table = resource == null ? null : JsonUtility.FromJson<HelpTable>(resource.text);
            return (table?.entries ?? Array.Empty<XeroxNodeHelp>()).ToDictionary(help => help.id, StringComparer.Ordinal);
        }

        public static IReadOnlyDictionary<string, XeroxLibraryMatch> LoadLibrary()
        {
            var resource = Resources.Load<TextAsset>("XeroxLibraryMatches");
            var table = resource == null ? null : JsonUtility.FromJson<LibraryTable>(resource.text);
            return (table?.entries ?? Array.Empty<XeroxLibraryMatch>()).ToDictionary(match => match.id, StringComparer.Ordinal);
        }

        public static XeroxNodeEntry[] LoadLibraryReferences()
        {
            var resource = Resources.Load<TextAsset>("XeroxLibraryReferences");
            var table = resource == null ? null : JsonUtility.FromJson<LibraryTable>(resource.text);
            return (table?.entries ?? Array.Empty<XeroxLibraryMatch>())
                .Select(match => new XeroxNodeEntry(match.id,
                    string.IsNullOrWhiteSpace(match.title) ? match.id : match.title,
                    match.bolt == null ? "Blueprint 4.27.2 reference" : "Bolt 1.8 reference",
                    Array.Empty<XeroxNodePin>(), null, false, match)).ToArray();
        }
    }
}

