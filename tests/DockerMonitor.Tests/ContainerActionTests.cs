using System;
using DockerMonitor.Monitoring;
using Xunit;

namespace DockerMonitor.Tests
{
    public class ContainerActionTests
    {
        [Fact]
        public void ComposeProject_ReadFromLabels()
        {
            var list = RemoteScript.ParseContainers(
                "[{\"Id\":\"aaa\",\"Names\":[\"/penpot-backend-1\"],\"Labels\":{\"com.docker.compose.project\":\"penpot\",\"x\":\"y\"}}," +
                "{\"Id\":\"bbb\",\"Names\":[\"/solo\"],\"Labels\":{}}," +
                "{\"Id\":\"ccc\",\"Names\":[\"/nolabels\"]}]");
            Assert.Equal("penpot", list[0].Project);
            Assert.Equal("", list[1].Project);
            Assert.Equal("", list[2].Project);
        }

        [Fact]
        public void Script_LoopsOverAllIds()
        {
            var s = RemoteScript.ContainerActions(new[] { "abc123", "def456" }, "stop");
            Assert.StartsWith("for id in abc123 def456; do", s);
            Assert.Contains("/containers/$id/stop", s);
        }

        [Theory]
        [InlineData("abc; rm -rf /")]
        [InlineData("")]
        public void Script_RejectsNonHexIds(string id) =>
            Assert.Throws<ArgumentException>(() => RemoteScript.ContainerActions(new[] { "abc", id }, "stop"));

        [Fact]
        public void Script_RejectsUnknownAction() =>
            Assert.Throws<ArgumentException>(() => RemoteScript.ContainerActions(new[] { "abc" }, "kill"));

        [Fact]
        public void Results_ParsedPerId()
        {
            var r = RemoteScript.ParseActionResults("abc 204\r\ndef 304\nfff 000\n\n");
            Assert.Equal("204", r["abc"]);
            Assert.Equal("304", r["def"]);
            Assert.Equal("000", r["fff"]);
            Assert.Equal(3, r.Count);
        }
    }
}
