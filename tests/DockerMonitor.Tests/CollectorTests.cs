using System;
using System.Linq;
using DockerMonitor.Monitoring;
using DockerMonitor.Ui;
using Xunit;

namespace DockerMonitor.Tests
{
    public class CollectorTests
    {
        const string ContainersJson =
            "[{\"Id\":\"aaa111aaa111\",\"Names\":[\"/web\"],\"Image\":\"nginx:1\",\"State\":\"running\",\"Status\":\"Up 2 days (unhealthy)\"," +
            "\"Ports\":[{\"IP\":\"0.0.0.0\",\"PrivatePort\":80,\"PublicPort\":8080,\"Type\":\"tcp\"},{\"IP\":\"::\",\"PrivatePort\":80,\"PublicPort\":8080,\"Type\":\"tcp\"},{\"PrivatePort\":443,\"Type\":\"tcp\"}]}," +
            "{\"Id\":\"bbb222bbb222\",\"Names\":[\"/old\"],\"Image\":\"busybox\",\"State\":\"exited\",\"Status\":\"Exited (0) 3 hours ago\",\"Ports\":[]}]";

        static string Stats(long cpuTotal, long systemCpu) =>
            "{\"id\":\"aaa111aaa111\",\"cpu_stats\":{\"cpu_usage\":{\"total_usage\":" + cpuTotal + "},\"system_cpu_usage\":" + systemCpu + ",\"online_cpus\":4}," +
            "\"memory_stats\":{\"usage\":104857600,\"limit\":1073741824,\"stats\":{\"inactive_file\":4857600}}," +
            "\"networks\":{\"eth0\":{\"rx_bytes\":1000,\"tx_bytes\":2000},\"eth1\":{\"rx_bytes\":1,\"tx_bytes\":2}}," +
            "\"blkio_stats\":{\"io_service_bytes_recursive\":[{\"op\":\"read\",\"value\":10},{\"op\":\"write\",\"value\":20},{\"op\":\"read\",\"value\":5}]}," +
            "\"pids_stats\":{\"current\":7}}";

        static string Output(string stats, string cpuLine) => string.Join("\n",
            "@@PS@@", ContainersJson, "",
            "@@STATS@@", stats, "",
            "@@HOST@@", cpuLine,
            "MemTotal:       16000000 kB", "MemAvailable:   12000000 kB",
            "0.60 1.02 1.10 2/1387 1795324", "4",
            "@@DISK@@",
            "Filesystem 1-blocks Used Available Capacity Mounted on",
            "/dev/nvme0n1p2 500000000000 90000000000 386000000000  19% /",
            "/dev/sdb1 1000 250 750 25% /mnt/my disk");

        // nvidia-smi --query-gpu=index,name,utilization.gpu,memory.used,memory.total --format=csv,noheader,nounits
        const string GpuSection = "@@GPU@@\n0, NVIDIA GeForce RTX 3090, 35, 6144, 24576\n1, NVIDIA A100-SXM4-40GB, 0, 0, 40960\n";

        [Fact]
        public void Build_ParsesGpusAndKeepsHistory()
        {
            var c = new Collector();
            var t0 = DateTime.Now;
            var snap = c.Build(Output(Stats(1_000, 100_000), "cpu  100 0 100 800 0 0 0 0 0 0") + "\n" + GpuSection, t0);

            Assert.Equal(2, snap.Gpus.Count);
            var g = snap.Gpus[0];
            Assert.Equal(0, g.Index);
            Assert.Equal("NVIDIA GeForce RTX 3090", g.Name);
            Assert.Equal(35, g.Utilization.Value, 6);
            Assert.Equal(6144L * 1048576, g.MemUsed);
            Assert.Equal(24576L * 1048576, g.MemTotal);
            Assert.Equal(25, g.MemPercent.Value, 6);
            Assert.Equal(2, snap.Disks.Count);                     // GPU 줄이 디스크로 섞이지 않는다

            c.Build(Output(Stats(2_000, 200_000), "cpu  130 0 110 850 10 0 0 0 0 0") + "\n" + GpuSection, t0.AddSeconds(3));
            Assert.Equal(new[] { 0, 1 }, c.Gpu.Keys);
            Assert.Equal(2, c.Gpu[0].Util.Count);
            Assert.Equal(2, c.Gpu[1].Mem.Count);
            Assert.Equal(0, c.Gpu[1].Mem[1].Value, 6);
        }

