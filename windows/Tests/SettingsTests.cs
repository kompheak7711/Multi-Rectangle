using System.Linq;
using Xunit;

namespace MultiRectangle.Tests
{
    public class SettingsTests
    {
        static WindowAction A(string id) => Actions.ById(id);

        [Fact]
        public void TheDefaultFileReadsBackAsTheDefaults()
        {
            var s = Settings.Parse(Settings.DefaultFileText());
            Assert.Empty(s.Problems);
            Assert.Equal(0, s.Gap);
            foreach (var a in Actions.All)
                Assert.Equal(a.Keys, s.KeysFor(a).Select(k => k.ToString()));
        }

        [Fact]
        public void EditsChangeKeysAndMissingActionsKeepDefaults()
        {
            var s = Settings.Parse("[General]\nGap = 8\n[Shortcuts]\nFirst Fifth = Ctrl+Alt+Q\nleft half =\nCenter Half = Ctrl+Alt+H, Win+Alt+H\n");
            Assert.Empty(s.Problems);
            Assert.Equal(8, s.Gap);
            Assert.Equal(new[] { "Ctrl+Alt+Q" }, s.KeysFor(A("first-fifth")).Select(k => k.ToString()));
            Assert.Empty(s.KeysFor(A("left-half")));
            Assert.Equal(new[] { "Ctrl+Alt+H", "Alt+Win+H" }, s.KeysFor(A("center-half")).Select(k => k.ToString()));
            Assert.Equal(new[] { "Ctrl+Alt+2" }, s.KeysFor(A("second-fifth")).Select(k => k.ToString()));
        }

        [Fact]
        public void CommaKeyIsNotASeparator()
        {
            var s = Settings.Parse("[Shortcuts]\nCenter Half = Ctrl+Alt+,, Ctrl+Alt+H\n");
            Assert.Empty(s.Problems);
            Assert.Equal(new[] { "Ctrl+Alt+,", "Ctrl+Alt+H" }, s.KeysFor(A("center-half")).Select(k => k.ToString()));
        }

        [Fact]
        public void ProblemsAreReportedAndDuplicatesGoToTheFirstAction()
        {
            var s = Settings.Parse("[Shortcuts]\nFirst Fifth = Ctrl+Alt+Left\nNo Such Thing = Ctrl+Alt+Z\nCenter = Ctrl+Alt+Banana\n[General]\nGap = lots\n");
            Assert.Equal(4, s.Problems.Count);
            Assert.Contains(s.Problems, p => p.Contains("No Such Thing"));
            Assert.Contains(s.Problems, p => p.Contains("Banana"));
            Assert.Contains(s.Problems, p => p.Contains("Gap"));
            Assert.Contains(s.Problems, p => p.Contains("Left Half keeps it"));
            Assert.Single(s.KeysFor(A("left-half")));
            Assert.Empty(s.KeysFor(A("first-fifth")));
        }

        [Fact]
        public void WindowsLineEndingsAndCommentsAreFine()
        {
            var s = Settings.Parse("; note\r\n# also a note\r\n[Shortcuts]\r\nRestore = Ctrl+Alt+Z\r\n");
            Assert.Empty(s.Problems);
            Assert.Equal("Ctrl+Alt+Z", s.KeysFor(A("restore")).Single().ToString());
        }
    }
}
