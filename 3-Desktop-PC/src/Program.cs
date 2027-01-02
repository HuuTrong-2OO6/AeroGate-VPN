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

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        private static readonly IntPtr HWND_BROADCAST = new IntPtr(0xFFFF);
        internal static readonly int ShowWindowMessageId = (int)RegisterWindowMessage("AeroGateVPN_BringToFront_v1");

        [STAThread]
        private static int Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }

            if (args.Length > 0 && args[0].Equals("--selftest", StringComparison.OrdinalIgnoreCase))
            {
                return RunSelfTest();
            }

            if (args.Length > 0 && args[0].Equals("--register", StringComparison.OrdinalIgnoreCase))
            {
                WindowsNetwork.EnsureStartMenuRegistered(Application.ExecutablePath);
                Console.WriteLine("START_MENU_REGISTERED_OK");
                return 0;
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
                    PostMessage(HWND_BROADCAST, (uint)ShowWindowMessageId, IntPtr.Zero, IntPtr.Zero);
                    return 0;
                }

                // Register Start Menu shortcut & App Paths so Windows Search ("aero" / "AeroGate") finds the app with its icon
                WindowsNetwork.EnsureStartMenuRegistered(Application.ExecutablePath);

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

                        // 1. Dark Mode VPN Tab (shows crisp full-color national flags + 66 Countries!)
                        form.PrepareForScreenshot(0, "dark", "ocean", "");
                        Application.DoEvents();
                        SaveFormPng(form, Path.Combine(outDir, "ag_v2_vpn_flags.png"));

                        // 2. Generate a colorful sunset/sky gradient test wallpaper to verify Auto WCAG Contrast + Wallpaper overlay!
                        string sampleWp = Path.Combine(outDir, "ag_v2_sample_wp.png");
                        using (var wp = new Bitmap(920, 680))
                        using (var g = Graphics.FromImage(wp))
                        using (var lg = new System.Drawing.Drawing2D.LinearGradientBrush(
                            new Point(0, 0), new Point(920, 680),
                            Color.FromArgb(255, 255, 195, 145), Color.FromArgb(255, 110, 175, 255)))
                        {
                            g.FillRectangle(lg, 0, 0, 920, 680);
                            wp.Save(sampleWp, ImageFormat.Png);
                        }
                        form.PrepareForScreenshot(2, "auto", "ocean", sampleWp);
                        Application.DoEvents();
                        SaveFormPng(form, Path.Combine(outDir, "ag_v2_theme_wallpaper.png"));

                        // Restore default clean dark/ocean
                        engine.Settings.WallpaperPath = "";
                        engine.Settings.ThemeMode = "dark";
                        engine.Settings.AccentPalette = "ocean";
                        engine.Settings.TextColorMode = "auto";
                        engine.SaveSettings();
                        try { File.Delete(sampleWp); } catch { }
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
