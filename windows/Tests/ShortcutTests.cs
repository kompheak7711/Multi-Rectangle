using System.Linq;
using Xunit;

namespace MultiRectangle.Tests
{
    public class ShortcutTests
    {
        static Shortcut P(string s)
        {
            Assert.True(Shortcut.TryParse(s, out var sc, out var error), error);
            return sc;
        }

        [Theory]
        [InlineData("Ctrl+Alt+Left", Mods.Ctrl | Mods.Alt, 0x25u)]
        [InlineData("ctrl + alt + shift + 1", Mods.Ctrl | Mods.Alt | Mods.Shift, 0x31u)]
        [InlineData("Ctrl+Alt+Win+Right", Mods.Ctrl | Mods.Alt | Mods.Win, 0x27u)]
        [InlineData("Ctrl+Alt+=", Mods.Ctrl | Mods.Alt, 0xBBu)]
        [InlineData("Ctrl+Alt+-", Mods.Ctrl | Mods.Alt, 0xBDu)]
        [InlineData("Ctrl+Alt++", Mods.Ctrl | Mods.Alt, 0xBBu)]
        [InlineData("Ctrl+Alt+Backspace", Mods.Ctrl | Mods.Alt, 0x08u)]
        [InlineData("Ctrl+Alt+Enter", Mods.Ctrl | Mods.Alt, 0x0Du)]
        [InlineData("Alt+F12", Mods.Alt, 0x7Bu)]
        [InlineData("Win+Alt+NumPad5", Mods.Win | Mods.Alt, 0x65u)]
        [InlineData("Ctrl+Alt+k", Mods.Ctrl | Mods.Alt, (uint)'K')]
        public void Parses(string text, Mods mods, uint key)
        {
            var sc = P(text);
            Assert.Equal(mods, sc.Mods);
            Assert.Equal(key, sc.Key);
        }

        [Theory]
        [InlineData("")]
        [InlineData("Left")]
        [InlineData("Shift+A")]
        [InlineData("Ctrl+Alt+Banana")]
        [InlineData("Hyper+A")]
        public void Rejects(string text)
        {
            Assert.False(Shortcut.TryParse(text, out _, out var error));
            Assert.False(string.IsNullOrEmpty(error));
        }

        [Fact]
        public void EveryDefaultShortcutParsesAndRoundTrips()
        {
            foreach (var a in Actions.All)
                foreach (var k in a.Keys)
                {
                    var sc = P(k);
                    Assert.Equal(k, sc.ToString());
                }
        }

        [Fact]
        public void NoTwoActionsShareADefaultShortcut()
        {
            var all = Actions.All.SelectMany(a => a.Keys.Select(k => P(k))).ToList();
            Assert.Equal(all.Count, all.Distinct().Count());
        }

        [Fact]
        public void DefaultsAvoidShortcutsWindowsKeepsForItself()
        {
            // Ctrl+Alt+Delete is the security screen; Win+arrows, Win+Shift+arrows
            // and Ctrl+Win+Left/Right are Windows snap and virtual desktops.
            var reserved = new[]
            {
                "Ctrl+Alt+Delete", "Win+Left", "Win+Right", "Win+Up", "Win+Down",
                "Win+Shift+Left", "Win+Shift+Right", "Ctrl+Win+Left", "Ctrl+Win+Right",
                "Ctrl+Shift+Esc", "Alt+Tab", "Alt+F4",
            }.Select(P).ToList();
            foreach (var a in Actions.All)
                foreach (var k in a.Keys)
                    Assert.DoesNotContain(P(k), reserved);
        }
    }
}
