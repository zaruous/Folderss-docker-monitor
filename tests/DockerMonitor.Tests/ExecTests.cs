using System;
using System.Linq;
using DockerMonitor.Monitoring;
using DockerMonitor.Ssh;
using Xunit;

namespace DockerMonitor.Tests
{
    public class ExecTests
    {
        [Fact]
        public void ShellQuote_EscapesSingleQuote() =>
            Assert.Equal(@"'it'\''s'", RemoteScript.ShellQuote("it's"));

        [Fact]
        public void Exec_QuotesCommandAndCwd()
        {
            var s = RemoteScript.Exec("abc123", "echo 'hi' && ls", "/app");
            Assert.StartsWith("docker exec abc123 sh -c '", s);
            Assert.Contains(@"cd '\''/app'\''", s);
            Assert.Contains(@"echo '\''hi'\'' && ls", s);
            Assert.EndsWith("2>&1", s);
        }

        /// <summary>만든 스크립트를 실제 sh 로 돌려 본다(docker exec 부분만 뺌). Git for Windows 의 sh 가 없으면 건너뜀.</summary>
        [Fact]
        public void Exec_RunsInRealShell()
        {
            const string sh = @"C:\Program Files\Git\usr\bin\sh.exe";
            if (!System.IO.File.Exists(sh)) return;
            var script = RemoteScript.Exec("abc", "echo \"it's ok\"; cd /tmp; false", "/").Substring("docker exec abc ".Length);
            var psi = new System.Diagnostics.ProcessStartInfo(sh) { RedirectStandardOutput = true, UseShellExecute = false };
            psi.Environment["PATH"] = System.IO.Path.GetDirectoryName(sh) + ";" + psi.Environment["PATH"];
            psi.ArgumentList.Add("-c");
            psi.ArgumentList.Add(script);
            using var p = System.Diagnostics.Process.Start(psi);
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            var (text, code, cwd) = RemoteScript.ParseExec(output);
            Assert.Equal("it's ok\n", text);
            Assert.Equal(1, code);
            Assert.Equal("/tmp", cwd);
        }

        [Theory]
        [InlineData("abc;rm")]
        [InlineData("")]
        [InlineData(null)]
        public void Exec_RejectsBadId(string id) =>
            Assert.Throws<ArgumentException>(() => RemoteScript.Exec(id, "ls", null));

        [Fact]
        public void ParseExec_ReadsCodeAndCwd()
        {
            var (text, code, cwd) = RemoteScript.ParseExec("a\nb\n\n@@EXEC@@ 2 /var/lib/my dir\n");
            Assert.Equal("a\nb\n", text);
            Assert.Equal(2, code);
            Assert.Equal("/var/lib/my dir", cwd);
        }

        [Fact]
        public void ParseExec_NoMarker()
        {
            var (text, code, cwd) = RemoteScript.ParseExec("bye\n");
            Assert.Equal("bye\n", text);
            Assert.Null(code);
            Assert.Null(cwd);
        }

        [Fact]
        public void Terminal_Arguments()
        {
            var t = new SshTarget { HostName = "10.0.0.5", Port = 2222, User = "ops" };
            var args = SshTerminal.BuildArguments(t, RemoteScript.InteractiveShell("abc"));
            Assert.Equal(new[] { "-t", "-p", "2222", "ops@10.0.0.5" }, args.Take(4));
            Assert.StartsWith("docker exec -it abc sh -c", args.Last());
        }
    }
}
