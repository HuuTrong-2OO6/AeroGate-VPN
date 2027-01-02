using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("AeroGate VPN Setup Wizard")]
[assembly: AssemblyDescription("AeroGate VPN v1.0 Installer (Xray-core + DNS + Background Service)")]
[assembly: AssemblyCompany("HuuTrong-2OO6")]
[assembly: AssemblyProduct("AeroGate VPN")]
[assembly: AssemblyCopyright("Copyright (c) 2026-2027 HuuTrong-2OO6 - MIT License")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace AeroGateSetup
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length > 0 && args[0].Equals("--verify", StringComparison.OrdinalIgnoreCase))
            {
                var asm = Assembly.GetExecutingAssembly();
                var res = asm.GetManifestResourceStream("AeroGatePayload.zip");
                long len = res != null ? res.Length : 0;
                if (res != null) res.Dispose();
                Console.WriteLine("AEROGATE_SETUP_VERIFY_OK payloadBytes=" + len);
                return len > 100000 ? 0 : 1;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupWizardForm());
            return 0;
        }
    }

    internal sealed class SetupWizardForm : Form
    {
        private readonly Color BgColor = Color.FromArgb(9, 15, 30);
        private readonly Color SurfaceColor = Color.FromArgb(17, 26, 46);
        private readonly Color BorderColor = Color.FromArgb(30, 41, 59);
        private readonly Color TextColor = Color.FromArgb(241, 245, 249);
        private readonly Color MutedColor = Color.FromArgb(148, 163, 184);
        private readonly Color AccentColor = Color.FromArgb(56, 189, 248);
        private readonly Color GreenColor = Color.FromArgb(34, 197, 94);

        private int _step = 0;
        private Panel _contentPanel;
        private Button _btnBack;
        private Button _btnNext;
        private Button _btnCancel;
        private Label _stepIndicator;

        // Step 0: License & Terms
        private Panel _panelTerms;
        private CheckBox _chkAcceptTerms;

        // Step 1: Configuration (Path, DNS, Service, System Proxy)
        private Panel _panelConfig;
        private TextBox _txtInstallDir;
        private ComboBox _cmbDns;
        private TextBox _txtCustomDns;
        private CheckBox _chkAutoStartService;
        private CheckBox _chkSystemProxy;
        private CheckBox _chkDesktopShortcut;

        // Step 2: Installing
        private Panel _panelInstall;
        private ProgressBar _progressBar;
        private TextBox _txtLog;

        // Step 3: Finish
        private Panel _panelFinish;
        private Label _lblFinishSummary;

        private string _installedExtensionDir = "";
        private string _installedReadSetup = "";

        public SetupWizardForm()
        {
            Text = "AeroGate VPN v1.0 — Setup Wizard";
            Size = new Size(640, 520);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgColor;
            ForeColor = TextColor;
            Font = new Font("Segoe UI", 9.5f);

            BuildLayout();
            ShowStep(0);
        }

        private void BuildLayout()
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 74,
                BackColor = Color.FromArgb(13, 21, 40),
                Padding = new Padding(20, 12, 20, 10)
            };
            var lblTitle = new Label
            {
                Text = "AeroGate VPN v1.0 Setup",
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = TextColor,
                AutoSize = true,
                Location = new Point(20, 12)
            };
            var lblSub = new Label
            {
                Text = "Xray-core v26.12.31 · 66 Verified Countries (6 Continents) · Custom DNS & Service",
                Font = new Font("Segoe UI", 9f),
                ForeColor = AccentColor,
                AutoSize = true,
                Location = new Point(22, 42)
            };
            _stepIndicator = new Label
            {
                Text = "Step 1 of 4",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = MutedColor,
                AutoSize = true,
                Location = new Point(525, 26)
            };
            header.Controls.AddRange(new Control[] { lblTitle, lblSub, _stepIndicator });

            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 58,
                BackColor = Color.FromArgb(13, 21, 40)
            };
            _btnBack = MakeButton("< Back", new Point(315, 13), SurfaceColor, TextColor);
            _btnBack.Click += (s, e) => { if (_step == 1) ShowStep(0); };

            _btnNext = MakeButton("Next >", new Point(415, 13), AccentColor, Color.FromArgb(6, 19, 31));
            _btnNext.Click += OnNextClick;

            _btnCancel = MakeButton("Cancel", new Point(515, 13), SurfaceColor, MutedColor);
            _btnCancel.Click += (s, e) => Close();

            footer.Controls.AddRange(new Control[] { _btnBack, _btnNext, _btnCancel });

            _contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(22, 16, 22, 14)
            };

            BuildStepTerms();
            BuildStepConfig();
            BuildStepInstall();
            BuildStepFinish();

            Controls.Add(_contentPanel);
            Controls.Add(footer);
            Controls.Add(header);
        }

        private Button MakeButton(string text, Point loc, Color bg, Color fg, int width = 92)
        {
            var btn = new Button
            {
                Text = text,
                Location = loc,
                Size = new Size(width, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = bg,
                ForeColor = fg,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = BorderColor;
            btn.FlatAppearance.BorderSize = 1;
            return btn;
        }

        private void BuildStepTerms()
        {
            _panelTerms = new Panel { Dock = DockStyle.Fill };
            var lbl = new Label
            {
                Text = "License Agreement & Terms of Use (MIT License)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = TextColor,
                Location = new Point(0, 0),
                AutoSize = true
            };
            var txtTerms = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(0, 30),
                Size = new Size(576, 250),
                BackColor = SurfaceColor,
                ForeColor = Color.FromArgb(203, 213, 225),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9f),
                Text =
                    "MIT License\r\n" +
                    "Copyright (c) 2026-2027 HuuTrong-2OO6 (AeroGate VPN)\r\n\r\n" +
                    "Permission is hereby granted, free of charge, to any person obtaining a copy\r\n" +
                    "of this software and associated documentation files (the \"Software\"), to deal\r\n" +
                    "in the Software without restriction, including without limitation the rights\r\n" +
                    "to use, copy, modify, merge, publish, distribute, sublicense, and/or sell\r\n" +
                    "copies of the Software, subject to including this copyright and permission notice.\r\n\r\n" +
                    "THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND.\r\n\r\n" +
                    "--- TERMS OF USE & PRIVACY POLICY ---\r\n" +
                    "1. Zero Telemetry: AeroGate VPN does not log, track, or sell browsing activity.\r\n" +
                    "   All settings (DNS, language, custom nodes, proxy options) stay on your PC.\r\n" +
                    "2. Public Community Nodes: Default nodes are fetched from public GitHub Xray\r\n" +
                    "   feeds. For sensitive accounts, import your own private VLESS/Trojan server.\r\n" +
                    "3. Lawful Use: You agree to comply with applicable local laws and platform terms.\r\n" +
                    "4. Third-Party Open-Source Engines:\r\n" +
                    "   - XTLS/Xray-core (MPL-2.0)\r\n" +
                    "   - 2dust/AndroidLibXrayLite (GPL-3.0)\r\n" +
                    "   - heiher/hev-socks5-tunnel (MIT)\r\n"
            };

            _chkAcceptTerms = new CheckBox
            {
                Text = "I have read and accept the MIT License Agreement and Terms of Use",
                Location = new Point(0, 294),
                Size = new Size(560, 26),
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _chkAcceptTerms.CheckedChanged += (s, e) =>
            {
                if (_step == 0) _btnNext.Enabled = _chkAcceptTerms.Checked;
            };

            _panelTerms.Controls.AddRange(new Control[] { lbl, txtTerms, _chkAcceptTerms });
        }

        private void BuildStepConfig()
        {
            _panelConfig = new Panel { Dock = DockStyle.Fill };

            var lblDir = new Label
            {
                Text = "Installation Directory:",
                Location = new Point(0, 4),
                AutoSize = true,
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            _txtInstallDir = new TextBox
            {
                Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AeroGateVPN"),
                Location = new Point(0, 28),
                Size = new Size(475, 26),
                BackColor = SurfaceColor,
                ForeColor = TextColor,
                BorderStyle = BorderStyle.FixedSingle
            };
            var btnBrowse = MakeButton("Browse...", new Point(484, 25), SurfaceColor, AccentColor, 90);
            btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new FolderBrowserDialog { SelectedPath = _txtInstallDir.Text })
                {
                    if (dlg.ShowDialog() == DialogResult.OK) _txtInstallDir.Text = dlg.SelectedPath;
                }
            };

            var lblDns = new Label
            {
                Text = "DNS Server (used by Xray-core tunnel):",
                Location = new Point(0, 74),
                AutoSize = true,
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            _cmbDns = new ComboBox
            {
                Location = new Point(0, 98),
                Size = new Size(340, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = SurfaceColor,
                ForeColor = TextColor
            };
            _cmbDns.Items.AddRange(new object[]
            {
                "Cloudflare DNS (1.1.1.1) — Recommended",
                "Google Public DNS (8.8.8.8)",
                "AdGuard DNS — AdBlock (94.140.14.14)",
                "Quad9 Security DNS (9.9.9.9)",
                "Custom IPv4 DNS..."
            });
            _cmbDns.SelectedIndex = 0;

            _txtCustomDns = new TextBox
            {
                Location = new Point(352, 99),
                Size = new Size(222, 26),
                BackColor = SurfaceColor,
                ForeColor = TextColor,
                BorderStyle = BorderStyle.FixedSingle,
                Text = "1.0.0.1",
                Enabled = false
            };
            _cmbDns.SelectedIndexChanged += (s, e) =>
            {
                _txtCustomDns.Enabled = (_cmbDns.SelectedIndex == 4);
            };

            var lblOpts = new Label
            {
                Text = "Service & Network Options:",
                Location = new Point(0, 148),
                AutoSize = true,
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            _chkAutoStartService = new CheckBox
            {
                Text = "Install Background Service (auto-start Xray-core silently when Windows starts)",
                Location = new Point(0, 176),
                Size = new Size(575, 26),
                Checked = true,
                ForeColor = TextColor
            };

            _chkSystemProxy = new CheckBox
            {
                Text = "Enable Windows System Proxy on connect (routes Steam Desktop, Launchers, Chrome & Edge)",
                Location = new Point(0, 208),
                Size = new Size(575, 26),
                Checked = true,
                ForeColor = TextColor
            };

            _chkDesktopShortcut = new CheckBox
            {
                Text = "Create Desktop & Start Menu shortcuts (AeroGate VPN + Uninstaller)",
                Location = new Point(0, 240),
                Size = new Size(575, 26),
                Checked = true,
                ForeColor = TextColor
            };

            var lblNote = new Label
            {
                Text = "Note: Requires Node.js 18+ on Windows. You can change DNS or System Proxy anytime in Extension Settings.",
                Location = new Point(0, 282),
                Size = new Size(575, 36),
                ForeColor = MutedColor,
                Font = new Font("Segoe UI", 8.5f)
            };

            _panelConfig.Controls.AddRange(new Control[]
            {
                lblDir, _txtInstallDir, btnBrowse,
                lblDns, _cmbDns, _txtCustomDns,
                lblOpts, _chkAutoStartService, _chkSystemProxy, _chkDesktopShortcut, lblNote
            });
        }

        private void BuildStepInstall()
        {
            _panelInstall = new Panel { Dock = DockStyle.Fill };
            var lbl = new Label
            {
                Text = "Installing AeroGate VPN & Starting Xray-core Service...",
                Location = new Point(0, 0),
                AutoSize = true,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = TextColor
            };
            _progressBar = new ProgressBar
            {
                Location = new Point(0, 32),
                Size = new Size(576, 22),
                Minimum = 0,
                Maximum = 100
            };
            _txtLog = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(0, 68),
                Size = new Size(576, 250),
                BackColor = SurfaceColor,
                ForeColor = Color.FromArgb(125, 211, 252),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 8.5f)
            };
            _panelInstall.Controls.AddRange(new Control[] { lbl, _progressBar, _txtLog });
        }

        private void BuildStepFinish()
        {
            _panelFinish = new Panel { Dock = DockStyle.Fill };
            var lblOk = new Label
            {
                Text = "AeroGate VPN Installed Successfully!",
                Location = new Point(0, 4),
                AutoSize = true,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = GreenColor
            };
            _lblFinishSummary = new Label
            {
                Location = new Point(0, 42),
                Size = new Size(576, 175),
                ForeColor = TextColor,
                Font = new Font("Segoe UI", 9.5f)
            };

            var btnOpenExt = MakeButton("Open Extension Folder", new Point(0, 232), AccentColor, Color.FromArgb(6, 19, 31), 185);
            btnOpenExt.Click += (s, e) =>
            {
                if (Directory.Exists(_installedExtensionDir))
                    Process.Start("explorer.exe", "\"" + _installedExtensionDir + "\"");
            };

            var btnOpenGuide = MakeButton("Open READSETUP.md", new Point(198, 232), SurfaceColor, AccentColor, 175);
            btnOpenGuide.Click += (s, e) =>
            {
                if (File.Exists(_installedReadSetup))
                    Process.Start("notepad.exe", "\"" + _installedReadSetup + "\"");
            };

            _panelFinish.Controls.AddRange(new Control[] { lblOk, _lblFinishSummary, btnOpenExt, btnOpenGuide });
        }

        private void ShowStep(int step)
        {
            _step = step;
            _contentPanel.Controls.Clear();
            _stepIndicator.Text = "Step " + (step + 1) + " of 4";

            if (step == 0)
            {
                _contentPanel.Controls.Add(_panelTerms);
                _btnBack.Visible = false;
                _btnNext.Text = "Next >";
                _btnNext.Enabled = _chkAcceptTerms.Checked;
                _btnCancel.Enabled = true;
            }
            else if (step == 1)
            {
                _contentPanel.Controls.Add(_panelConfig);
                _btnBack.Visible = true;
                _btnNext.Text = "Install";
                _btnNext.Enabled = true;
                _btnCancel.Enabled = true;
            }
            else if (step == 2)
            {
                _contentPanel.Controls.Add(_panelInstall);
                _btnBack.Visible = false;
                _btnNext.Enabled = false;
                _btnCancel.Enabled = false;
            }
            else if (step == 3)
            {
                _contentPanel.Controls.Add(_panelFinish);
                _btnBack.Visible = false;
                _btnNext.Text = "Finish";
                _btnNext.Enabled = true;
                _btnCancel.Visible = false;
            }
        }

        private string GetSelectedDns()
        {
            switch (_cmbDns.SelectedIndex)
            {
                case 0: return "1.1.1.1";
                case 1: return "8.8.8.8";
                case 2: return "94.140.14.14";
                case 3: return "9.9.9.9";
                default:
                    string custom = _txtCustomDns.Text.Trim();
                    return Regex.IsMatch(custom, @"^\d{1,3}(\.\d{1,3}){3}$") ? custom : "1.1.1.1";
            }
        }

        private async void OnNextClick(object sender, EventArgs e)
        {
            if (_step == 0)
            {
                ShowStep(1);
            }
            else if (_step == 1)
            {
                if (_cmbDns.SelectedIndex == 4 && !Regex.IsMatch(_txtCustomDns.Text.Trim(), @"^\d{1,3}(\.\d{1,3}){3}$"))
                {
                    MessageBox.Show("Please enter a valid IPv4 DNS address (e.g. 1.0.0.1).", "Invalid DNS", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                ShowStep(2);
                await RunInstallationAsync();
            }
            else if (_step == 3)
            {
                Close();
            }
        }

        private void Log(string msg, int progress)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string, int>(Log), msg, progress);
                return;
            }
            _txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg + "\r\n");
            if (progress >= 0 && progress <= 100) _progressBar.Value = progress;
        }

        private static string FindNodeExe()
        {
            string[] candidates =
            {
                @"C:\App\nodde.js\node.exe",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"nodejs\node.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"nodejs\node.exe")
            };
            foreach (var c in candidates) if (File.Exists(c)) return c;

            try
            {
                var p = new Process
                {
                    StartInfo = new ProcessStartInfo("where.exe", "node.exe")
                    {
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    }
                };
                p.Start();
                string line = p.StandardOutput.ReadLine();
                p.WaitForExit(2000);
                if (!string.IsNullOrWhiteSpace(line) && File.Exists(line.Trim())) return line.Trim();
            }
            catch { }
            return null;
        }

        private async Task RunInstallationAsync()
        {
            string installDir = _txtInstallDir.Text.Trim();
            string dns = GetSelectedDns();
            bool autoStart = _chkAutoStartService.Checked;
            bool sysProxy = _chkSystemProxy.Checked;
            bool shortcuts = _chkDesktopShortcut.Checked;
            bool serviceOnline = false;

            try
            {
                await Task.Run(() =>
                {
                    Log("Stopping any running AeroGate VPN Helper...", 10);
                    try
                    {
                        var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:17890/api/shutdown");
                        req.Method = "POST";
                        req.Timeout = 1500;
                        using (req.GetResponse()) { }
                    }
                    catch { }
                    System.Threading.Thread.Sleep(500);

                    Log("Preparing install directory: " + installDir, 22);
                    Directory.CreateDirectory(installDir);

                    Log("Extracting embedded AeroGate VPN v1.0 package (Xray-core + Extension)...", 40);
                    string tempZip = Path.Combine(Path.GetTempPath(), "AeroGatePayload_" + Guid.NewGuid().ToString("N") + ".zip");
                    using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream("AeroGatePayload.zip"))
                    {
                        if (res == null) throw new InvalidOperationException("Embedded payload missing.");
                        using (var fs = File.Create(tempZip)) res.CopyTo(fs);
                    }

                    using (var archive = ZipFile.OpenRead(tempZip))
                    {
                        foreach (var entry in archive.Entries)
                        {
                            string destPath = Path.Combine(installDir, entry.FullName);
                            if (string.IsNullOrEmpty(entry.Name))
                            {
                                Directory.CreateDirectory(destPath);
                            }
                            else
                            {
                                Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                                entry.ExtractToFile(destPath, true);
                            }
                        }
                    }
                    try { File.Delete(tempZip); } catch { }

                    string packDir = Path.Combine(installDir, "1-Extension-PC");
                    string coreDir = Path.Combine(packDir, "core");
                    _installedExtensionDir = Path.Combine(packDir, "chrome-edge-extension");
                    _installedReadSetup = Path.Combine(packDir, "READSETUP.md");

                    Log("Writing DNS (" + dns + "), System Proxy (" + (sysProxy ? "ON" : "OFF") + ") & Terms settings...", 62);
                    string settingsJson = "{\r\n" +
                        "  \"dnsServer\": \"" + dns + "\",\r\n" +
                        "  \"systemProxy\": " + (sysProxy ? "true" : "false") + ",\r\n" +
                        "  \"termsAccepted\": true\r\n" +
                        "}\r\n";
                    File.WriteAllText(Path.Combine(coreDir, "settings.json"), settingsJson, new UTF8Encoding(false));

                    // Create clean Uninstaller script
                    string uninstallBat = Path.Combine(installDir, "Uninstall-AeroGate-VPN.bat");
                    File.WriteAllText(uninstallBat,
                        "@echo off\r\n" +
                        "title Uninstall AeroGate VPN\r\n" +
                        "curl.exe -s -X POST --max-time 2 http://127.0.0.1:17890/api/shutdown >nul 2>nul\r\n" +
                        "taskkill /F /IM xray.exe >nul 2>nul\r\n" +
                        "schtasks /Delete /TN \"AeroGateVPNHelper\" /F >nul 2>nul\r\n" +
                        "reg delete \"HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run\" /v \"AeroGateVPN\" /f >nul 2>nul\r\n" +
                        "reg delete \"HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\AeroGateVPN\" /f >nul 2>nul\r\n" +
                        "del /q \"%USERPROFILE%\\Desktop\\AeroGate VPN.lnk\" >nul 2>nul\r\n" +
                        "rmdir /s /q \"%APPDATA%\\Microsoft\\Windows\\Start Menu\\Programs\\AeroGate VPN\" >nul 2>nul\r\n" +
                        "echo AeroGate VPN background service and shortcuts removed.\r\n" +
                        "echo You may now delete folder: " + installDir + "\r\n" +
                        "pause\r\n", Encoding.ASCII);

                    string runBat = Path.Combine(packDir, "Run-AeroGate-VPN.bat");

                    if (autoStart)
                    {
                        Log("Registering Windows Background Service (Task Scheduler logon trigger)...", 74);
                        try
                        {
                            using (var runKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                            {
                                if (runKey != null) runKey.DeleteValue("AeroGateVPN", false);
                            }
                            string psTask = "$a = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument '-NoProfile -WindowStyle Hidden -Command \"Start-Process -FilePath \\\"" + runBat + "\\\" -ArgumentList \\\"--start\\\" -WindowStyle Hidden\"'; " +
                                "$t = New-ScheduledTaskTrigger -AtLogOn; " +
                                "Register-ScheduledTask -TaskName 'AeroGateVPNHelper' -Action $a -Trigger $t -Force | Out-Null";
                            var tPsi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command \"" + psTask.Replace("\"", "\\\"") + "\"")
                            { UseShellExecute = false, CreateNoWindow = true };
                            using (var tp = Process.Start(tPsi)) { tp.WaitForExit(5000); }
                        }
                        catch { }
                    }

                    // Register in Windows Apps & Features (HKCU Uninstall)
                    using (var unKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\AeroGateVPN"))
                    {
                        if (unKey != null)
                        {
                            unKey.SetValue("DisplayName", "AeroGate VPN v1.0 (Xray-core)");
                            unKey.SetValue("DisplayVersion", "1.0.0");
                            unKey.SetValue("Publisher", "HuuTrong-2OO6 (MIT License)");
                            unKey.SetValue("InstallLocation", installDir);
                            unKey.SetValue("UninstallString", "cmd.exe /c \"\"" + uninstallBat + "\"\"");
                        }
                    }

                    if (shortcuts)
                    {
                        Log("Creating Desktop & Start Menu shortcuts...", 84);
                        string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "AeroGate VPN.lnk");
                        string startDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "AeroGate VPN");
                        Directory.CreateDirectory(startDir);
                        string startLnk = Path.Combine(startDir, "AeroGate VPN.lnk");
                        string unLnk = Path.Combine(startDir, "Uninstall AeroGate VPN.lnk");
                        CreateShortcut(desktopLnk, runBat, packDir, "Start / Stop AeroGate VPN Xray-core Helper");
                        CreateShortcut(startLnk, runBat, packDir, "Start / Stop AeroGate VPN Xray-core Helper");
                        CreateShortcut(unLnk, uninstallBat, installDir, "Uninstall AeroGate VPN");
                    }

                    string nodeExe = FindNodeExe();
                    if (nodeExe != null)
                    {
                        Log("Starting AeroGate Xray-core Background Service...", 92);
                        Process.Start(new ProcessStartInfo(nodeExe, "server.mjs")
                        {
                            WorkingDirectory = coreDir,
                            WindowStyle = ProcessWindowStyle.Hidden,
                            CreateNoWindow = true,
                            UseShellExecute = false
                        });
                        for (int i = 0; i < 8; i++)
                        {
                            System.Threading.Thread.Sleep(500);
                            try
                            {
                                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:17890/api/status");
                                req.Timeout = 1000;
                                using (var resp = (HttpWebResponse)req.GetResponse())
                                {
                                    if (resp.StatusCode == HttpStatusCode.OK)
                                    {
                                        serviceOnline = true;
                                        break;
                                    }
                                }
                            }
                            catch { }
                        }
                    }
                    else
                    {
                        Log("Warning: Node.js 18+ not found. Please install Node.js from https://nodejs.org/ and run AeroGate VPN shortcut.", 95);
                    }

                    Log("Installation finished!", 100);
                });

                _lblFinishSummary.Text =
                    "Install Folder: " + installDir + "\r\n" +
                    "DNS Server: " + dns + "\r\n" +
                    "Windows System Proxy: " + (sysProxy ? "Enabled (Steam Desktop, Launchers, Chrome & Edge)" : "Browser Extension Only") + "\r\n" +
                    "Background Service: " + (serviceOnline ? "RUNNING (Xray-core on 127.0.0.1:17890)" : "Installed (Install Node.js 18+ to start)") + "\r\n\r\n" +
                    "Next Step to enable the Browser Extension:\r\n" +
                    "1. Open chrome://extensions (Chrome) or edge://extensions (Edge).\r\n" +
                    "2. Enable Developer mode -> click 'Load unpacked'.\r\n" +
                    "3. Select: " + _installedExtensionDir;

                ShowStep(3);
            }
            catch (Exception ex)
            {
                Log("ERROR: " + ex.Message, 0);
                MessageBox.Show("Installation failed:\n" + ex.Message, "AeroGate Setup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                _btnCancel.Enabled = true;
                _btnCancel.Text = "Close";
            }
        }

        private static void CreateShortcut(string lnkPath, string targetPath, string workDir, string desc)
        {
            try
            {
                string ps =
                    "$s=(New-Object -COM WScript.Shell).CreateShortcut('" + lnkPath.Replace("'", "''") + "');" +
                    "$s.TargetPath='" + targetPath.Replace("'", "''") + "';" +
                    "$s.WorkingDirectory='" + workDir.Replace("'", "''") + "';" +
                    "$s.Description='" + desc.Replace("'", "''") + "';" +
                    "$s.Save();";
                var p = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"" + ps + "\"")
                {
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
                if (p != null) p.WaitForExit(4000);
            }
            catch { }
        }
    }
}