        [Fact]
        public void Build_NoGpu_EmptyListNoHistory()
        {
            var c = new Collector();
            var snap = c.Build(Output(Stats(1_000, 100_000), "cpu  100 0 100 800 0 0 0 0 0 0"), DateTime.Now);
            Assert.Empty(snap.Gpus);
            Assert.Empty(c.Gpu);
            Assert.Empty(snap.Warnings);
        }

        [Fact]
        public void ParseGpus_NotAvailableValuesAndCommaInName()
        {
            // 사용률·메모리를 못 주는 GPU 는 [N/A]. 이름에 쉼표가 있어도 앞(index)·뒤 3칸으로 자른다. 오류 문구 줄은 버린다
            var gpus = RemoteScript.ParseGpus(new[]
            {
                "0, Tesla K80, rev 2, [N/A], 100, 11441",
                "1, NVIDIA GH200 480GB, 12, [N/A], [N/A]",
                "NVIDIA-SMI has failed because it couldn't communicate with the NVIDIA driver.",
            });
            Assert.Equal(2, gpus.Count);
            Assert.Equal("Tesla K80, rev 2", gpus[0].Name);
            Assert.Null(gpus[0].Utilization);
            Assert.Equal(100L * 1048576, gpus[0].MemUsed);
            Assert.Equal(12, gpus[1].Utilization.Value, 6);
            Assert.Null(gpus[1].MemPercent);
        }

        [Fact]
        public void Build_GpuQueryFailed_WarningNotError()
        {
            // GPU 를 못 읽어도 갱신은 실패하지 않고 경고만 남는다
            var snap = new Collector().Build(Output(Stats(1_000, 100_000), "cpu  100 0 100 800 0 0 0 0 0 0") +
                "\n@@WARN@@ GPU 정보를 읽지 못했습니다: NVIDIA-SMI has failed\n", DateTime.Now);
            Assert.Empty(snap.Gpus);
            Assert.Equal(2, snap.Containers.Count);
            Assert.Contains("GPU", Assert.Single(snap.Warnings));
        }

        [Fact]
        public void CollectScript_QueriesNvidiaSmiWithTimeout()
        {
            Assert.Contains("nvidia-smi --query-gpu=index,name,utilization.gpu,memory.used,memory.total --format=csv,noheader,nounits", RemoteScript.Collect);
            Assert.Contains("timeout 5", RemoteScript.Collect);
        }

