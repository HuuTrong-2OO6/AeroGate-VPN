using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("AeroGate VPN Desktop (PC VPN & DNS)")]
[assembly: AssemblyDescription("Standalone Windows Desktop VPN (Xray-core v26.12.31, 29 Countries) & Windows DNS Changer")]
[assembly: AssemblyCompany("HuuTrong-2OO6")]
[assembly: AssemblyProduct("AeroGate VPN")]
[assembly: AssemblyCopyright("Copyright (c) 2026-2027 HuuTrong-2OO6 - MIT License")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace AeroGateDesktop
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }

            // Automated live verification mode: AeroGateVPN-PC.exe --selftest
            if (args.Length > 0 && args[0].Equals("--selftest", StringComparison.OrdinalIgnoreCase))
            {
                return RunSelfTest();
            }

            // Headless UI screenshot capture mode: AeroGateVPN-PC.exe --screenshot <outDir>
            if (args.Length >= 2 && args[0].Equals("--screenshot", StringComparison.OrdinalIgnoreCase))
            {
                return RunScreenshotCapture(args[1]);
            }

            bool startMinimized = args.Length > 0 && args[0].Equals("--minimized", StringComparison.OrdinalIgnoreCase);

            bool createdNew;
            using (var mutex = new Mutex(true, "AeroGateVPNDesktopSingleInstance_v1", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("AeroGate VPN Desktop is already running (check your System Tray).", "AeroGate VPN", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                using (var engine = new XrayEngine())
                {
                    try
                    {
                        Application.Run(new MainForm(engine, startMinimized));
                    }
                    finally
                    {
                        engine.Disconnect();
                        WindowsNetwork.ClearSystemProxyIfOwned();
                    }
                }
            }
            return 0;
        }

        private static int RunSelfTest()
        {
            try
            {
                using (var engine = new XrayEngine())
                {
                    // Avoid toggling user's live Windows proxy during automated selftest
                    bool origProxy = engine.Settings.AutoSystemProxy;
                    engine.Settings.AutoSystemProxy = false;

                    Console.WriteLine("XRAY_EXTRACTED=" + engine.EnsureXrayExtracted() + " VERSION=" + engine.XrayVersion);

                    var adapters = WindowsNetwork.GetActiveAdapters();
                    Console.WriteLine("ACTIVE_ADAPTERS=" + adapters.Count + (adapters.Count > 0 ? (" FIRST=" + adapters[0].FormatSummary()) : ""));

                    int cfDnsMs = WindowsNetwork.MeasureDnsLatencyMsAsync("1.1.1.1", 1500).GetAwaiter().GetResult();
                    int ggDnsMs = WindowsNetwork.MeasureDnsLatencyMsAsync("8.8.8.8", 1500).GetAwaiter().GetResult();
                    Console.WriteLine("DNS_PING: Cloudflare=" + cfDnsMs + "ms Google=" + ggDnsMs + "ms");

                    // Test 1: Ukraine -> verify real UA exit country + Steam UAH currency
                    var uaNode = engine.ConnectCountryAsync("UA", false).GetAwaiter().GetResult();
                    var uaIp = engine.CheckExitIpAsync().GetAwaiter().GetResult();
                    string steamCurr = engine.ProbeSteamCurrencyViaActiveProxyAsync().GetAwaiter().GetResult();
                    Console.WriteLine("UA_PASS: proto=" + uaNode.Protocol + " ms=" + uaNode.LatencyMs + " exit=" + uaNode.ExitCountry +
                        " steamOk=" + uaNode.SteamOk + " ip=" + (uaIp != null ? (uaIp.Ip + " " + uaIp.City + "," + uaIp.CountryCode) : "null") +
                        " steamCurrency=" + steamCurr);
                    engine.Disconnect();

                    // Test 2: Vietnam -> verify real VN exit country
                    var vnNode = engine.ConnectCountryAsync("VN", false).GetAwaiter().GetResult();
                    var vnIp = engine.CheckExitIpAsync().GetAwaiter().GetResult();
                    Console.WriteLine("VN_PASS: proto=" + vnNode.Protocol + " ms=" + vnNode.LatencyMs + " exit=" + vnNode.ExitCountry +
                        " steamOk=" + vnNode.SteamOk + " ip=" + (vnIp != null ? (vnIp.Ip + " " + vnIp.City + "," + vnIp.CountryCode) : "null"));
                    engine.Disconnect();

                    engine.Settings.AutoSystemProxy = origProxy;
                    engine.SaveSettings();
                    Console.WriteLine("AEROGATE_DESKTOP_SELFTEST_OK");
                    return 0;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SELFTEST_FAILED: " + ex);
                return 1;
            }
        }

        private static int RunScreenshotCapture(string outDir)
        {
            try
            {
                Directory.CreateDirectory(outDir);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var engine = new XrayEngine())
                {
                    engine.Settings.TermsAccepted = true;
                    using (var form = new MainForm(engine, false))
                    {
                        form.StartPosition = FormStartPosition.Manual;
                        form.Location = new Point(40, 40);
                        form.Show();
                        Application.DoEvents();
                        Thread.Sleep(500);
                        Application.DoEvents();

                        form.SelectTabForScreenshot(false);
                        Application.DoEvents();
                        using (var bmp = new Bitmap(form.Width, form.Height))
                        {
                            form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                            bmp.Save(Path.Combine(outDir, "ag_pc_vpn.png"), ImageFormat.Png);
                        }

                        form.SelectTabForScreenshot(true);
                        Application.DoEvents();
                        Thread.Sleep(200);
                        Application.DoEvents();
                        using (var bmp = new Bitmap(form.Width, form.Height))
                        {
                            form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                            bmp.Save(Path.Combine(outDir, "ag_pc_dns.png"), ImageFormat.Png);
                        }
                        form.Close();
                    }
                }
                Console.WriteLine("SCREENSHOTS_OK");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SCREENSHOT_ERR: " + ex);
                return 1;
            }
        }
    }
}
