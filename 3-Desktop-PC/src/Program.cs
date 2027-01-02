using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("AeroGate VPN")]
[assembly: AssemblyDescription("AeroGate VPN — Standalone Windows VPN (Xray-core v26.12.31) & DNS Changer")]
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

            if (args.Length > 0 && args[0].Equals("--selftest", StringComparison.OrdinalIgnoreCase))
            {
                return RunSelfTest();
            }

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
                    MessageBox.Show("AeroGate VPN is already running (check your System Tray).", "AeroGate VPN", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                    bool origProxy = engine.Settings.AutoSystemProxy;
                    engine.Settings.AutoSystemProxy = false;

                    Console.WriteLine("XRAY_EXTRACTED=" + engine.EnsureXrayExtracted() + " VERSION=" + engine.XrayVersion);

                    var adapters = WindowsNetwork.GetActiveAdapters();
                    Console.WriteLine("ACTIVE_ADAPTERS=" + adapters.Count + (adapters.Count > 0 ? (" FIRST=" + adapters[0].FormatSummary()) : ""));

                    int cfDnsMs = WindowsNetwork.MeasureDnsLatencyMsAsync("1.1.1.1", 1500).GetAwaiter().GetResult();
                    int ggDnsMs = WindowsNetwork.MeasureDnsLatencyMsAsync("8.8.8.8", 1500).GetAwaiter().GetResult();
                    Console.WriteLine("DNS_PING: Cloudflare=" + cfDnsMs + "ms Google=" + ggDnsMs + "ms");

                    var uaNode = engine.ConnectCountryAsync("UA", false).GetAwaiter().GetResult();
                    var uaIp = engine.CheckExitIpAsync().GetAwaiter().GetResult();
                    string steamCurr = engine.ProbeSteamCurrencyViaActiveProxyAsync().GetAwaiter().GetResult();
                    Console.WriteLine("UA_PASS: proto=" + uaNode.Protocol + " ms=" + uaNode.LatencyMs + " exit=" + uaNode.ExitCountry +
                        " steamOk=" + uaNode.SteamOk + " ip=" + (uaIp != null ? (uaIp.Ip + " " + uaIp.City + "," + uaIp.CountryCode) : "null") +
                        " steamCurrency=" + steamCurr);
                    engine.Disconnect();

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
                    using (var form = new MainForm(engine, false))
                    {
                        form.StartPosition = FormStartPosition.Manual;
                        form.Location = new Point(40, 40);
                        form.Show();
                        Application.DoEvents();
                        Thread.Sleep(500);
                        Application.DoEvents();

                        // 1. Dark Mode VPN Tab
                        form.PrepareForScreenshot(0, "dark", "ocean");
                        Application.DoEvents();
                        SaveFormPng(form, Path.Combine(outDir, "ag_pc2_vpn_dark.png"));

                        // 2. Light Mode DNS Tab
                        form.PrepareForScreenshot(1, "light", "ocean");
                        Application.DoEvents();
                        SaveFormPng(form, Path.Combine(outDir, "ag_pc2_dns_light.png"));

                        // 3. Dark Mode Theme & Wallpaper Tab (Violet palette)
                        form.PrepareForScreenshot(2, "dark", "violet");
                        Application.DoEvents();
                        SaveFormPng(form, Path.Combine(outDir, "ag_pc2_theme.png"));

                        // Restore default dark/ocean cleanly
                        engine.Settings.ThemeMode = "dark";
                        engine.Settings.AccentPalette = "ocean";
                        engine.SaveSettings();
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

        private static void SaveFormPng(Form form, string path)
        {
            using (var bmp = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                bmp.Save(path, ImageFormat.Png);
            }
        }
    }
}
