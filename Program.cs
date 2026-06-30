using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CFIPSelector
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly TextBox rangesBox = new TextBox();
        private readonly NumericUpDown sampleLimitBox = new NumericUpDown();
        private readonly NumericUpDown threadBox = new NumericUpDown();
        private readonly NumericUpDown portBox = new NumericUpDown();
        private readonly NumericUpDown attemptsBox = new NumericUpDown();
        private readonly NumericUpDown timeoutBox = new NumericUpDown();
        private readonly NumericUpDown speedBytesBox = new NumericUpDown();
        private readonly CheckBox speedCheck = new CheckBox();
        private readonly TextBox hostBox = new TextBox();
        private readonly Button defaultsButton = new Button();
        private readonly Button startButton = new Button();
        private readonly Button cancelButton = new Button();
        private readonly Button exportButton = new Button();
        private readonly DataGridView grid = new DataGridView();
        private readonly ProgressBar progress = new ProgressBar();
        private readonly Label statusLabel = new Label();
        private readonly Label availableLabel = new Label();
        private readonly Label bestLabel = new Label();
        private readonly Label testedLabel = new Label();
        private readonly List<Result> results = new List<Result>();
        private CancellationTokenSource cts;

        private static readonly Color Bg = Color.FromArgb(18, 22, 31);
        private static readonly Color PanelBg = Color.FromArgb(28, 34, 46);
        private static readonly Color PanelBg2 = Color.FromArgb(35, 42, 56);
        private static readonly Color Accent = Color.FromArgb(76, 201, 240);
        private static readonly Color Accent2 = Color.FromArgb(82, 221, 166);
        private static readonly Color TextMain = Color.FromArgb(238, 243, 250);
        private static readonly Color TextMuted = Color.FromArgb(156, 169, 190);
        private static readonly Color Border = Color.FromArgb(52, 63, 82);

        private const string DefaultRanges =
