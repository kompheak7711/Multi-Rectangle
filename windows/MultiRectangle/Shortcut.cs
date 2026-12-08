// Reading and writing shortcuts like "Ctrl+Alt+Shift+1". No Windows calls,
// so it can be unit tested on any machine.
using System;
using System.Collections.Generic;
using System.Linq;

namespace MultiRectangle
{
    [Flags]
    public enum Mods : uint
    {
        None = 0,
        // The same values as RegisterHotKey's MOD_ALT, MOD_CONTROL, MOD_SHIFT, MOD_WIN.
        Alt = 1, Ctrl = 2, Shift = 4, Win = 8,
    }

    public struct Shortcut : IEquatable<Shortcut>
    {
        public Mods Mods;
        public uint Key; // Windows virtual-key code

        public bool Equals(Shortcut o) => Mods == o.Mods && Key == o.Key;
        public override bool Equals(object obj) => obj is Shortcut s && Equals(s);
        public override int GetHashCode() => ((int)Mods << 16) ^ (int)Key;

        // Names people can type for keys, and their virtual-key codes.
        static readonly Dictionary<string, uint> Named = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase)
        {
            ["Left"] = 0x25, ["Up"] = 0x26, ["Right"] = 0x27, ["Down"] = 0x28,
            ["Enter"] = 0x0D, ["Return"] = 0x0D, ["Backspace"] = 0x08, ["Tab"] = 0x09,
            ["Space"] = 0x20, ["Esc"] = 0x1B, ["Escape"] = 0x1B,
            ["PageUp"] = 0x21, ["PageDown"] = 0x22, ["End"] = 0x23, ["Home"] = 0x24,
            ["Insert"] = 0x2D, ["Delete"] = 0x2E, ["Del"] = 0x2E,
            ["="] = 0xBB, ["Equals"] = 0xBB, ["Plus"] = 0xBB,
            ["-"] = 0xBD, ["Minus"] = 0xBD,
            [","] = 0xBC, ["Comma"] = 0xBC, ["."] = 0xBE, ["Period"] = 0xBE,
            [";"] = 0xBA, ["/"] = 0xBF, ["`"] = 0xC0, ["["] = 0xDB, ["\\"] = 0xDC, ["]"] = 0xDD, ["'"] = 0xDE,
        };

        // How each key is written back out (the first name in the table above).
        static readonly Dictionary<uint, string> Display = BuildDisplay();

        static Dictionary<uint, string> BuildDisplay()
        {
            var d = new Dictionary<uint, string>();
            foreach (var kv in Named)
                if (!d.ContainsKey(kv.Value))
                    d[kv.Value] = kv.Key;
            for (int i = 0; i <= 9; i++)
                d[(uint)(0x60 + i)] = "NumPad" + i;
            for (int i = 1; i <= 24; i++)
                d[(uint)(0x6F + i)] = "F" + i;
            return d;
        }

        // Turns "Ctrl+Alt+Left" into a Shortcut. Returns false, with a reason,
        // if the text isn't a shortcut we understand.
        public static bool TryParse(string text, out Shortcut result, out string error)
        {
            result = default;
            error = null;
            text = (text ?? "").Trim();
            if (text.Length == 0)
            {
                error = "it is empty";
                return false;
            }

            // Split on "+", but let the last key itself be "+" ("Ctrl+Alt++").
            var parts = new List<string>();
            string rest = text;
            if (rest.EndsWith("++"))
            {
                parts.Add("+");
                rest = rest.Substring(0, rest.Length - 2);
            }
            var front = rest.Split('+').Select(p => p.Trim()).ToList();
            front.AddRange(parts);
            parts = front;

            string keyName = parts[parts.Count - 1];
            foreach (string m in parts.Take(parts.Count - 1))
            {
                switch (m.ToLowerInvariant())
                {
                    case "ctrl": case "control": result.Mods |= Mods.Ctrl; break;
                    case "alt": result.Mods |= Mods.Alt; break;
                    case "shift": result.Mods |= Mods.Shift; break;
                    case "win": case "windows": case "super": case "meta": result.Mods |= Mods.Win; break;
                    default:
                        error = $"\"{m}\" is not Ctrl, Alt, Shift or Win";
                        return false;
                }
            }

            if (!TryKey(keyName, out result.Key))
            {
                error = $"\"{keyName}\" is not a key name I know";
                return false;
            }
            if (result.Mods == Mods.None)
            {
                error = "it needs at least one of Ctrl, Alt or Win";
                return false;
            }
            if (result.Mods == Mods.Shift)
            {
                error = "Shift alone would stop you typing that key";
                return false;
            }
            return true;
        }

        static bool TryKey(string name, out uint vk)
        {
            vk = 0;
            if (string.IsNullOrEmpty(name))
                return false;
            if (name == "+")
            {
                vk = 0xBB;
                return true;
            }
            if (Named.TryGetValue(name, out vk))
                return true;
            if (name.Length == 1 && char.IsLetterOrDigit(name[0]) && name[0] < 128)
            {
                vk = char.ToUpperInvariant(name[0]);
                return true;
            }
            if (name.StartsWith("NumPad", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(name.Substring(6), out int np) && np >= 0 && np <= 9)
            {
                vk = (uint)(0x60 + np);
                return true;
            }
            if ((name[0] == 'F' || name[0] == 'f') && int.TryParse(name.Substring(1), out int f) && f >= 1 && f <= 24)
            {
                vk = (uint)(0x6F + f);
                return true;
            }
            return false;
        }

        public override string ToString()
        {
            var parts = new List<string>();
            if (Mods.HasFlag(Mods.Ctrl)) parts.Add("Ctrl");
            if (Mods.HasFlag(Mods.Alt)) parts.Add("Alt");
            if (Mods.HasFlag(Mods.Shift)) parts.Add("Shift");
            if (Mods.HasFlag(Mods.Win)) parts.Add("Win");
            if (Display.TryGetValue(Key, out string name))
                parts.Add(name);
            else if ((Key >= '0' && Key <= '9') || (Key >= 'A' && Key <= 'Z'))
                parts.Add(((char)Key).ToString());
            else
                parts.Add($"0x{Key:X2}");
            return string.Join("+", parts);
        }
    }
}
