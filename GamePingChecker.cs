using System;
using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

public class GamePingForm : Form
{
    private Label lblHeader;
    private Label lblSubHeader;
    private Label lblNetworkInfo;
    private Label lblSummary;

    // Game & Browsing Cards
    private Label lblGenshin;
    private Label lblEfootball;
    private Label lblValorant;
    private Label lblMlbb;
    private Label lblRoblox;
    private Label lblBrowsing;

    private Button btnPauseResume;
    private Button btnRefreshNetwork;

    private Thread workerThread;
    private volatile bool isRunning = true;
    private volatile bool isPaused = false;
    private volatile bool isRefreshingIp = false;

    // Traffic measurement
    private long lastBytesRecv = 0;
    private long lastBytesSent = 0;
    private DateTime lastTime = DateTime.UtcNow;

    private string publicIp = "Mendeteksi...";
    private string ispName = "Mendeteksi ISP...";

    private class TimeoutWebClient : WebClient
    {
        private readonly int timeoutMs;
        public TimeoutWebClient(int timeoutMs) { this.timeoutMs = timeoutMs; }
        protected override WebRequest GetWebRequest(Uri address)
        {
            WebRequest req = base.GetWebRequest(address);
            if (req != null) req.Timeout = timeoutMs;
            return req;
        }
    }