@"173.245.48.0/20
103.21.244.0/22
103.22.200.0/22
103.31.4.0/22
141.101.64.0/18
108.162.192.0/18
190.93.240.0/20
188.114.96.0/20
197.234.240.0/22
198.41.128.0/17
162.158.0.0/15
104.16.0.0/13
104.24.0.0/14
172.64.0.0/13
131.0.72.0/22";

        public MainForm()
        {
            Text = "CF IP Optimizer";
            Width = 1180;
            Height = 820;
            MinimumSize = new Size(1040, 720);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Bg;
            ForeColor = TextMain;
            StartPosition = FormStartPosition.CenterScreen;

            BuildUi();
            rangesBox.Text = DefaultRanges;
            cancelButton.Enabled = false;
            exportButton.Enabled = false;
        }

        private void BuildUi()
        {
            var root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = Bg;
            root.Padding = new Padding(18);
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 206));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 86));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            Controls.Add(root);

            var header = new TableLayoutPanel();
            header.Dock = DockStyle.Fill;
            header.ColumnCount = 2;
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
            header.BackColor = Bg;
            root.Controls.Add(header, 0, 0);

            var title = new Label();
            title.Text = "CF IP Optimizer";
            title.Font = new Font("Microsoft YaHei UI", 21F, FontStyle.Bold);
            title.ForeColor = TextMain;
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            header.Controls.Add(title, 0, 0);

            var sub = new Label();
            sub.Text = "Latency + HTTPS speed test, custom IP ranges";
            sub.ForeColor = TextMuted;
            sub.Dock = DockStyle.Fill;
            sub.TextAlign = ContentAlignment.MiddleRight;
            header.Controls.Add(sub, 1, 0);

            var top = new TableLayoutPanel();
            top.Dock = DockStyle.Fill;
            top.ColumnCount = 2;
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
            top.Padding = new Padding(0, 0, 0, 8);
            root.Controls.Add(top, 0, 1);

            var left = MakePanel("IP / CIDR ranges");
            rangesBox.Multiline = true;
            rangesBox.ScrollBars = ScrollBars.Vertical;
            rangesBox.BorderStyle = BorderStyle.None;
            rangesBox.Dock = DockStyle.Fill;
            rangesBox.BackColor = Color.FromArgb(22, 27, 38);
            rangesBox.ForeColor = TextMain;
            rangesBox.Font = new Font("Consolas", 10F);
            rangesBox.Margin = new Padding(12);
            left.Controls.Add(rangesBox);
            top.Controls.Add(left, 0, 0);

            var settings = MakePanel("Test settings");
            top.Controls.Add(settings, 1, 0);

            var panel = new TableLayoutPanel();
            panel.Dock = DockStyle.Fill;
            panel.Padding = new Padding(14, 18, 14, 12);
            panel.ColumnCount = 4;
            panel.RowCount = 5;
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            settings.Controls.Add(panel);

            AddNumber(panel, "Sample", sampleLimitBox, 0, 0, 1, 1000000, 256);
            AddNumber(panel, "Threads", threadBox, 2, 0, 1, 512, 64);
            AddNumber(panel, "Port", portBox, 0, 1, 1, 65535, 443);
            AddNumber(panel, "Attempts", attemptsBox, 2, 1, 1, 20, 3);
            AddNumber(panel, "Timeout", timeoutBox, 0, 2, 100, 20000, 1500);
            AddNumber(panel, "Speed KB", speedBytesBox, 2, 2, 64, 102400, 2048);

            speedCheck.Text = "HTTPS speed test";
            speedCheck.Dock = DockStyle.Fill;
            speedCheck.Checked = true;
            speedCheck.ForeColor = TextMain;
            panel.Controls.Add(speedCheck, 0, 3);
            panel.SetColumnSpan(speedCheck, 2);

            panel.Controls.Add(MakeLabel("SNI host"), 2, 3);
            StyleTextBox(hostBox);
            hostBox.Text = "speed.cloudflare.com";
            panel.Controls.Add(hostBox, 3, 3);

            defaultsButton.Text = "Load Cloudflare Defaults";
            StyleButton(defaultsButton, PanelBg2, TextMain);
            defaultsButton.Dock = DockStyle.Fill;
            defaultsButton.Click += delegate { rangesBox.Text = DefaultRanges; };
            panel.Controls.Add(defaultsButton, 0, 4);
            panel.SetColumnSpan(defaultsButton, 4);

            var commandRow = new TableLayoutPanel();
            commandRow.Dock = DockStyle.Fill;
            commandRow.ColumnCount = 5;
            commandRow.RowCount = 1;
            commandRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
            commandRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 104));
            commandRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
            commandRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            commandRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310));
            commandRow.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            commandRow.Padding = new Padding(0, 12, 0, 14);
            root.Controls.Add(commandRow, 0, 2);

            startButton.Text = "Start";
            StyleButton(startButton, Accent, Color.FromArgb(7, 19, 28));
            startButton.Click += delegate { StartTest(); };
            commandRow.Controls.Add(startButton, 0, 0);

            cancelButton.Text = "Stop";
            StyleButton(cancelButton, Color.FromArgb(78, 89, 108), TextMain);
            cancelButton.Click += delegate { if (cts != null) cts.Cancel(); };
            commandRow.Controls.Add(cancelButton, 1, 0);

            exportButton.Text = "Export CSV";
            StyleButton(exportButton, Accent2, Color.FromArgb(8, 26, 20));
            exportButton.Click += delegate { ExportCsv(); };
            commandRow.Controls.Add(exportButton, 2, 0);

            var stats = new TableLayoutPanel();
            stats.Dock = DockStyle.Fill;
            stats.ColumnCount = 3;
            stats.RowCount = 1;
            stats.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            stats.Margin = new Padding(8, 0, 0, 0);
            commandRow.Controls.Add(stats, 4, 0);
            MakeStat(stats, testedLabel, "0", "tested", 0);
            MakeStat(stats, availableLabel, "0", "available", 1);
            MakeStat(stats, bestLabel, "-", "best MB/s", 2);

            StyleGrid();
            root.Controls.Add(grid, 0, 3);

            var bottom = new TableLayoutPanel();
            bottom.Dock = DockStyle.Fill;
            bottom.ColumnCount = 2;
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
            root.Controls.Add(bottom, 0, 4);

            statusLabel.Text = "Ready";
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.ForeColor = TextMuted;
            bottom.Controls.Add(statusLabel, 0, 0);

            progress.Dock = DockStyle.Fill;
            progress.Style = ProgressBarStyle.Continuous;
            bottom.Controls.Add(progress, 1, 0);
        }

        private static Panel MakePanel(string titleText)
        {
            var outer = new Panel();
            outer.Dock = DockStyle.Fill;
            outer.BackColor = PanelBg;
            outer.Padding = new Padding(1);

            var inner = new TableLayoutPanel();
            inner.Dock = DockStyle.Fill;
            inner.BackColor = PanelBg;
            inner.RowCount = 2;
            inner.ColumnCount = 1;
            inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            outer.Controls.Add(inner);

            var title = new Label();
            title.Text = titleText;
            title.Dock = DockStyle.Fill;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            title.ForeColor = TextMain;
            title.Padding = new Padding(12, 0, 0, 0);
            inner.Controls.Add(title, 0, 0);

            var content = new Panel();
            content.Dock = DockStyle.Fill;
            content.BackColor = PanelBg;
            inner.Controls.Add(content, 0, 1);
            return content;
        }

        private static void MakeStat(TableLayoutPanel parent, Label value, string text, string caption, int col)
        {
            var box = new TableLayoutPanel();
            box.Dock = DockStyle.Fill;
            box.BackColor = PanelBg;
            box.RowCount = 2;
            box.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
            box.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
            box.MinimumSize = new Size(0, 50);
            box.Margin = new Padding(4, 0, 0, 0);
            value.Text = text;
            value.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            value.ForeColor = Accent;
            value.Dock = DockStyle.Fill;
            value.TextAlign = ContentAlignment.BottomCenter;
            var cap = new Label();
            cap.Text = caption;
            cap.Font = new Font("Microsoft YaHei UI", 7.5F);
            cap.ForeColor = TextMuted;
            cap.Dock = DockStyle.Fill;
            cap.TextAlign = ContentAlignment.TopCenter;
            box.Controls.Add(value, 0, 0);
            box.Controls.Add(cap, 0, 1);
            parent.Controls.Add(box, col, 0);
        }

        private static Label MakeLabel(string text)
        {
            return new Label { Text = text, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill, ForeColor = TextMuted };
        }

        private static void AddNumber(TableLayoutPanel panel, string label, NumericUpDown input, int col, int row, int min, int max, int value)
        {
            panel.Controls.Add(MakeLabel(label), col, row);
            input.Minimum = min;
            input.Maximum = max;
            input.Value = value;
            input.Dock = DockStyle.Fill;
            input.BackColor = Color.FromArgb(22, 27, 38);
            input.ForeColor = TextMain;
            input.BorderStyle = BorderStyle.FixedSingle;
            panel.Controls.Add(input, col + 1, row);
        }

        private static void StyleTextBox(TextBox input)
        {
            input.Dock = DockStyle.Fill;
            input.BackColor = Color.FromArgb(22, 27, 38);
            input.ForeColor = TextMain;
            input.BorderStyle = BorderStyle.FixedSingle;
        }

        private static void StyleButton(Button button, Color back, Color fore)
        {
            button.Dock = DockStyle.Fill;
            button.MinimumSize = new Size(0, 50);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = back;
            button.ForeColor = fore;
            button.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.UseCompatibleTextRendering = false;
            button.Margin = new Padding(0, 0, 10, 0);
        }

        private void StyleGrid()
        {
            grid.Dock = DockStyle.Fill;
            grid.Margin = new Padding(0, 4, 0, 0);
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.RowHeadersVisible = false;
            grid.BackgroundColor = Bg;
            grid.BorderStyle = BorderStyle.None;
            grid.EnableHeadersVisualStyles = false;
            grid.GridColor = Border;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(31, 39, 55);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = TextMain;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(31, 39, 55);
            grid.DefaultCellStyle.BackColor = Color.FromArgb(22, 27, 38);
            grid.DefaultCellStyle.ForeColor = TextMain;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(46, 88, 110);
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(26, 32, 44);
            grid.RowTemplate.Height = 30;
            grid.Columns.Add("IP", "IP");
            grid.Columns.Add("Latency", "Latency ms");
            grid.Columns.Add("Loss", "Loss");
            grid.Columns.Add("Speed", "Speed MB/s");
            grid.Columns.Add("Remark", "Status");
        }

        private void StartTest()
        {
            List<IPAddress> ips;
            try
            {
                ips = RangeParser.Parse(rangesBox.Text, (int)sampleLimitBox.Value);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Invalid range", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (ips.Count == 0)
            {
                MessageBox.Show(this, "No testable IPs were found.", "Tip", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            results.Clear();
            grid.Rows.Clear();
            progress.Value = 0;
            progress.Maximum = ips.Count;
            testedLabel.Text = "0";
            availableLabel.Text = "0";
            bestLabel.Text = "-";
            cts = new CancellationTokenSource();
            ToggleRunning(true);

            var options = new TestOptions
            {
                Port = (int)portBox.Value,
                Attempts = (int)attemptsBox.Value,
                TimeoutMs = (int)timeoutBox.Value,
                Threads = (int)threadBox.Value,
                TestSpeed = speedCheck.Checked,
                SpeedBytes = (int)speedBytesBox.Value * 1024,
                SpeedHost = hostBox.Text.Trim()
            };

            Task.Factory.StartNew(delegate { RunTests(ips, options, cts.Token); });
        }

        private void RunTests(List<IPAddress> ips, TestOptions options, CancellationToken token)
        {
            var queue = new ConcurrentQueue<IPAddress>(ips);
            int done = 0;
            int workers = Math.Min(options.Threads, ips.Count);
            var tasks = new List<Task>();

            for (int i = 0; i < workers; i++)
            {
                tasks.Add(Task.Factory.StartNew(delegate
                {
                    IPAddress ip;
                    while (!token.IsCancellationRequested && queue.TryDequeue(out ip))
                    {
                        var result = Tester.Test(ip, options, token);
                        int current = Interlocked.Increment(ref done);
                        BeginInvoke((Action)delegate { AddResult(result, current, ips.Count); });
                    }
                }, token));
            }

            try { Task.WaitAll(tasks.ToArray()); }
            catch { }

            BeginInvoke((Action)delegate
            {
                SortGrid();
                ToggleRunning(false);
                statusLabel.Text = token.IsCancellationRequested
                    ? "Stopped. Finished " + done + " / " + ips.Count
                    : "Finished. " + results.Count(r => r.Success) + " usable IPs.";
            });
        }

        private void AddResult(Result result, int done, int total)
        {
            results.Add(result);
            if (result.Success) AddRow(result);

            progress.Value = Math.Min(done, progress.Maximum);
            int usable = results.Count(r => r.Success);
            testedLabel.Text = done.ToString(CultureInfo.InvariantCulture);
            availableLabel.Text = usable.ToString(CultureInfo.InvariantCulture);
            double best = results.Where(r => r.Success).Select(r => r.SpeedMbps).DefaultIfEmpty(0).Max();
            bestLabel.Text = best > 0 ? best.ToString("0.00", CultureInfo.InvariantCulture) : "-";
            statusLabel.Text = "Testing " + done + " / " + total + ", usable " + usable;

            if (done % 25 == 0) SortGrid();
        }

        private void AddRow(Result r)
        {
            int index = grid.Rows.Add(r.IP, r.AverageLatency.ToString("0.0", CultureInfo.InvariantCulture),
                r.LossRate.ToString("P0", CultureInfo.InvariantCulture),
                r.SpeedMbps > 0 ? r.SpeedMbps.ToString("0.00", CultureInfo.InvariantCulture) : "-",
                r.Remark);
            if (r.SpeedMbps > 0) grid.Rows[index].Cells[3].Style.ForeColor = Accent2;
            if (r.Remark.IndexOf("fallback", StringComparison.OrdinalIgnoreCase) >= 0 ||
                r.Remark.IndexOf("partial", StringComparison.OrdinalIgnoreCase) >= 0)
                grid.Rows[index].Cells[4].Style.ForeColor = Color.FromArgb(255, 210, 128);
        }

        private void SortGrid()
        {
            grid.Rows.Clear();
            foreach (var r in results.Where(x => x.Success).OrderByDescending(x => x.SpeedMbps).ThenBy(x => x.AverageLatency))
            {
                AddRow(r);
            }
            exportButton.Enabled = results.Any(r => r.Success);
        }

        private void ToggleRunning(bool running)
        {
            startButton.Enabled = !running;
            cancelButton.Enabled = running;
            rangesBox.Enabled = !running;
            defaultsButton.Enabled = !running;
            hostBox.Enabled = !running;
            speedCheck.Enabled = !running;
        }

        private void ExportCsv()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "CFIPOptimizer");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "cfip-results-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv");
            using (var writer = new StreamWriter(path, false, new UTF8Encoding(true)))
            {
                writer.WriteLine("IP,AverageLatencyMs,LossRate,SpeedMBps,Remark");
                foreach (var r in results.Where(x => x.Success).OrderByDescending(x => x.SpeedMbps).ThenBy(x => x.AverageLatency))
                {
                    writer.WriteLine(string.Join(",", new[]
                    {
                        r.IP,
                        r.AverageLatency.ToString("0.0", CultureInfo.InvariantCulture),
                        r.LossRate.ToString("0.00", CultureInfo.InvariantCulture),
                        r.SpeedMbps.ToString("0.00", CultureInfo.InvariantCulture),
                        Csv(r.Remark)
                    }));
                }
            }
            MessageBox.Show(this, "Exported: " + path, "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static string Csv(string value)
        {
            if (value == null) return "";
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }

    internal sealed class TestOptions
    {
        public int Port;
        public int Attempts;
        public int TimeoutMs;
        public int Threads;
        public bool TestSpeed;
        public int SpeedBytes;
        public string SpeedHost;
    }

    internal sealed class Result
    {
        public string IP;
        public bool Success;
        public double AverageLatency;
        public double LossRate;
        public double SpeedMbps;
        public string Remark;
    }

    internal sealed class SpeedResult
    {
        public double Mbps;
        public string Remark;
    }

    internal static class Tester
    {
        public static Result Test(IPAddress ip, TestOptions options, CancellationToken token)
        {
            var latencies = new List<double>();
            int failed = 0;
            for (int i = 0; i < options.Attempts && !token.IsCancellationRequested; i++)
            {
                double ms;
                if (TcpPing(ip, options.Port, options.TimeoutMs, out ms)) latencies.Add(ms);
                else failed++;
            }

            if (latencies.Count == 0)
            {
                return new Result { IP = ip.ToString(), Success = false, LossRate = 1, Remark = "TCP failed" };
            }

            double speed = 0;
            string remark = "TCP only";
            if (options.TestSpeed && !token.IsCancellationRequested)
            {
                var sr = DownloadSpeedWithFallback(ip, options.SpeedHost, options.SpeedBytes, Math.Max(3000, options.TimeoutMs * 5), token);
                speed = sr.Mbps;
                remark = sr.Remark;
            }

            return new Result
            {
                IP = ip.ToString(),
                Success = true,
                AverageLatency = latencies.Average(),
                LossRate = (double)failed / Math.Max(1, options.Attempts),
                SpeedMbps = speed,
                Remark = remark
            };
        }

        private static bool TcpPing(IPAddress ip, int port, int timeoutMs, out double ms)
        {
            ms = 0;
            using (var client = new TcpClient(AddressFamily.InterNetwork))
            {
                var sw = Stopwatch.StartNew();
                IAsyncResult ar = client.BeginConnect(ip, port, null, null);
                bool ok = ar.AsyncWaitHandle.WaitOne(timeoutMs);
                sw.Stop();
                if (!ok) return false;
                try
                {
                    client.EndConnect(ar);
                    ms = sw.Elapsed.TotalMilliseconds;
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        private static SpeedResult DownloadSpeedWithFallback(IPAddress ip, string host, int bytes, int timeoutMs, CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(host)) host = "speed.cloudflare.com";
            string[] paths =
            {
                "/__down?bytes=" + bytes.ToString(CultureInfo.InvariantCulture),
                "/cdn-cgi/trace",
                "/"
            };

            string last = "";
            for (int i = 0; i < paths.Length && !token.IsCancellationRequested; i++)
            {
                string note;
                double mbps = DownloadSpeed(ip, host, paths[i], bytes, timeoutMs, token, out note);
                if (mbps > 0)
                {
                    return new SpeedResult
                    {
                        Mbps = mbps,
                        Remark = i == 0 ? note : note + " fallback"
                    };
                }
                last = note;
            }

            return new SpeedResult { Mbps = 0, Remark = "speed failed: " + last };
        }

        private static double DownloadSpeed(IPAddress ip, string host, string path, int bytes, int timeoutMs, CancellationToken token, out string remark)
        {
            remark = "no data";
            int total = 0;
            Stopwatch sw = new Stopwatch();

            try
            {
                using (var client = new TcpClient(AddressFamily.InterNetwork))
                {
                    var ar = client.BeginConnect(ip, 443, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeoutMs))
                    {
                        remark = "connect timeout";
                        return 0;
                    }
                    client.EndConnect(ar);
                    client.ReceiveTimeout = timeoutMs;
                    client.SendTimeout = timeoutMs;
                    client.NoDelay = true;

                    using (var ssl = new SslStream(client.GetStream(), false, delegate { return true; }))
                    {
                        try
                        {
                            ssl.AuthenticateAsClient(host, null, SslProtocols.Tls12, false);
                        }
                        catch
                        {
                            ssl.AuthenticateAsClient(host);
                        }

                        string req = "GET " + path + " HTTP/1.1\r\nHost: " + host + "\r\nConnection: close\r\nAccept: */*\r\nUser-Agent: CFIPOptimizer/2.0\r\n\r\n";
                        byte[] request = Encoding.ASCII.GetBytes(req);
                        ssl.Write(request, 0, request.Length);
                        ssl.Flush();

                        var buffer = new byte[64 * 1024];
                        bool headerDone = false;
                        var header = new List<byte>();
                        sw.Start();

                        while (!token.IsCancellationRequested)
                        {
                            int read;
                            try
                            {
                                read = ssl.Read(buffer, 0, buffer.Length);
                            }
                            catch (IOException)
                            {
                                remark = total > 0 ? "partial timeout" : "read timeout";
                                break;
                            }

                            if (read <= 0) break;

                            if (!headerDone)
                            {
                                for (int i = 0; i < read; i++) header.Add(buffer[i]);
                                int pos = IndexOfHeaderEnd(header);
                                if (pos >= 0)
                                {
                                    headerDone = true;
                                    total += Math.Max(0, header.Count - pos - 4);
                                }
                            }
                            else
                            {
                                total += read;
                            }

                            if (total >= bytes) break;
                        }
                    }
                }
            }
            catch (AuthenticationException)
            {
                remark = "TLS failed";
                return 0;
            }
            catch (SocketException)
            {
                remark = "socket failed";
                return 0;
            }
            catch (IOException)
            {
                if (total <= 0)
                {
                    remark = "io failed";
                    return 0;
                }
                remark = "partial io";
            }
            catch
            {
                if (total <= 0)
                {
                    remark = "request failed";
                    return 0;
                }
                remark = "partial";
            }
            finally
            {
                if (sw.IsRunning) sw.Stop();
            }

            if (total <= 0 || sw.Elapsed.TotalSeconds <= 0) return 0;
            if (remark == "no data") remark = total >= bytes ? "OK" : "partial";
            return total / 1024.0 / 1024.0 / sw.Elapsed.TotalSeconds;
        }

        private static int IndexOfHeaderEnd(List<byte> data)
        {
            for (int i = 3; i < data.Count; i++)
            {
                if (data[i - 3] == 13 && data[i - 2] == 10 && data[i - 1] == 13 && data[i] == 10)
                    return i - 3;
            }
            return -1;
        }
    }

    internal static class RangeParser
    {
        public static List<IPAddress> Parse(string text, int sampleLimitPerRange)
        {
            var list = new List<IPAddress>();
            var seen = new HashSet<string>();
            var parts = text.Split(new[] { '\r', '\n', ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in parts)
            {
                string item = raw.Trim();
                if (item.StartsWith("#")) continue;
                foreach (var ip in Expand(item, sampleLimitPerRange))
                {
                    string key = ip.ToString();
                    if (seen.Add(key)) list.Add(ip);
                }
            }
            return list;
        }

        private static IEnumerable<IPAddress> Expand(string item, int limit)
        {
            if (item.Contains("/"))
            {
                string[] parts = item.Split('/');
                if (parts.Length != 2) throw new FormatException("Invalid CIDR: " + item);
                IPAddress baseIp;
                int prefix;
                if (!IPAddress.TryParse(parts[0], out baseIp) || !int.TryParse(parts[1], out prefix) || prefix < 0 || prefix > 32)
                    throw new FormatException("Invalid CIDR: " + item);

                uint ip = ToUInt(baseIp);
                uint mask = prefix == 0 ? 0 : uint.MaxValue << (32 - prefix);
                uint start = ip & mask;
                uint count = prefix == 32 ? 1u : (uint)(1L << (32 - prefix));
                uint usableStart = count > 2 ? start + 1 : start;
                uint usableCount = count > 2 ? count - 2 : count;
                uint take = limit <= 0 ? usableCount : Math.Min(usableCount, (uint)limit);

                if (take >= usableCount)
                {
                    for (uint i = 0; i < usableCount; i++) yield return FromUInt(usableStart + i);
                }
                else
                {
                    double step = usableCount / (double)take;
                    for (uint i = 0; i < take; i++) yield return FromUInt(usableStart + (uint)Math.Floor(i * step));
                }
            }
            else if (item.Contains("-"))
            {
                string[] parts = item.Split('-');
                if (parts.Length != 2) throw new FormatException("Invalid IP range: " + item);
                IPAddress a, b;
                if (!IPAddress.TryParse(parts[0], out a) || !IPAddress.TryParse(parts[1], out b))
                    throw new FormatException("Invalid IP range: " + item);
                uint start = ToUInt(a);
                uint end = ToUInt(b);
                if (end < start) throw new FormatException("Invalid range order: " + item);
                uint total = end - start + 1;
                uint take = limit <= 0 ? total : Math.Min(total, (uint)limit);
                double step = total / (double)take;
                for (uint i = 0; i < take; i++) yield return FromUInt(start + (uint)Math.Floor(i * step));
            }
            else
            {
                IPAddress ip;
                if (!IPAddress.TryParse(item, out ip)) throw new FormatException("Invalid IP: " + item);
                yield return ip;
            }
        }

        private static uint ToUInt(IPAddress ip)
        {
            byte[] b = ip.GetAddressBytes();
            if (b.Length != 4) throw new FormatException("IPv4 only: " + ip);
            return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
        }

        private static IPAddress FromUInt(uint value)
        {
            return new IPAddress(new byte[]
            {
                (byte)(value >> 24),
                (byte)(value >> 16),
                (byte)(value >> 8),
                (byte)value
            });
        }
    }
}
