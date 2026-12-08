// The settings file: a plain text file people can edit in Notepad.
//
//   [General]
//   Gap = 0
//
//   [Shortcuts]
//   First Fifth = Ctrl+Alt+1
//   Center Half =                      (no shortcut)
//   Left Half = Ctrl+Alt+Left, Win+Alt+Left   (two shortcuts)
//
// An action that isn't in the file keeps its default shortcut, so actions
// added in a newer version get their keys without editing the file.
// No Windows calls, so it can be unit tested on any machine.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MultiRectangle
{
    public class Settings
    {
        public int Gap;
        public Dictionary<string, List<Shortcut>> Keys = new Dictionary<string, List<Shortcut>>();
        public List<string> Problems = new List<string>();

        public List<Shortcut> KeysFor(WindowAction a) =>
            Keys.TryGetValue(a.Id, out var list) ? list : new List<Shortcut>();

        public static Settings Defaults()
        {
            var s = new Settings();
            foreach (var a in Actions.All)
                s.Keys[a.Id] = ParseList(a.Keys, a.Name, null);
            return s;
        }

        public static Settings Parse(string text)
        {
            var s = Defaults();
            var byName = Actions.All.ToDictionary(a => a.Name, StringComparer.OrdinalIgnoreCase);
            string section = "";
            string[] lines = (text ?? "").Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
                    continue;
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    section = line.Substring(1, line.Length - 2).Trim().ToLowerInvariant();
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    s.Problems.Add($"Line {i + 1}: \"{line}\" has no \"=\".");
                    continue;
                }
                string name = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();

                if (section == "general")
                {
                    if (name.Equals("Gap", StringComparison.OrdinalIgnoreCase))
                    {
                        if (int.TryParse(value, out int gap) && gap >= 0 && gap <= 100)
                            s.Gap = gap;
                        else
                            s.Problems.Add($"Line {i + 1}: Gap should be a number from 0 to 100.");
                    }
                    else
                    {
                        s.Problems.Add($"Line {i + 1}: \"{name}\" is not a setting I know.");
                    }
                }
                else if (section == "shortcuts")
                {
                    if (!byName.TryGetValue(name, out var action))
                    {
                        s.Problems.Add($"Line {i + 1}: \"{name}\" is not an action I know.");
                        continue;
                    }
                    var items = value.Length == 0 ? new string[0] : SplitList(value);
                    s.Keys[action.Id] = ParseList(items, action.Name, s.Problems, i + 1);
                }
                else
                {
                    s.Problems.Add($"Line {i + 1}: put this under [General] or [Shortcuts].");
                }
            }

            // The same keys on two actions: the first one in the list wins.
            var owner = new Dictionary<Shortcut, WindowAction>();
            foreach (var a in Actions.All)
            {
                foreach (var k in s.KeysFor(a).ToList())
                {
                    if (owner.TryGetValue(k, out var first))
                    {
                        s.Problems.Add($"{k} is set for both {first.Name} and {a.Name}. {first.Name} keeps it.");
                        s.Keys[a.Id].Remove(k);
                    }
                    else
                    {
                        owner[k] = a;
                    }
                }
            }
            return s;
        }

        // "Ctrl+Alt+,, Ctrl+Alt+1" -> two items. A comma right after a "+" is a key.
        static string[] SplitList(string value)
        {
            var items = new List<string>();
            var cur = new StringBuilder();
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool keyComma = c == ',' && cur.ToString().TrimEnd().EndsWith("+");
                if (c == ',' && !keyComma)
                {
                    items.Add(cur.ToString());
                    cur.Clear();
                }
                else
                {
                    cur.Append(c);
                }
            }
            items.Add(cur.ToString());
            return items.Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
        }

        static List<Shortcut> ParseList(IEnumerable<string> items, string actionName, List<string> problems, int line = 0)
        {
            var list = new List<Shortcut>();
            foreach (string item in items)
            {
                if (Shortcut.TryParse(item, out var sc, out string error))
                {
                    if (!list.Contains(sc))
                        list.Add(sc);
                }
                else
                {
                    problems?.Add($"Line {line}: {actionName} shortcut \"{item}\" can't be used: {error}.");
                }
            }
            return list;
        }

        // The file written on first run: every action, grouped, with its default keys.
        public static string DefaultFileText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("; Multi Rectangle settings");
            sb.AppendLine(";");
            sb.AppendLine("; Change a shortcut by editing the text after \"=\", then save this file and");
            sb.AppendLine("; choose \"Reload settings\" in the Multi Rectangle tray menu.");
            sb.AppendLine(";");
            sb.AppendLine("; Write shortcuts like Ctrl+Alt+1 or Ctrl+Alt+Shift+Left. You can use Ctrl, Alt,");
            sb.AppendLine("; Shift and Win, and keys such as A-Z, 0-9, Left, Right, Up, Down, Enter,");
            sb.AppendLine("; Backspace, Home, End, PageUp, PageDown, F1-F24, NumPad0-NumPad9, = and -.");
            sb.AppendLine("; Leave it empty for no shortcut. Separate two shortcuts with a comma.");
            sb.AppendLine("; Lines that start with ; are notes and are ignored.");
            sb.AppendLine();
            sb.AppendLine("[General]");
            sb.AppendLine("; Space in pixels between windows and around the screen edge.");
            sb.AppendLine("Gap = 0");
            sb.AppendLine();
            sb.AppendLine("[Shortcuts]");
            foreach (string group in Actions.Groups)
            {
                sb.AppendLine();
                sb.AppendLine($"; {group}");
                foreach (var a in Actions.All.Where(x => x.Group == group))
                    sb.AppendLine($"{a.Name} = {string.Join(", ", a.Keys)}".TrimEnd());
            }
            return sb.ToString();
        }
    }
}