        /// <summary>갱신 스크립트의 GPU 부분을 실제 sh 로, 가짜 nvidia-smi 를 PATH 앞에 두고 돌린다(정상·실패·없음). Git for Windows 의 sh 가 없으면 건너뜀.</summary>
        [Theory]
        [InlineData("echo '0, Fake GPU, 7, 100, 1000'", "@@GPU@@\n0, Fake GPU, 7, 100, 1000")]
        [InlineData("echo 'NVIDIA-SMI has failed'; exit 9", "@@WARN@@ GPU 정보를 읽지 못했습니다: NVIDIA-SMI has failed")]
        [InlineData(null, "")]
        public void CollectScript_GpuPartRunsInRealShell(string fakeBody, string expected)
        {
            const string sh = @"C:\Program Files\Git\usr\bin\sh.exe";
            if (!System.IO.File.Exists(sh)) return;
            var dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "dm-gpu-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(dir);
            try
            {
                if (fakeBody != null)
                    System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "nvidia-smi"), "#!/bin/sh\n" + fakeBody + "\n");
                var lines = RemoteScript.Collect.Split('\n');
                var gpuPart = string.Join("\n", lines.SkipWhile(l => !l.Contains("nvidia-smi >/dev/null")));
                var psi = new System.Diagnostics.ProcessStartInfo(sh) { RedirectStandardOutput = true, UseShellExecute = false };
                psi.ArgumentList.Add("-c");
                // 가짜 nvidia-smi 폴더를 PATH 맨 앞에(없음 시험은 진짜 nvidia-smi 가 PATH 에 없다고 보고 빈 폴더만)
                psi.ArgumentList.Add("chmod +x \"$0\"/nvidia-smi 2>/dev/null; PATH=\"$0:/usr/bin:/bin\"\n" + gpuPart);
                psi.ArgumentList.Add("/" + char.ToLowerInvariant(dir[0]) + dir.Substring(2).Replace('\\', '/')); // C:\x → /c/x (PATH 의 : 와 겹치지 않게)
                psi.StandardOutputEncoding = System.Text.Encoding.UTF8;
                using var p = System.Diagnostics.Process.Start(psi);
                var output = p.StandardOutput.ReadToEnd().Replace("\r", "").Trim();
                p.WaitForExit();
                Assert.Equal(expected, output);
            }
            finally { System.IO.Directory.Delete(dir, true); }
        }

        [Fact]
        public void Build_ParsesContainersHostAndDisks()
        {
            var c = new Collector();
            var snap = c.Build(Output(Stats(1_000, 100_000), "cpu  100 0 100 800 0 0 0 0 0 0"), DateTime.Now);

            Assert.Equal(2, snap.Containers.Count);
            var web = snap.Containers.Single(x => x.Name == "web");
            Assert.True(web.HasStats);
            Assert.Null(web.CpuPercent);                       // 첫 표본은 비교 대상이 없다
            Assert.Equal(100_000_000, web.MemUsed);            // usage - inactive_file
            Assert.Equal(1001, web.NetRx);
            Assert.Equal(2002, web.NetTx);
            Assert.Equal(15, web.BlockRead);
            Assert.Equal(20, web.BlockWrite);
            Assert.Equal(7, web.Pids);
            Assert.Equal("8080→80/tcp, 443/tcp", web.Ports);   // IPv6 중복 제외
            Assert.False(snap.Containers.Single(x => x.Name == "old").HasStats);

            Assert.Null(snap.Host.CpuPercent);
            Assert.Equal(25, snap.Host.MemPercent, 3);
            Assert.Equal("0.60 1.02 1.10", snap.Host.LoadAverage);
            Assert.Equal(4, snap.Host.Cores);

            Assert.Equal(2, snap.Disks.Count);
            Assert.Equal("/mnt/my disk", snap.Disks[1].Mount);
            Assert.Equal(25, snap.Disks[1].Percent, 3);
        }

        [Fact]
        public void Build_SecondSample_ComputesCpuFromDeltas()
        {
            var c = new Collector();
            var t0 = DateTime.Now;
            c.Build(Output(Stats(1_000, 100_000), "cpu  100 0 100 800 0 0 0 0 0 0"), t0);
            // 컨테이너: 시스템 전체 증가 10,000 중 2,500 → 호스트 전체의 25%, 4코어 기준 1코어
            // 호스트: 전체 증가 100 중 idle+iowait 60(iowait 10) → 사용률 40%, iowait 10%
            var snap = c.Build(Output(Stats(3_500, 110_000), "cpu  130 0 110 850 10 0 0 0 0 0"), t0.AddSeconds(3));

            var web = snap.Containers.Single(x => x.Name == "web");
            Assert.Equal(25, web.CpuPercent.Value, 6);
            Assert.Equal(1, web.CpuCores.Value, 6);
            Assert.Equal(40, snap.Host.CpuPercent.Value, 6);
            Assert.Equal(10, snap.Host.IoWaitPercent.Value, 6);

            Assert.Single(c.HostCpu);
            Assert.Single(c.TotalCpu);
            Assert.Equal(2, c.PerContainer["web"].Mem.Count);
        }

        [Fact]
        public void Build_RemoteError_Throws()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                new Collector().Build("@@ERR@@ 서버에 curl 이 없습니다\n@@PS@@\n[]", DateTime.Now));
            Assert.Contains("curl", ex.Message);
        }

        [Fact]
        public void ParseStats_CgroupV1MemoryKey()
        {
            var s = RemoteScript.ParseStats("{\"id\":\"x\",\"memory_stats\":{\"usage\":1000,\"limit\":4000,\"stats\":{\"total_inactive_file\":200}}}");
            Assert.Equal(800, s.MemUsed);
            Assert.Equal(4000, s.MemLimit);
        }

        [Fact]
        public void CpuBetween_NoProgress_ReturnsNull()
        {
            var a = new long[] { 1, 2, 3, 4, 5, 6, 7, 8 };
            Assert.Null(RemoteScript.CpuBetween(a, a));
            Assert.Null(RemoteScript.CpuBetween(null, a));
        }

        [Theory]
        [InlineData(0.3, 0.5)]
        [InlineData(7, 10)]
        [InlineData(11, 20)]
        [InlineData(23, 25)]
        [InlineData(260, 500)]
        public void NiceCeiling(double value, double expected) => Assert.Equal(expected, TrendChart.NiceCeiling(value), 6);
    }
}