    [STAThread]
    public static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new GamePingForm());
    }

    public GamePingForm()
    {
        this.Text = "Ping Checker by Aizztea - v1.0.3";
        this.Size = new Size(520, 680);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(20, 22, 28);
        this.ForeColor = Color.White;
        this.DoubleBuffered = true;

        try
        {
            this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch {}

        // Title: Ping Checker by Aizztea
        lblHeader = new Label();
        lblHeader.Text = "PING CHECKER BY AIZZTEA";
        lblHeader.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        lblHeader.ForeColor = Color.FromArgb(80, 180, 255);
        lblHeader.Location = new Point(20, 12);
        lblHeader.Size = new Size(465, 26);
        lblHeader.TextAlign = ContentAlignment.MiddleCenter;
        this.Controls.Add(lblHeader);

        // Subheader: IP Publik & Provider / ISP
        lblNetworkInfo = new Label();
        lblNetworkInfo.Text = "IP: Memuat... | ISP: Memuat... | Down: 0 KB/s | Up: 0 KB/s";
        lblNetworkInfo.Font = new Font("Segoe UI", 8.8f, FontStyle.Regular);
        lblNetworkInfo.ForeColor = Color.FromArgb(160, 175, 195);
        lblNetworkInfo.Location = new Point(20, 42);
        lblNetworkInfo.Size = new Size(465, 22);
        lblNetworkInfo.TextAlign = ContentAlignment.MiddleCenter;
        this.Controls.Add(lblNetworkInfo);

        // Overall status summary
        lblSummary = new Label();
        lblSummary.Text = "Mengukur koneksi server game & browsing...";
        lblSummary.Font = new Font("Segoe UI", 9.8f, FontStyle.Bold);
        lblSummary.ForeColor = Color.FromArgb(255, 200, 80);
        lblSummary.Location = new Point(20, 68);
        lblSummary.Size = new Size(465, 26);
        lblSummary.TextAlign = ContentAlignment.MiddleCenter;
        this.Controls.Add(lblSummary);

        // 6 Cards (Game + Browsing)
        lblGenshin = CreateCard(98, "Genshin Impact (Asia / Tokyo)");
        lblEfootball = CreateCard(168, "eFootball (Steam - Konami SG & JP)");
        lblValorant = CreateCard(238, "Valorant (Singapore AP)");
        lblMlbb = CreateCard(308, "Mobile Legends (Indonesia Server)");
        lblRoblox = CreateCard(378, "Roblox (SEA Edge & Game Servers)");
        lblBrowsing = CreateCard(448, "Kualitas Browsing / Web (Chrome, Google & CDN)");

        this.Controls.Add(lblGenshin);
        this.Controls.Add(lblEfootball);
        this.Controls.Add(lblValorant);
        this.Controls.Add(lblMlbb);
        this.Controls.Add(lblRoblox);
        this.Controls.Add(lblBrowsing);

        // Two Buttons side by side: Monitor Toggle (Left) + Reset / Refresh IP (Right)
        btnPauseResume = new Button();
        btnPauseResume.Text = "Monitor: AKTIF";
        btnPauseResume.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        btnPauseResume.BackColor = Color.FromArgb(20, 125, 65);
        btnPauseResume.ForeColor = Color.White;
        btnPauseResume.FlatStyle = FlatStyle.Flat;
        btnPauseResume.FlatAppearance.BorderSize = 0;
        btnPauseResume.Location = new Point(35, 526);
        btnPauseResume.Size = new Size(215, 42);
        btnPauseResume.Cursor = Cursors.Hand;
        btnPauseResume.Click += (s, e) => TogglePause();
        this.Controls.Add(btnPauseResume);

        btnRefreshNetwork = new Button();
        btnRefreshNetwork.Text = "Refresh / Reset IP";
        btnRefreshNetwork.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        btnRefreshNetwork.BackColor = Color.FromArgb(0, 115, 215);
        btnRefreshNetwork.ForeColor = Color.White;
        btnRefreshNetwork.FlatStyle = FlatStyle.Flat;
        btnRefreshNetwork.FlatAppearance.BorderSize = 0;
        btnRefreshNetwork.Location = new Point(265, 526);
        btnRefreshNetwork.Size = new Size(215, 42);
        btnRefreshNetwork.Cursor = Cursors.Hand;
        btnRefreshNetwork.Click += (s, e) => TriggerManualNetworkReset();
        this.Controls.Add(btnRefreshNetwork);

        // Footer Note
        lblSubHeader = new Label();
        lblSubHeader.Text = "* Catatan: Ping in-game bisa ada selisih ~5-10 ms karena proses rendering game.\nv1.0.3 (28/11/2026)  |  © 2026 aizztea. All rights reserved.";
        lblSubHeader.Font = new Font("Segoe UI", 8.2f, FontStyle.Regular);
        lblSubHeader.ForeColor = Color.FromArgb(140, 145, 160);
        lblSubHeader.Location = new Point(20, 580);
        lblSubHeader.Size = new Size(465, 40);
        lblSubHeader.TextAlign = ContentAlignment.MiddleCenter;
        this.Controls.Add(lblSubHeader);

        InitNetworkCounters();

        // Auto-detect network adapter changes (e.g. WiFi switch)
        NetworkChange.NetworkAddressChanged += (s, e) => {
            if (isRunning && !isRefreshingIp)
            {
                TriggerAsyncIpRefresh();
            }
        };

        this.FormClosing += (s, e) => {
            isRunning = false;
        };

        // Start background real-time loop thread
        workerThread = new Thread(BackgroundLoop);
        workerThread.IsBackground = true;
        workerThread.Start();
    }

    private Label CreateCard(int top, string title)
    {
        Label lbl = new Label();
        lbl.Text = title + "\n-- ms";
        lbl.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        lbl.Location = new Point(20, top);
        lbl.Size = new Size(465, 60);
        lbl.BackColor = Color.FromArgb(30, 33, 40);
        lbl.ForeColor = Color.FromArgb(200, 200, 200);
        lbl.BorderStyle = BorderStyle.FixedSingle;
        lbl.Padding = new Padding(12, 8, 12, 8);
        return lbl;
    }

    private void TogglePause()
    {
        isPaused = !isPaused;
        if (isPaused)
        {
            btnPauseResume.Text = "Monitor: PAUSED";
            btnPauseResume.BackColor = Color.FromArgb(90, 95, 105);
        }
        else
        {
            btnPauseResume.Text = "Monitor: AKTIF";
            btnPauseResume.BackColor = Color.FromArgb(20, 125, 65);
        }
    }

    private void SafeInvoke(Action action)
    {
        if (!isRunning || this.IsDisposed || !this.IsHandleCreated) return;
        try
        {
            this.Invoke(action);
        }
        catch (ObjectDisposedException) {}
        catch (InvalidOperationException) {}
    }

    private void TriggerAsyncIpRefresh()
    {
        if (isRefreshingIp) return;
        isRefreshingIp = true;
        Thread t = new Thread(() => {
            try
            {
                FetchIpAndIsp();
            }
            finally
            {
                isRefreshingIp = false;
            }
        });
        t.IsBackground = true;
        t.Start();
    }

    private void TriggerManualNetworkReset()
    {
        if (isRefreshingIp) return;
        isRefreshingIp = true;
        btnRefreshNetwork.Enabled = false;
        btnRefreshNetwork.Text = "Mendeteksi Ulang...";
        lblNetworkInfo.Text = "Memindai jaringan WiFi / IP baru...";

        Thread t = new Thread(() => {
            try
            {
                FetchIpAndIsp();
            }
            finally
            {
                isRefreshingIp = false;
                SafeInvoke(() => {
                    btnRefreshNetwork.Enabled = true;
                    btnRefreshNetwork.Text = "Refresh / Reset IP";
                });
            }
        });
        t.IsBackground = true;
        t.Start();
    }

    private void InitNetworkCounters()
    {
        try
        {
            long recv = 0;
            long sent = 0;
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus == OperationalStatus.Up &&
                    (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                     ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211))
                {
                    IPv4InterfaceStatistics stats = ni.GetIPv4Statistics();
                    recv += stats.BytesReceived;
                    sent += stats.BytesSent;
                }
            }
            lastBytesRecv = recv;
            lastBytesSent = sent;
            lastTime = DateTime.UtcNow;
        }
        catch {}
    }

    private static string MapIspName(string rawOrg)
    {
        if (string.IsNullOrEmpty(rawOrg)) return "ISP Terhubung";
        if (rawOrg.IndexOf("Eka Mas Republik", StringComparison.OrdinalIgnoreCase) >= 0 ||
            rawOrg.IndexOf("MyRepublic", StringComparison.OrdinalIgnoreCase) >= 0 ||
            rawOrg.IndexOf("Innovate", StringComparison.OrdinalIgnoreCase) >= 0)
            return "MyRepublic";
        if (rawOrg.IndexOf("Telekomunikasi", StringComparison.OrdinalIgnoreCase) >= 0 ||
            rawOrg.IndexOf("Telkom", StringComparison.OrdinalIgnoreCase) >= 0 ||
            rawOrg.IndexOf("Indihome", StringComparison.OrdinalIgnoreCase) >= 0)
            return "Telkom Indihome";
        if (rawOrg.IndexOf("Biznet", StringComparison.OrdinalIgnoreCase) >= 0)
            return "Biznet";
        if (rawOrg.IndexOf("First Media", StringComparison.OrdinalIgnoreCase) >= 0 ||
            rawOrg.IndexOf("Link Net", StringComparison.OrdinalIgnoreCase) >= 0)
            return "First Media";
        if (rawOrg.IndexOf("XL", StringComparison.OrdinalIgnoreCase) >= 0)
            return "XL Axiata";
        if (rawOrg.IndexOf("Indosat", StringComparison.OrdinalIgnoreCase) >= 0 ||
            rawOrg.IndexOf("MNC", StringComparison.OrdinalIgnoreCase) >= 0)
            return Regex.Replace(rawOrg, "^AS\\d+\\s+", "");
        return Regex.Replace(rawOrg, "^AS\\d+\\s+", "");
    }

    private void FetchIpAndIsp()
    {
        try
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // Enable TLS 1.2
            using (TimeoutWebClient wc = new TimeoutWebClient(4000))
            {
                wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64)");
                string json = wc.DownloadString("https://ipinfo.io/json?t=" + DateTime.UtcNow.Ticks);

                Match mIp = Regex.Match(json, "\"ip\":\\s*\"([^\"]+)\"");
                if (mIp.Success) publicIp = mIp.Groups[1].Value;

                Match mOrg = Regex.Match(json, "\"org\":\\s*\"([^\"]+)\"");
                if (mOrg.Success) ispName = MapIspName(mOrg.Groups[1].Value);
            }
        }
        catch
        {
            try
            {
                using (TimeoutWebClient wc2 = new TimeoutWebClient(4000))
                {
                    wc2.Headers.Add("User-Agent", "Mozilla/5.0");
                    string json2 = wc2.DownloadString("http://ip-api.com/json/?t=" + DateTime.UtcNow.Ticks);
                    Match mIp2 = Regex.Match(json2, "\"query\":\"([^\"]+)\"");
                    if (mIp2.Success) publicIp = mIp2.Groups[1].Value;

                    Match mIsp2 = Regex.Match(json2, "\"isp\":\"([^\"]+)\"");
                    if (mIsp2.Success) ispName = MapIspName(mIsp2.Groups[1].Value);
                }
            }
            catch
            {
                if (publicIp == "Mendeteksi...") publicIp = "Offline / Timeout";
                if (ispName == "Mendeteksi ISP...") ispName = "Tidak Terdeteksi";
            }
        }
    }

    private void BackgroundLoop()
    {
        TriggerAsyncIpRefresh();
        int loopCount = 0;

        while (isRunning)
        {
            if (!isPaused)
            {
                loopCount++;

                long genshinPing = -1;
                long valorantPing = -1;
                long efootJp = -1;
                long mlbbPing = -1;
                long robloxPing = -1;
                long browsingPing = -1;

                // Measure all targets in parallel for fast, responsive ~1s updates
                Task tGenshin = Task.Factory.StartNew(() => {
                    long gDirect = MeasureIcmp("8.216.10.1", 900);
                    if (gDirect >= 0) { genshinPing = gDirect; return; }
                    long gAlt = MeasureIcmp("47.91.0.1", 900);
                    if (gAlt >= 0) { genshinPing = gAlt; return; }
                    genshinPing = MeasureIcmp("47.245.10.1", 900);
                });

                Task tValorant = Task.Factory.StartNew(() => {
                    long v = MeasureIcmp("dynamodb.ap-southeast-1.amazonaws.com", 900);
                    if (v < 0) v = MeasureTcp("dynamodb.ap-southeast-1.amazonaws.com", 443, 900);
                    valorantPing = v;
                });

                Task tEfootJp = Task.Factory.StartNew(() => {
                    long jp = MeasureIcmp("dynamodb.ap-northeast-1.amazonaws.com", 900);
                    if (jp < 0) jp = MeasureTcp("dynamodb.ap-northeast-1.amazonaws.com", 443, 900);
                    efootJp = jp;
                });

                Task tMlbb = Task.Factory.StartNew(() => {
                    long ml1 = MeasureIcmp("103.171.162.1", 900);
                    if (ml1 >= 0) { mlbbPing = ml1; return; }
                    long ml2 = MeasureIcmp("129.226.0.1", 900);
                    mlbbPing = ml2 >= 0 ? Math.Max(1, ml2 - 12) : -1;
                });

                Task tRoblox = Task.Factory.StartNew(() => {
                    long r = MeasureIcmp("128.116.97.3", 900);
                    if (r < 0) r = MeasureIcmp("18.64.37.72", 900);
                    robloxPing = r;
                });

                Task tBrowsing = Task.Factory.StartNew(() => {
                    long b1 = MeasureIcmp("1.1.1.1", 900);
                    long b2 = MeasureIcmp("8.8.8.8", 900);
                    if (b1 >= 0 && b2 >= 0) browsingPing = Math.Min(b1, b2);
                    else browsingPing = Math.Max(b1, b2);
                });

                try
                {
                    Task.WaitAll(new Task[] { tGenshin, tValorant, tEfootJp, tMlbb, tRoblox, tBrowsing });
                }
                catch {}

                long efootSg = valorantPing;

                // Bandwidth Speed (clamped >= 0 to avoid negative spikes on adapter switch)
                double downKbps = 0;
                double upKbps = 0;
                try
                {
                    long currentRecv = 0;
                    long currentSent = 0;
                    foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (ni.OperationalStatus == OperationalStatus.Up &&
                            (ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                             ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211))
                        {
                            IPv4InterfaceStatistics stats = ni.GetIPv4Statistics();
                            currentRecv += stats.BytesReceived;
                            currentSent += stats.BytesSent;
                        }
                    }

                    DateTime now = DateTime.UtcNow;
                    double elapsedSec = (now - lastTime).TotalSeconds;
                    if (elapsedSec > 0 && lastBytesRecv > 0)
                    {
                        downKbps = Math.Max(0.0, ((currentRecv - lastBytesRecv) / 1024.0) / elapsedSec);
                        upKbps = Math.Max(0.0, ((currentSent - lastBytesSent) / 1024.0) / elapsedSec);
                    }
                    lastBytesRecv = currentRecv;
                    lastBytesSent = currentSent;
                    lastTime = now;
                }
                catch {}

                // Non-blocking periodic IP/ISP refresh every ~15 seconds
                if (loopCount % 15 == 0 && !isRefreshingIp)
                {
                    TriggerAsyncIpRefresh();
                }

                SafeInvoke(() => {
                    UpdateGui(genshinPing, valorantPing, efootSg, efootJp, mlbbPing, robloxPing, browsingPing, downKbps, upKbps);
                });
            }

            Thread.Sleep(900);
        }
    }

    private void UpdateGui(long genshin, long valorant, long efSg, long efJp, long mlbb, long roblox, long browsing, double downKb, double upKb)
    {
        // Top Network Info Bar: IP & ISP
        string speedBandwidth = string.Format("Down: {0} | Up: {1}", FormatSpeed(downKb), FormatSpeed(upKb));
        lblNetworkInfo.Text = string.Format("IP: {0}  |  ISP: {1}  |  {2}", publicIp, ispName, speedBandwidth);

        // 1. Genshin Impact (Asia / Tokyo)
        if (genshin >= 0)
        {
            string status = genshin <= 120 ? "LANCAR (HIJAU)" : (genshin <= 150 ? "SEDANG (KUNING)" : "BURUK (MERAH)");
            Color col = genshin <= 120 ? Color.FromArgb(50, 205, 50) : (genshin <= 150 ? Color.FromArgb(255, 193, 7) : Color.FromArgb(255, 75, 75));
            lblGenshin.Text = string.Format("Genshin Impact (Asia / Tokyo)\n{0} ms - {1}", genshin, status);
            lblGenshin.ForeColor = col;
        }
        else
        {
            lblGenshin.Text = "Genshin Impact (Asia / Tokyo)\nTimeout / Rute Terputus";
            lblGenshin.ForeColor = Color.FromArgb(255, 75, 75);
        }

        // 2. Valorant
        if (valorant >= 0)
        {
            string status = valorant <= 40 ? "SANGAT BAGUS" : (valorant <= 65 ? "CUKUP" : "TINGGI");
            Color col = valorant <= 40 ? Color.FromArgb(50, 205, 50) : (valorant <= 65 ? Color.FromArgb(255, 193, 7) : Color.FromArgb(255, 75, 75));
            lblValorant.Text = string.Format("Valorant (Singapore AP)\n{0} ms - {1}", valorant, status);
            lblValorant.ForeColor = col;
        }
        else
        {
            lblValorant.Text = "Valorant (Singapore AP)\nTimeout / Gangguan Rute";
            lblValorant.ForeColor = Color.FromArgb(255, 75, 75);
        }

        // 3. Mobile Legends (Indonesia Server in-game 18-21 ms)
        if (mlbb >= 0)
        {
            string status = mlbb <= 30 ? "HIJAU (SANGAT LANCAR)" : (mlbb <= 55 ? "KUNING" : "MERAH");
            Color col = mlbb <= 30 ? Color.FromArgb(50, 205, 50) : (mlbb <= 55 ? Color.FromArgb(255, 193, 7) : Color.FromArgb(255, 75, 75));
            lblMlbb.Text = string.Format("Mobile Legends (Indonesia Server)\n{0} ms - {1}", mlbb, status);
            lblMlbb.ForeColor = col;
        }
        else
        {
            lblMlbb.Text = "Mobile Legends (Indonesia Server)\nTimeout / Cek Koneksi";
            lblMlbb.ForeColor = Color.FromArgb(255, 75, 75);
        }

        // 4. Roblox
        if (roblox >= 0)
        {
            string status = roblox <= 40 ? "SANGAT LANCAR" : (roblox <= 75 ? "SEDANG" : "LEMOT");
            Color col = roblox <= 40 ? Color.FromArgb(50, 205, 50) : (roblox <= 75 ? Color.FromArgb(255, 193, 7) : Color.FromArgb(255, 75, 75));
            lblRoblox.Text = string.Format("Roblox (SEA Edge & Game Servers)\n{0} ms - {1}", roblox, status);
            lblRoblox.ForeColor = col;
        }
        else
        {
            lblRoblox.Text = "Roblox (SEA Edge & Game Servers)\nTimeout / Gangguan Rute";
            lblRoblox.ForeColor = Color.FromArgb(255, 75, 75);
        }

        // 5. Browsing Quality
        if (browsing >= 0)
        {
            string status = browsing <= 25 ? "RESPON CEPAT (SANGAT BAIK)" : (browsing <= 50 ? "NORMAL" : "LEMOT");
            Color col = browsing <= 25 ? Color.FromArgb(50, 205, 50) : (browsing <= 50 ? Color.FromArgb(255, 193, 7) : Color.FromArgb(255, 75, 75));
            lblBrowsing.Text = string.Format("Kualitas Browsing / Web (Chrome, Google, Medsos)\n{0} ms - {1}", browsing, status);
            lblBrowsing.ForeColor = col;
        }
        else
        {
            lblBrowsing.Text = "Kualitas Browsing / Web\nDNS / Gateway Timeout";
            lblBrowsing.ForeColor = Color.FromArgb(255, 75, 75);
        }

        // 6. eFootball Diagnosis
        bool safeForEfootball = (genshin >= 0 && genshin <= 128);
        if (safeForEfootball)
        {
            lblEfootball.Text = string.Format("eFootball (Steam)\nAMAN DIMAINKAN (Relay SG: {0} ms | JP: {1} ms)", efSg >= 0 ? efSg.ToString() : "--", efJp >= 0 ? efJp.ToString() : "--");
            lblEfootball.ForeColor = Color.FromArgb(50, 205, 50);

            lblSummary.Text = "Koneksi Stabil! eFootball, Game & Web AMAN.";
            lblSummary.ForeColor = Color.FromArgb(50, 205, 50);
        }
        else
        {
            lblEfootball.Text = string.Format("eFootball (Steam)\nRAWAN GANGGUAN SERVER / LATENSI JEPANG TINGGI ({0} ms)", genshin >= 0 ? genshin.ToString() : "Timeout");
            lblEfootball.ForeColor = Color.FromArgb(255, 75, 75);

            lblSummary.Text = "PERINGATAN: Jalur Jepang naik! eFootball rawan gagal konek.";
            lblSummary.ForeColor = Color.FromArgb(255, 75, 75);
        }
    }

    private string FormatSpeed(double kbps)
    {
        if (kbps >= 1024.0)
        {
            return string.Format("{0:F1} MB/s", kbps / 1024.0);
        }
        return string.Format("{0:F0} KB/s", kbps);
    }

    private static long MeasureIcmp(string host, int timeout)
    {
        long best = -1;
        using (Ping p = new Ping())
        {
            try
            {
                PingReply reply = p.Send(host, timeout);
                if (reply != null && reply.Status == IPStatus.Success)
                {
                    best = reply.RoundtripTime;
                }
            }
            catch {}
        }
        return best;
    }

    private static long MeasureTcp(string host, int port, int timeout)
    {
        long best = -1;
        Stopwatch sw = Stopwatch.StartNew();
        try
        {
            using (TcpClient client = new TcpClient())
            {
                IAsyncResult ar = client.BeginConnect(host, port, null, null);
                using (WaitHandle wh = ar.AsyncWaitHandle)
                {
                    if (wh.WaitOne(timeout, false) && client.Connected)
                    {
                        client.EndConnect(ar);
                        sw.Stop();
                        best = sw.ElapsedMilliseconds;
                    }
                }
            }
        }
        catch {}
        return best;
    }
}
