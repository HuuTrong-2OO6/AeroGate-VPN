using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AeroGateDesktop
{
    public sealed class MainForm : Form
    {
        private readonly XrayEngine _engine;
        private readonly bool _startMinimized;
        private bool _forceQuit;

        // Theme & Wallpaper state
        private ActiveTheme _theme;
        private Image _wallpaperImage;
        private int _activeTab = 0; // 0=VPN, 1=DNS, 2=Theme

        // App state
        private string _selectedCountry = "JP";
        private string _selectedContinent = "ALL";
        private string _searchQuery = "";
        private string _connectingStep = "";
        private string _lastError = "";
        private IpCheckResult _ipResult;
        private bool _scanningPings;
        private bool _checkingIp;
        private int _spinnerAngle;
        private Dictionary<string, CountryPingSummary> _pings = new Dictionary<string, CountryPingSummary>();
        private List<CountryInfo> _visibleCountries = new List<CountryInfo>();
        private Dictionary<string, int> _dnsPings = new Dictionary<string, int>();
        private List<AdapterDnsInfo> _adapters = new List<AdapterDnsInfo>();

        // Top Header
        private Panel _headerBar;
        private PictureBox _picLogo;
        private Label _lblBrandTitle;
        private Label _lblBrandSub;
        private RoundedCard _tabPillWrap;
        private RoundedButton _btnTabVpn;
        private RoundedButton _btnTabDns;
        private RoundedButton _btnTabTheme;
        private ComboBox _cmbLang;
        private RoundedButton _btnThemeQuick;
        private RoundedButton _btnAddConfig;
        private RoundedButton _btnSettings;

        // Main Canvas & 3 Tab Containers
        private Panel _canvas;
        private Panel _pnlVpn;
        private Panel _pnlDns;
        private Panel _pnlTheme;

        // Tab 1: VPN (2-Column Balanced Split)
        private RoundedCard _cardHero;
        private Panel _powerPanel;
        private PictureBox _picHeroFlag;
        private Label _lblHeroStatus;
        private Label _lblHeroSub;
        private Label _lblIpPill;
        private Label _lblError;
        private Panel _heroBtnWrap;
        private RoundedButton _btnSwitchNode;
        private RoundedButton _btnCheckIp;

        private RoundedCard _cardQuick;
        private CheckBox _chkSysProxy;
        private CheckBox _chkAutoStart;
        private RoundedButton _btnDnsQuickPill;

        private RoundedCard _cardCountries;
        private Label _lblCountriesTitle;
        private RoundedButton _btnPingAll;
        private RoundedCard _searchWrap;
        private TextBox _txtSearch;
        private RoundedButton _btnClearSearch;
        private FlowLayoutPanel _continentFlow;
        private SmoothCountryList _countryList;

        // Tab 2: DNS Manager (2-Column Balanced Split)
        private RoundedCard _cardDnsLeft;
        private Label _lblDnsTitle;
        private Label _lblAdapterLabel;
        private ComboBox _cmbAdapters;
        private RoundedButton _btnRefreshAdapters;
        private Label _lblCurrentDns;
        private Label _lblPrimary;
        private Label _lblSecondary;
        private RoundedCard _wrapPrimary;
        private RoundedCard _wrapSecondary;
        private TextBox _txtDnsPrimary;
        private TextBox _txtDnsSecondary;
        private RoundedButton _btnApplyWinDns;
        private RoundedButton _btnApplyXrayDns;
        private RoundedButton _btnResetWinDns;
        private RoundedButton _btnFlushDns;
        private Label _lblDnsFeedback;

        private RoundedCard _cardDnsRight;
        private Label _lblPresetsTitle;
        private RoundedButton _btnTestDnsSpeed;
        private FlowLayoutPanel _dnsPresetsFlow;

        // Tab 3: Theme & Wallpaper (2-Column Balanced Split)
        private RoundedCard _cardWallpaperLeft;
        private Label _lblThemeModeTitle;
        private RoundedButton _btnModeDark;
        private RoundedButton _btnModeLight;
        private RoundedButton _btnModeAuto;
        private Label _lblWallpaperTitle;
        private Label _lblWallpaperName;
        private RoundedButton _btnPickWallpaper;
        private RoundedButton _btnClearWallpaper;
        private Label _lblDimTitle;
        private TrackBar _trkDim;
        private Label _lblContrastBadge;
        private Label _lblContrastNote;

        private RoundedCard _cardPalettesRight;
        private Label _lblTextColorsTitle;
        private FlowLayoutPanel _textSwatchesFlow;
        private RoundedButton _btnCustomTextColor;
        private Label _lblPalettesTitle;
        private RoundedButton _btnCustomAccentColor;
        private FlowLayoutPanel _palettesFlow;

        // Tray & Timer
        private NotifyIcon _tray;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _miTrayShow;
        private ToolStripMenuItem _miTrayDisc;
        private ToolStripMenuItem _miTrayResetDns;
        private ToolStripMenuItem _miTrayQuit;
        private Timer _uiTimer;

        public MainForm(XrayEngine engine, bool startMinimized)
        {
            _engine = engine;
            _startMinimized = startMinimized;
            _selectedCountry = _engine.Settings.LastCountry ?? "JP";

            Text = "AeroGate VPN — PC VPN & DNS Manager";
            Size = new Size(924, 676);
            MinimumSize = new Size(880, 620);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            DoubleBuffered = true;

            try
            {
                Icon exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon != null) Icon = exeIcon;
            }
            catch { }

            LoadWallpaperFromSettings();
            RecomputeTheme();
            BuildLayout();
            BuildTray();

            _engine.OnConnectionStep += step => SafeUi(() => { _connectingStep = step; RefreshHeroUi(); });
            _engine.OnTunnelDropped += () => SafeUi(() => { _connectingStep = ""; RefreshAllUi(); });

            _uiTimer = new Timer { Interval = 75 };
            _uiTimer.Tick += (s, e) =>
            {
                if (_engine.IsConnecting)
                {
                    _spinnerAngle = (_spinnerAngle + 14) % 360;
                    _powerPanel.Invalidate();
                }
                else if (_engine.IsConnected)
                {
                    UpdateConnectedSubtitle();
                }
            };
            _uiTimer.Start();

            ApplyThemeToControls();
            ApplyLocalization();
            RefreshAdapters();
            RefreshAllUi();

            Shown += OnFormShown;
            FormClosing += OnFormClosing;
        }

        public void PrepareForScreenshot(int tabIndex, string forceThemeMode, string forcePalette, string wallpaperPath = null)
        {
            if (wallpaperPath != null)
            {
                _engine.Settings.WallpaperPath = wallpaperPath;
                LoadWallpaperFromSettings();
            }
            if (!string.IsNullOrEmpty(forceThemeMode))
            {
                _engine.Settings.ThemeMode = forceThemeMode;
                if (!string.IsNullOrEmpty(forcePalette)) _engine.Settings.AccentPalette = forcePalette;
                _engine.Settings.TextColorMode = "auto";
                RecomputeTheme();
                ApplyThemeToControls();
            }
            SwitchTab(tabIndex);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Program.ShowWindowMessageId && Program.ShowWindowMessageId != 0)
            {
                Show();
                if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                BringToFront();
                Activate();
                return;
            }
            base.WndProc(ref m);
        }

        private void OnFormShown(object sender, EventArgs e)
        {
            if (_startMinimized) Hide();
            TriggerPingSweep(false);
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_forceQuit && _engine.Settings.MinimizeToTray && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            _uiTimer.Stop();
            _engine.Disconnect();
            if (_wallpaperImage != null) { _wallpaperImage.Dispose(); _wallpaperImage = null; }
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); }
        }

        // Paint full-window wallpaper + contrast overlay smoothly with zero flicker
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(_theme.WindowBg);
            if (_wallpaperImage != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                // Cover-fit scaling (no distortion)
                float scale = Math.Max((float)ClientSize.Width / _wallpaperImage.Width, (float)ClientSize.Height / _wallpaperImage.Height);
                int dw = (int)(_wallpaperImage.Width * scale);
                int dh = (int)(_wallpaperImage.Height * scale);
                int dx = (ClientSize.Width - dw) / 2;
                int dy = (ClientSize.Height - dh) / 2;
                g.DrawImage(_wallpaperImage, dx, dy, dw, dh);

                int dimPct = Math.Max(15, Math.Min(88, _engine.Settings.WallpaperDimPercent));
                int alpha = (int)(255.0 * dimPct / 100.0);
                Color veil = _theme.IsDark ? Color.FromArgb(alpha, 7, 12, 24) : Color.FromArgb(alpha, 240, 245, 252);
                using (var br = new SolidBrush(veil))
                    g.FillRectangle(br, ClientRectangle);
            }
        }

        private void LoadWallpaperFromSettings()
        {
            if (_wallpaperImage != null) { _wallpaperImage.Dispose(); _wallpaperImage = null; }
            _wallpaperImage = ThemeManager.LoadWallpaperSafely(_engine.Settings.WallpaperPath);
        }

        private void RecomputeTheme()
        {
            bool isDark = true;
            string mode = (_engine.Settings.ThemeMode ?? "dark").ToLowerInvariant();
            if (mode == "light") isDark = false;
            else if (mode == "auto" && _wallpaperImage != null)
            {
                var analyzed = ThemeManager.AnalyzeWallpaperContrast(_wallpaperImage);
                isDark = analyzed.Item1;
            }
            _theme = ThemeManager.BuildTheme(isDark, _engine.Settings.AccentPalette, _wallpaperImage != null, _engine.Settings, _wallpaperImage);
        }

        // -------------------- Layout Construction --------------------

        private void BuildLayout()
        {
            // 1. Sleek Top Header Bar
            _headerBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 64,
                Padding = new Padding(16, 10, 16, 10)
            };
            _headerBar.Paint += (s, e) =>
            {
                using (var br = new SolidBrush(Color.FromArgb(_wallpaperImage != null ? 225 : 255, _theme.HeaderBg)))
                    e.Graphics.FillRectangle(br, _headerBar.ClientRectangle);
                using (var pen = new Pen(_theme.Border, 1f))
                    e.Graphics.DrawLine(pen, 0, _headerBar.Height - 1, _headerBar.Width, _headerBar.Height - 1);
            };

            _picLogo = new PictureBox
            {
                Size = new Size(34, 34),
                Location = new Point(16, 15),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };
            try
            {
                Icon ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ico != null) _picLogo.Image = ico.ToBitmap();
            }
            catch { }

            _lblBrandTitle = new Label
            {
                Text = "AeroGate VPN",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(58, 10),
                BackColor = Color.Transparent
            };
            _lblBrandSub = new Label
            {
                Text = "Xray-core " + _engine.XrayVersion + " · VPN & DNS",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 8.2f),
                AutoSize = true,
                Location = new Point(59, 34),
                BackColor = Color.Transparent
            };

            // Center 3-Tab Pill Switcher
            _tabPillWrap = new RoundedCard
            {
                Size = new Size(276, 38),
                CornerRadius = 12,
                Padding = new Padding(3)
            };
            _btnTabVpn = new RoundedButton { Text = "VPN", CornerRadius = 9, Size = new Size(88, 30), Location = new Point(4, 4), BorderWidth = 0 };
            _btnTabDns = new RoundedButton { Text = "DNS", CornerRadius = 9, Size = new Size(88, 30), Location = new Point(94, 4), BorderWidth = 0 };
            _btnTabTheme = new RoundedButton { Text = "Theme", CornerRadius = 9, Size = new Size(88, 30), Location = new Point(184, 4), BorderWidth = 0 };
            _btnTabVpn.Click += (s, e) => SwitchTab(0);
            _btnTabDns.Click += (s, e) => SwitchTab(1);
            _btnTabTheme.Click += (s, e) => SwitchTab(2);
            _tabPillWrap.Controls.AddRange(new Control[] { _btnTabVpn, _btnTabDns, _btnTabTheme });

            // Right Actions
            _cmbLang = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 58,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            foreach (var l in I18n.Languages) _cmbLang.Items.Add(l);
            SelectLanguageCombo(_engine.Settings.Language);
            _cmbLang.SelectedIndexChanged += (s, e) =>
            {
                var opt = _cmbLang.SelectedItem as LangOption;
                if (opt != null && opt.Code != _engine.Settings.Language)
                {
                    _engine.Settings.Language = opt.Code;
                    _engine.SaveSettings();
                    ApplyLocalization();
                    RefreshAllUi();
                }
            };

            _btnThemeQuick = new RoundedButton { Text = "Light", CornerRadius = 9, Size = new Size(54, 30), Font = new Font("Segoe UI", 8.2f, FontStyle.Bold) };
            _btnThemeQuick.Click += (s, e) =>
            {
                _engine.Settings.ThemeMode = _theme.IsDark ? "light" : "dark";
                _engine.SaveSettings();
                RecomputeTheme();
                ApplyThemeToControls();
                RefreshAllUi();
            };

            _btnAddConfig = new RoundedButton { Text = "+ Config", CornerRadius = 9, Size = new Size(76, 30), Font = new Font("Segoe UI", 8.3f, FontStyle.Bold) };
            _btnAddConfig.Click += (s, e) => ShowAddConfigDialog();

            _btnSettings = new RoundedButton { Text = "Settings", CornerRadius = 9, Size = new Size(72, 30), Font = new Font("Segoe UI", 8.3f, FontStyle.Bold) };
            _btnSettings.Click += (s, e) => ShowSettingsDialog();

            _headerBar.Controls.AddRange(new Control[] {
                _picLogo, _lblBrandTitle, _lblBrandSub, _tabPillWrap,
                _cmbLang, _btnThemeQuick, _btnAddConfig, _btnSettings
            });
            _headerBar.Resize += (s, e) => LayoutHeader();

            // 2. Main Transparent Canvas (shows wallpaper cleanly!)
            _canvas = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(16, 14, 16, 16)
            };

            _pnlVpn = BuildVpnTab();
            _pnlDns = BuildDnsTab();
            _pnlTheme = BuildThemeTab();
            _pnlDns.Visible = false;
            _pnlTheme.Visible = false;

            _canvas.Controls.Add(_pnlVpn);
            _canvas.Controls.Add(_pnlDns);
            _canvas.Controls.Add(_pnlTheme);

            Controls.Add(_canvas);
            Controls.Add(_headerBar);

            LayoutHeader();
            SwitchTab(0);
        }

        private void LayoutHeader()
        {
            int w = _headerBar.ClientSize.Width;
            int rightX = w - 16;
            _btnSettings.Location = new Point(rightX - _btnSettings.Width, 17); rightX -= (_btnSettings.Width + 6);
            _btnAddConfig.Location = new Point(rightX - _btnAddConfig.Width, 17); rightX -= (_btnAddConfig.Width + 6);
            _btnThemeQuick.Location = new Point(rightX - _btnThemeQuick.Width, 17); rightX -= (_btnThemeQuick.Width + 6);
            _cmbLang.Location = new Point(rightX - _cmbLang.Width, 20); rightX -= (_cmbLang.Width + 12);

            int leftEnd = 228;
            int centerX = leftEnd + Math.Max(4, (rightX - leftEnd - _tabPillWrap.Width) / 2);
            _tabPillWrap.Location = new Point(centerX, 13);
        }

        // -------------------- Tab 1: VPN (2-Column Split) --------------------

        private Panel BuildVpnTab()
        {
            var root = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            // LEFT COLUMN (330px): Hero Card + Quick Switches Card
            var leftCol = new Panel
            {
                Dock = DockStyle.Left,
                Width = 334,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 0, 14, 0)
            };

            _cardHero = new RoundedCard
            {
                Dock = DockStyle.Fill,
                CornerRadius = 16,
                Padding = new Padding(16)
            };

            _powerPanel = new Panel { Size = new Size(108, 108), BackColor = Color.Transparent, Cursor = Cursors.Hand };
            _powerPanel.Paint += PaintPowerButton;
            _powerPanel.Click += (s, e) => OnPowerClick();

            _picHeroFlag = new PictureBox
            {
                Size = new Size(42, 28),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent
            };

            _lblHeroStatus = new Label
            {
                Text = "Ready · Vietnam",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            _lblHeroSub = new Label
            {
                Text = "Click Power or pick any country",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 9f),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };
            _lblIpPill = new Label
            {
                Text = "",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };
            _lblError = new Label
            {
                Text = "",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 8.4f),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent,
                Visible = false
            };

            _heroBtnWrap = new Panel { Height = 34, BackColor = Color.Transparent, Visible = false };
            _btnSwitchNode = new RoundedButton { Text = "Switch Node", CornerRadius = 10, Size = new Size(134, 32), Location = new Point(0, 1) };
            _btnSwitchNode.Click += (s, e) => TriggerConnect(_selectedCountry, true);
            _btnCheckIp = new RoundedButton { Text = "Check IP", CornerRadius = 10, Size = new Size(124, 32), Location = new Point(142, 1) };
            _btnCheckIp.Click += (s, e) => TriggerCheckIp();
            _heroBtnWrap.Controls.AddRange(new Control[] { _btnSwitchNode, _btnCheckIp });

            _cardHero.Controls.AddRange(new Control[] { _powerPanel, _picHeroFlag, _lblHeroStatus, _lblHeroSub, _lblIpPill, _lblError, _heroBtnWrap });
            _cardHero.Resize += (s, e) =>
            {
                int w = _cardHero.ClientSize.Width;
                int topPad = Math.Max(14, (_cardHero.ClientSize.Height - 310) / 2);
                _powerPanel.Location = new Point((w - _powerPanel.Width) / 2, topPad);
                _picHeroFlag.Location = new Point((w - _picHeroFlag.Width) / 2, topPad + 116);
                _lblHeroStatus.SetBounds(12, topPad + 150, w - 24, 28);
                _lblHeroSub.SetBounds(12, topPad + 180, w - 24, 34);
                _lblIpPill.SetBounds(18, topPad + 216, w - 36, 26);
                _lblError.SetBounds(14, topPad + 214, w - 28, 34);
                _heroBtnWrap.SetBounds((w - 266) / 2, topPad + 252, 266, 36);
            };

            var spacer = new Panel { Dock = DockStyle.Bottom, Height = 12, BackColor = Color.Transparent };

            _cardQuick = new RoundedCard
            {
                Dock = DockStyle.Bottom,
                Height = 128,
                CornerRadius = 16,
                Padding = new Padding(14, 12, 14, 12)
            };

            _chkSysProxy = new CheckBox
            {
                Text = "System Proxy (Steam, Chrome, Edge)",
                UseMnemonic = false,
                Location = new Point(14, 12),
                Size = new Size(292, 24),
                Checked = _engine.Settings.AutoSystemProxy,
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            _chkSysProxy.CheckedChanged += (s, e) =>
            {
                _engine.Settings.AutoSystemProxy = _chkSysProxy.Checked;
                _engine.SaveSettings();
                if (_engine.IsConnected && _engine.ActiveHttpPort > 0)
                    WindowsNetwork.SetSystemProxy(_chkSysProxy.Checked, _engine.ActiveHttpPort);
            };

            _chkAutoStart = new CheckBox
            {
                Text = "Start AeroGate VPN with Windows",
                UseMnemonic = false,
                Location = new Point(14, 44),
                Size = new Size(292, 24),
                Checked = WindowsNetwork.GetAutoStartEnabled(),
                Font = new Font("Segoe UI", 8.6f),
                BackColor = Color.Transparent,
                Cursor = Cursors.Hand
            };
            _chkAutoStart.CheckedChanged += (s, e) =>
            {
                WindowsNetwork.SetAutoStartEnabled(_chkAutoStart.Checked, Application.ExecutablePath);
            };

            _btnDnsQuickPill = new RoundedButton
            {
                Text = "DNS: 1.1.1.1  (Change DNS ->)",
                CornerRadius = 10,
                Location = new Point(14, 78),
                Size = new Size(292, 34),
                Font = new Font("Segoe UI", 8.6f, FontStyle.Bold)
            };
            _btnDnsQuickPill.Click += (s, e) => SwitchTab(1);

            _cardQuick.Controls.AddRange(new Control[] { _chkSysProxy, _chkAutoStart, _btnDnsQuickPill });

            leftCol.Controls.Add(_cardHero);
            leftCol.Controls.Add(spacer);
            leftCol.Controls.Add(_cardQuick);

            // RIGHT COLUMN (Fill): Rounded Countries Explorer Card
            _cardCountries = new RoundedCard
            {
                Dock = DockStyle.Fill,
                CornerRadius = 16,
                Padding = new Padding(14, 12, 14, 12)
            };

            var headRow = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.Transparent };
            _lblCountriesTitle = new Label
            {
                Text = "66 Countries (Near -> Far)",
                UseMnemonic = false,
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 0)
            };
            _btnPingAll = new RoundedButton { Text = "Ping", CornerRadius = 9, Size = new Size(82, 28), Dock = DockStyle.Right, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _btnPingAll.Click += (s, e) => TriggerPingSweep(true);
            headRow.Controls.Add(_lblCountriesTitle);
            headRow.Controls.Add(_btnPingAll);

            var gap1 = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent };

            _searchWrap = new RoundedCard { Dock = DockStyle.Top, Height = 36, CornerRadius = 10, Padding = new Padding(12, 7, 6, 5) };
            _txtSearch = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5f)
            };
            _txtSearch.GotFocus += (s, e) =>
            {
                if (_searchQuery.Length == 0) { _txtSearch.Text = ""; _txtSearch.ForeColor = _theme.TextPrimary; }
            };
            _txtSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrEmpty(_txtSearch.Text))
                {
                    _txtSearch.ForeColor = _theme.TextMuted;
                    _txtSearch.Text = I18n.Get(_engine.Settings.Language).SearchPlaceholder;
                }
            };
            _txtSearch.TextChanged += (s, e) =>
            {
                if (!_txtSearch.Focused && _searchQuery.Length == 0 && _txtSearch.Text == I18n.Get(_engine.Settings.Language).SearchPlaceholder) return;
                _searchQuery = _txtSearch.Text;
                _btnClearSearch.Visible = _searchQuery.Length > 0;
                RebuildCountryList(true);
            };

            _btnClearSearch = new RoundedButton { Text = "X", CornerRadius = 7, Dock = DockStyle.Right, Width = 26, BorderWidth = 0, Visible = false };
            _btnClearSearch.Click += (s, e) =>
            {
                _searchQuery = "";
                _txtSearch.Text = "";
                _txtSearch.Focus();
                _btnClearSearch.Visible = false;
                RebuildCountryList(true);
            };
            _searchWrap.Controls.Add(_txtSearch);
            _searchWrap.Controls.Add(_btnClearSearch);

            _continentFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.Transparent,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 7, 0, 3)
            };

            _countryList = new SmoothCountryList
            {
                Dock = DockStyle.Fill
            };
            _countryList.CountryClicked += c =>
            {
                if (_engine.IsConnected && _engine.ActiveNode != null && _engine.ActiveNode.Country == c.Code) return;
                TriggerConnect(c.Code, false);
            };

            _cardCountries.Controls.Add(_countryList);
            _cardCountries.Controls.Add(_continentFlow);
            _cardCountries.Controls.Add(_searchWrap);
            _cardCountries.Controls.Add(gap1);
            _cardCountries.Controls.Add(headRow);

            root.Controls.Add(_cardCountries);
            root.Controls.Add(leftCol);
            return root;
        }

        // -------------------- Tab 2: DNS Manager (2-Column Split) --------------------

        private Panel BuildDnsTab()
        {
            var root = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            // LEFT COLUMN: Adapter + Custom IPv4 + 4 Action Buttons
            var leftCol = new Panel { Dock = DockStyle.Left, Width = 416, BackColor = Color.Transparent, Padding = new Padding(0, 0, 14, 0) };
            _cardDnsLeft = new RoundedCard { Dock = DockStyle.Fill, CornerRadius = 16, Padding = new Padding(16) };

            _lblDnsTitle = new Label { Text = "Windows & Xray DNS Manager", UseMnemonic = false, Font = new Font("Segoe UI", 12f, FontStyle.Bold), Location = new Point(16, 14), AutoSize = true, BackColor = Color.Transparent };
            _lblAdapterLabel = new Label { Text = "Active Network Adapter:", UseMnemonic = false, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(16, 48), AutoSize = true, BackColor = Color.Transparent };

            _cmbAdapters = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(16, 70), Width = 280, FlatStyle = FlatStyle.Flat };
            _cmbAdapters.SelectedIndexChanged += (s, e) => UpdateCurrentDnsDisplay();

            _btnRefreshAdapters = new RoundedButton { Text = "Refresh", CornerRadius = 9, Location = new Point(304, 68), Size = new Size(78, 28) };
            _btnRefreshAdapters.Click += (s, e) => RefreshAdapters();

            _lblCurrentDns = new Label { Text = "Current Windows DNS: ...", UseMnemonic = false, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Location = new Point(16, 108), Size = new Size(368, 24), BackColor = Color.Transparent };

            _lblPrimary = new Label { Text = "Primary IPv4 DNS:", UseMnemonic = false, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(16, 148), AutoSize = true, BackColor = Color.Transparent };
            _wrapPrimary = new RoundedCard { Location = new Point(16, 170), Size = new Size(176, 36), CornerRadius = 10, Padding = new Padding(10, 7, 10, 6) };
            _txtDnsPrimary = new TextBox { Text = _engine.Settings.DnsPrimary, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Font = new Font("Consolas", 10.5f, FontStyle.Bold) };
            _wrapPrimary.Controls.Add(_txtDnsPrimary);

            _lblSecondary = new Label { Text = "Secondary IPv4 DNS:", UseMnemonic = false, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(206, 148), AutoSize = true, BackColor = Color.Transparent };
            _wrapSecondary = new RoundedCard { Location = new Point(206, 170), Size = new Size(176, 36), CornerRadius = 10, Padding = new Padding(10, 7, 10, 6) };
            _txtDnsSecondary = new TextBox { Text = _engine.Settings.DnsSecondary, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Font = new Font("Consolas", 10.5f, FontStyle.Bold) };
            _wrapSecondary.Controls.Add(_txtDnsSecondary);

            _btnApplyWinDns = new RoundedButton { Text = "Apply to Windows Adapter (Admin)", CornerRadius = 11, Location = new Point(16, 224), Size = new Size(366, 40), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), BorderWidth = 0 };
            _btnApplyWinDns.Click += (s, e) => OnApplyWindowsDns();

            _btnApplyXrayDns = new RoundedButton { Text = "Apply to VPN Tunnel DNS", CornerRadius = 11, Location = new Point(16, 274), Size = new Size(366, 36), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            _btnApplyXrayDns.Click += (s, e) => OnApplyXrayDns();

            _btnResetWinDns = new RoundedButton { Text = "Reset Auto (DHCP)", CornerRadius = 10, Location = new Point(16, 322), Size = new Size(182, 36), Font = new Font("Segoe UI", 8.6f, FontStyle.Bold) };
            _btnResetWinDns.Click += (s, e) => OnResetWindowsDns();

            _btnFlushDns = new RoundedButton { Text = "Flush DNS Cache", CornerRadius = 10, Location = new Point(206, 322), Size = new Size(176, 36), Font = new Font("Segoe UI", 8.6f, FontStyle.Bold) };
            _btnFlushDns.Click += (s, e) => OnFlushDns();

            _lblDnsFeedback = new Label { Text = "", UseMnemonic = false, Location = new Point(16, 374), Size = new Size(366, 48), Font = new Font("Segoe UI", 8.6f, FontStyle.Bold), BackColor = Color.Transparent };

            _cardDnsLeft.Controls.AddRange(new Control[] {
                _lblDnsTitle, _lblAdapterLabel, _cmbAdapters, _btnRefreshAdapters, _lblCurrentDns,
                _lblPrimary, _wrapPrimary, _lblSecondary, _wrapSecondary,
                _btnApplyWinDns, _btnApplyXrayDns, _btnResetWinDns, _btnFlushDns, _lblDnsFeedback
            });
            leftCol.Controls.Add(_cardDnsLeft);

            // RIGHT COLUMN: 5 Quick DNS Preset Cards + Test DNS Speed
            _cardDnsRight = new RoundedCard { Dock = DockStyle.Fill, CornerRadius = 16, Padding = new Padding(16, 14, 16, 14) };
            var head = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.Transparent };
            _lblPresetsTitle = new Label { Text = "Quick DNS Presets", UseMnemonic = false, Dock = DockStyle.Left, AutoSize = true, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), BackColor = Color.Transparent, Padding = new Padding(0, 5, 0, 0) };
            _btnTestDnsSpeed = new RoundedButton { Text = "Test DNS Speed", CornerRadius = 9, Dock = DockStyle.Right, Width = 128, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _btnTestDnsSpeed.Click += (s, e) => RunDnsSpeedTest();
            head.Controls.Add(_lblPresetsTitle);
            head.Controls.Add(_btnTestDnsSpeed);

            _dnsPresetsFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 10, 0, 0)
            };
            _dnsPresetsFlow.Resize += (s, e) => RebuildDnsPresetCards();

            _cardDnsRight.Controls.Add(_dnsPresetsFlow);
            _cardDnsRight.Controls.Add(head);

            root.Controls.Add(_cardDnsRight);
            root.Controls.Add(leftCol);
            return root;
        }

        // -------------------- Tab 3: Theme, Dark/Light & Wallpaper --------------------

        private Panel BuildThemeTab()
        {
            var root = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            var leftCol = new Panel { Dock = DockStyle.Left, Width = 386, BackColor = Color.Transparent, Padding = new Padding(0, 0, 14, 0) };
            _cardWallpaperLeft = new RoundedCard { Dock = DockStyle.Fill, CornerRadius = 16, Padding = new Padding(16) };

            _lblThemeModeTitle = new Label { Text = "Appearance Mode (Light / Dark)", UseMnemonic = false, Font = new Font("Segoe UI", 11f, FontStyle.Bold), Location = new Point(16, 16), AutoSize = true, BackColor = Color.Transparent };

            _btnModeDark = new RoundedButton { Text = "Dark Mode", CornerRadius = 10, Location = new Point(16, 48), Size = new Size(108, 36) };
            _btnModeLight = new RoundedButton { Text = "Light Mode", CornerRadius = 10, Location = new Point(132, 48), Size = new Size(108, 36) };
            _btnModeAuto = new RoundedButton { Text = "Auto", CornerRadius = 10, Location = new Point(248, 48), Size = new Size(106, 36) };
            _btnModeDark.Click += (s, e) => SetThemeMode("dark");
            _btnModeLight.Click += (s, e) => SetThemeMode("light");
            _btnModeAuto.Click += (s, e) => SetThemeMode("auto");

            _lblWallpaperTitle = new Label { Text = "Custom Wallpaper Background", UseMnemonic = false, Font = new Font("Segoe UI", 11f, FontStyle.Bold), Location = new Point(16, 108), AutoSize = true, BackColor = Color.Transparent };
            _lblWallpaperName = new Label { Text = "No wallpaper selected (solid clean theme)", UseMnemonic = false, Font = new Font("Segoe UI", 8.5f), Location = new Point(16, 136), Size = new Size(340, 22), BackColor = Color.Transparent };

            _btnPickWallpaper = new RoundedButton { Text = "Choose Wallpaper Image...", CornerRadius = 10, Location = new Point(16, 166), Size = new Size(216, 38), BorderWidth = 0 };
            _btnPickWallpaper.Click += (s, e) => PickWallpaperImage();

            _btnClearWallpaper = new RoundedButton { Text = "Reset", CornerRadius = 10, Location = new Point(240, 166), Size = new Size(114, 38) };
            _btnClearWallpaper.Click += (s, e) =>
            {
                _engine.Settings.WallpaperPath = "";
                _engine.SaveSettings();
                LoadWallpaperFromSettings();
                RecomputeTheme();
                ApplyThemeToControls();
                Invalidate(true);
            };

            _lblDimTitle = new Label { Text = "Wallpaper Contrast Overlay: 58%", UseMnemonic = false, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Location = new Point(16, 224), AutoSize = true, BackColor = Color.Transparent };
            _trkDim = new TrackBar
            {
                Minimum = 15,
                Maximum = 88,
                TickFrequency = 10,
                Value = Math.Max(15, Math.Min(88, _engine.Settings.WallpaperDimPercent)),
                Location = new Point(14, 250),
                Size = new Size(342, 42)
            };
            _trkDim.Scroll += (s, e) =>
            {
                _engine.Settings.WallpaperDimPercent = _trkDim.Value;
                _engine.SaveSettings();
                RecomputeTheme();
                ApplyThemeToControls();
                Invalidate(true);
            };

            _lblContrastBadge = new Label
            {
                Text = "WCAG Contrast: 14.5:1 (AAA)",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                Location = new Point(16, 298),
                Size = new Size(340, 24),
                BackColor = Color.Transparent
            };

            _lblContrastNote = new Label
            {
                Text = "Tip: Choosing any wallpaper automatically calculates the highest-contrast text color (WCAG AAA) or lets you pick your own color on the right.",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 8.4f),
                Location = new Point(16, 326),
                Size = new Size(338, 76),
                BackColor = Color.Transparent
            };

            _cardWallpaperLeft.Controls.AddRange(new Control[] {
                _lblThemeModeTitle, _btnModeDark, _btnModeLight, _btnModeAuto,
                _lblWallpaperTitle, _lblWallpaperName, _btnPickWallpaper, _btnClearWallpaper,
                _lblDimTitle, _trkDim, _lblContrastBadge, _lblContrastNote
            });
            leftCol.Controls.Add(_cardWallpaperLeft);

            // RIGHT COLUMN: Text Contrast Color Picker + 6 Accent Palettes + Custom Accent Picker
            _cardPalettesRight = new RoundedCard { Dock = DockStyle.Fill, CornerRadius = 16, Padding = new Padding(16, 14, 16, 14) };

            var textHead = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.Transparent };
            _lblTextColorsTitle = new Label
            {
                Text = "Text Color (Auto WCAG Contrast or Custom)",
                UseMnemonic = false,
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 0)
            };
            _btnCustomTextColor = new RoundedButton { Text = "Custom Text...", CornerRadius = 8, Dock = DockStyle.Right, Width = 114, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _btnCustomTextColor.Click += (s, e) => PickCustomTextColor();
            textHead.Controls.Add(_lblTextColorsTitle);
            textHead.Controls.Add(_btnCustomTextColor);

            _textSwatchesFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 76,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 4)
            };

            var palHead = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 0) };
            _lblPalettesTitle = new Label
            {
                Text = "Accent & Surface Palettes",
                UseMnemonic = false,
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                BackColor = Color.Transparent,
                Padding = new Padding(0, 3, 0, 0)
            };
            _btnCustomAccentColor = new RoundedButton { Text = "Custom Accent...", CornerRadius = 8, Dock = DockStyle.Right, Width = 122, Font = new Font("Segoe UI", 8f, FontStyle.Bold) };
            _btnCustomAccentColor.Click += (s, e) => PickCustomAccentColor();
            palHead.Controls.Add(_lblPalettesTitle);
            palHead.Controls.Add(_btnCustomAccentColor);

            _palettesFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 0)
            };
            _palettesFlow.Resize += (s, e) => RebuildPaletteCards();

            _cardPalettesRight.Controls.Add(_palettesFlow);
            _cardPalettesRight.Controls.Add(palHead);
            _cardPalettesRight.Controls.Add(_textSwatchesFlow);
            _cardPalettesRight.Controls.Add(textHead);

            root.Controls.Add(_cardPalettesRight);
            root.Controls.Add(leftCol);
            return root;
        }

        private void SetThemeMode(string mode)
        {
            _engine.Settings.ThemeMode = mode;
            _engine.SaveSettings();
            RecomputeTheme();
            ApplyThemeToControls();
            RefreshAllUi();
        }

        private void PickWallpaperImage()
        {
            using (var ofd = new OpenFileDialog
            {
                Title = "Select Wallpaper Image",
                Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"
            })
            {
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                _engine.Settings.WallpaperPath = ofd.FileName;
                LoadWallpaperFromSettings();
                if (_wallpaperImage != null)
                {
                    var analyzed = ThemeManager.AnalyzeWallpaperContrast(_wallpaperImage);
                    _engine.Settings.ThemeMode = analyzed.Item1 ? "dark" : "light";
                    _engine.Settings.AccentPalette = analyzed.Item2;
                    _engine.Settings.TextColorMode = "auto"; // Auto-calculate highest-contrast WCAG text color!
                }
                _engine.SaveSettings();
                RecomputeTheme();
                ApplyThemeToControls();
                RefreshAllUi();
            }
        }

        private void PickCustomTextColor()
        {
            using (var cd = new ColorDialog { Color = _theme.TextPrimary, FullOpen = true })
            {
                if (cd.ShowDialog(this) != DialogResult.OK) return;
                _engine.Settings.TextColorMode = "custom";
                _engine.Settings.CustomTextHex = ThemeManager.ToHexColor(cd.Color);
                _engine.SaveSettings();
                RecomputeTheme();
                ApplyThemeToControls();
                RefreshAllUi();
            }
        }

        private void PickCustomAccentColor()
        {
            using (var cd = new ColorDialog { Color = _theme.Accent, FullOpen = true })
            {
                if (cd.ShowDialog(this) != DialogResult.OK) return;
                _engine.Settings.AccentPalette = "custom";
                _engine.Settings.CustomAccentHex = ThemeManager.ToHexColor(cd.Color);
                _engine.SaveSettings();
                RecomputeTheme();
                ApplyThemeToControls();
                RefreshAllUi();
            }
        }

        private void RebuildTextSwatchButtons()
        {
            _textSwatchesFlow.Controls.Clear();
            bool isVi = _engine.Settings.Language == "vi";
            string curMode = (_engine.Settings.TextColorMode ?? "auto").ToLowerInvariant();
            foreach (var sw in ThemeManager.TextSwatches)
            {
                var item = sw;
                bool active = (curMode == item.Id);
                string label = isVi ? item.NameVi : item.NameEn;
                int w = Math.Max(78, TextRenderer.MeasureText(label, new Font("Segoe UI", 8f, FontStyle.Bold)).Width + 18);
                var btn = new RoundedButton
                {
                    Text = label,
                    CornerRadius = 9,
                    Size = new Size(w, 29),
                    Font = new Font("Segoe UI", 7.8f, active ? FontStyle.Bold : FontStyle.Regular),
                    Margin = new Padding(0, 0, 6, 6)
                };
                if (active) StylePrimaryButton(btn);
                else
                {
                    Color fg = item.SwatchColor.IsEmpty ? _theme.Accent : item.SwatchColor;
                    // Guarantee >= 4.5:1 contrast for every text swatch preview pill on both Dark & Light themes!
                    if (!item.SwatchColor.IsEmpty && ThemeManager.WcagContrast(fg, _theme.InputBg) < 4.5)
                    {
                        bool swatchIsLight = ThemeManager.RelativeLuminance(fg) > 0.30;
                        btn.FillColor = swatchIsLight ? Color.FromArgb(18, 28, 46) : Color.FromArgb(241, 245, 251);
                        btn.HoverColor = swatchIsLight ? Color.FromArgb(30, 44, 68) : Color.White;
                        btn.TextColor = fg;
                        btn.BorderColor = swatchIsLight ? Color.FromArgb(56, 74, 104) : Color.FromArgb(185, 200, 222);
                        btn.BorderWidth = 1f;
                    }
                    else StyleSecondaryButton(btn, fg);
                }
                btn.Click += (s, e) =>
                {
                    _engine.Settings.TextColorMode = item.Id;
                    _engine.SaveSettings();
                    RecomputeTheme();
                    ApplyThemeToControls();
                    RefreshAllUi();
                };
                _textSwatchesFlow.Controls.Add(btn);
            }
        }

        private bool _rebuildingPalettes;

        private void RebuildPaletteCards()
        {
            if (_rebuildingPalettes || _palettesFlow == null) return;
            _rebuildingPalettes = true;
            _palettesFlow.SuspendLayout();
            try
            {
                _palettesFlow.Controls.Clear();
                bool isVi = _engine.Settings.Language == "vi";
                int availW = Math.Max(400, _palettesFlow.ClientSize.Width);
                int cardW = Math.Max(188, (availW - 18) / 2);

                foreach (var pal in ThemeManager.Palettes)
                {
                    var p = pal;
                    bool active = p.Id.Equals(_theme.PaletteId, StringComparison.OrdinalIgnoreCase);
                    Color swAccent = _theme.IsDark ? p.AccentDark : p.AccentLight;
                    Color swTint = _theme.IsDark ? p.SurfaceTintDark : p.SurfaceTintLight;

                    var card = new RoundedCard
                    {
                        Size = new Size(cardW, 76),
                        CornerRadius = 12,
                        FillColor = Color.FromArgb(_theme.CardAlpha, active ? ThemeManager.Blend(swTint, swAccent, 0.16f) : _theme.CardBg),
                        BorderColor = active ? swAccent : _theme.Border,
                        BorderWidth = active ? 2f : 1f,
                        Cursor = Cursors.Hand,
                        Margin = new Padding(0, 0, 8, 8)
                    };

                    var swatch = new Panel { Size = new Size(32, 32), Location = new Point(12, 12), BackColor = Color.Transparent };
                    swatch.Paint += (s, e) =>
                    {
                        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                        using (var br = new SolidBrush(swAccent)) e.Graphics.FillEllipse(br, 2, 2, 26, 26);
                        using (var pen = new Pen(_theme.TextPrimary, active ? 2f : 1f)) e.Graphics.DrawEllipse(pen, 2, 2, 26, 26);
                    };

                    var lblName = new Label
                    {
                        Text = isVi ? p.NameVi : p.NameEn,
                        UseMnemonic = false,
                        Font = new Font("Segoe UI", 9.3f, FontStyle.Bold),
                        ForeColor = active ? swAccent : _theme.TextPrimary,
                        Location = new Point(52, 11),
                        Size = new Size(cardW - 60, 20),
                        BackColor = Color.Transparent
                    };
                    var lblHint = new Label
                    {
                        Text = isVi ? p.HintVi : p.HintEn,
                        UseMnemonic = false,
                        Font = new Font("Segoe UI", 7.6f),
                        ForeColor = _theme.TextMuted,
                        Location = new Point(52, 32),
                        Size = new Size(cardW - 60, 36),
                        BackColor = Color.Transparent
                    };

                    EventHandler pick = (s, e) =>
                    {
                        _engine.Settings.AccentPalette = p.Id;
                        _engine.SaveSettings();
                        RecomputeTheme();
                        ApplyThemeToControls();
                        RefreshAllUi();
                    };
                    card.Click += pick;
                    swatch.Click += pick;
                    lblName.Click += pick;
                    lblHint.Click += pick;

                    card.Controls.AddRange(new Control[] { swatch, lblName, lblHint });
                    _palettesFlow.Controls.Add(card);
                }
            }
            finally
            {
                _palettesFlow.ResumeLayout(true);
                _rebuildingPalettes = false;
            }
        }

        // -------------------- Apply Active Theme Everywhere --------------------

        private void ApplyThemeToControls()
        {
            var th = _theme;
            Color cardFill = Color.FromArgb(th.CardAlpha, th.CardBg);
            Color inputFill = Color.FromArgb(th.IsDark ? 225 : 245, th.InputBg);

            BackColor = th.WindowBg;
            ForeColor = th.TextPrimary;

            _lblBrandTitle.ForeColor = th.TextPrimary;
            _lblBrandSub.ForeColor = th.Accent;

            _tabPillWrap.FillColor = Color.FromArgb(th.IsDark ? 220 : 240, th.InputBg);
            _tabPillWrap.BorderColor = th.Border;

            StyleSecondaryButton(_btnThemeQuick, th.Accent);
            _btnThemeQuick.Text = th.IsDark ? "Light" : "Dark";
            StyleSecondaryButton(_btnAddConfig, th.Accent);
            StyleSecondaryButton(_btnSettings, th.TextPrimary);

            _cmbLang.BackColor = th.CardBg;
            _cmbLang.ForeColor = th.TextPrimary;

            // VPN Cards
            _cardHero.FillColor = cardFill; _cardHero.BorderColor = th.Border;
            _cardQuick.FillColor = cardFill; _cardQuick.BorderColor = th.Border;
            _cardCountries.FillColor = cardFill; _cardCountries.BorderColor = th.Border;

            _lblIpPill.BackColor = th.InputBg; _lblIpPill.ForeColor = th.Accent;
            _lblError.ForeColor = th.Red;
            StyleSecondaryButton(_btnSwitchNode, th.TextPrimary);
            StyleSecondaryButton(_btnCheckIp, th.Accent);
            _chkSysProxy.ForeColor = th.TextPrimary;
            _chkAutoStart.ForeColor = th.TextMuted;
            StyleSecondaryButton(_btnDnsQuickPill, th.Accent);

            _lblCountriesTitle.ForeColor = th.TextPrimary;
            StyleSecondaryButton(_btnPingAll, th.Accent);
            _searchWrap.FillColor = inputFill; _searchWrap.BorderColor = th.Border;
            _txtSearch.BackColor = th.InputBg;
            _txtSearch.ForeColor = _searchQuery.Length > 0 ? th.TextPrimary : th.TextMuted;
            _btnClearSearch.FillColor = th.InputBg; _btnClearSearch.HoverColor = th.CardHoverBg; _btnClearSearch.TextColor = th.TextMuted;

            _countryList.Theme = th;
            _countryList.Invalidate();

            // DNS Cards
            _cardDnsLeft.FillColor = cardFill; _cardDnsLeft.BorderColor = th.Border;
            _cardDnsRight.FillColor = cardFill; _cardDnsRight.BorderColor = th.Border;
            _lblDnsTitle.ForeColor = th.TextPrimary;
            _lblAdapterLabel.ForeColor = th.TextMuted;
            _cmbAdapters.BackColor = th.InputBg; _cmbAdapters.ForeColor = th.TextPrimary;
            StyleSecondaryButton(_btnRefreshAdapters, th.Accent);
            _lblCurrentDns.ForeColor = th.Green;
            _lblPrimary.ForeColor = th.TextMuted; _lblSecondary.ForeColor = th.TextMuted;
            _wrapPrimary.FillColor = inputFill; _wrapPrimary.BorderColor = th.Border;
            _wrapSecondary.FillColor = inputFill; _wrapSecondary.BorderColor = th.Border;
            _txtDnsPrimary.BackColor = th.InputBg; _txtDnsPrimary.ForeColor = th.TextPrimary;
            _txtDnsSecondary.BackColor = th.InputBg; _txtDnsSecondary.ForeColor = th.TextPrimary;

            StylePrimaryButton(_btnApplyWinDns);
            StyleSecondaryButton(_btnApplyXrayDns, th.Green); _btnApplyXrayDns.BorderColor = th.Green;
            StyleSecondaryButton(_btnResetWinDns, th.Amber);
            StyleSecondaryButton(_btnFlushDns, th.TextPrimary);
            _lblPresetsTitle.ForeColor = th.TextPrimary;
            StyleSecondaryButton(_btnTestDnsSpeed, th.Accent);

            // Theme Tab Cards
            _cardWallpaperLeft.FillColor = cardFill; _cardWallpaperLeft.BorderColor = th.Border;
            _cardPalettesRight.FillColor = cardFill; _cardPalettesRight.BorderColor = th.Border;
            _lblThemeModeTitle.ForeColor = th.TextPrimary;
            _lblWallpaperTitle.ForeColor = th.TextPrimary;
            bool isViTheme = _engine.Settings.Language == "vi";
            _lblWallpaperName.ForeColor = th.TextMuted;
            _lblWallpaperName.Text = _wallpaperImage != null
                ? ((isViTheme ? "\u0110ang d\u00F9ng: " : "Active: ") + Path.GetFileName(_engine.Settings.WallpaperPath))
                : (isViTheme ? "Ch\u01B0a ch\u1ECDn \u1EA3nh n\u1EC1n (n\u1EC1n tr\u01A1n s\u1EA1ch)" : "No wallpaper selected (clean theme)");
            _lblDimTitle.ForeColor = th.TextPrimary;
            _lblDimTitle.Text = (isViTheme ? "\u0110\u1ED9 m\u1EDD l\u1EDBp ph\u1EE7 \u1EA3nh n\u1EC1n: " : "Wallpaper Contrast Overlay: ") + _engine.Settings.WallpaperDimPercent + "%";
            _trkDim.BackColor = th.CardBg;
            string wcagGrade = th.ContrastRatio >= 7.0 ? "AAA \u2713" : (th.ContrastRatio >= 4.5 ? "AA \u2713" : (isViTheme ? "Th\u1EA5p!" : "Low!"));
            _lblContrastBadge.Text = (isViTheme ? "\u0110\u1ED9 t\u01B0\u01A1ng ph\u1EA3n ch\u1EEF: " : "Text Contrast (WCAG): ") + th.ContrastRatio.ToString("0.0") + ":1 (" + wcagGrade + ")";
            _lblContrastBadge.ForeColor = th.ContrastRatio >= 7.0 ? th.Green : (th.ContrastRatio >= 4.5 ? th.Accent : th.Amber);
            _lblContrastNote.ForeColor = th.TextMuted;
            _lblTextColorsTitle.ForeColor = th.TextPrimary;
            _lblPalettesTitle.ForeColor = th.TextPrimary;
            StyleSecondaryButton(_btnCustomTextColor, th.Accent);
            StyleSecondaryButton(_btnCustomAccentColor, th.Accent);

            string mode = (_engine.Settings.ThemeMode ?? "dark").ToLowerInvariant();
            StyleModeButton(_btnModeDark, mode == "dark");
            StyleModeButton(_btnModeLight, mode == "light");
            StyleModeButton(_btnModeAuto, mode == "auto");
            StylePrimaryButton(_btnPickWallpaper);
            StyleSecondaryButton(_btnClearWallpaper, th.TextPrimary);

            UpdateTabStyles();
            RebuildContinentChips();
            RebuildDnsPresetCards();
            RebuildTextSwatchButtons();
            RebuildPaletteCards();
            _headerBar.Invalidate();
            Invalidate(true);
        }

        private void StylePrimaryButton(RoundedButton btn)
        {
            btn.FillColor = _theme.Accent;
            btn.HoverColor = ThemeManager.Lighten(_theme.Accent, 18);
            btn.TextColor = _theme.AccentInk;
            btn.BorderColor = _theme.Accent;
            btn.BorderWidth = 0;
            btn.Invalidate();
        }

        private void StyleSecondaryButton(RoundedButton btn, Color fg)
        {
            btn.FillColor = Color.FromArgb(_theme.IsDark ? 225 : 245, _theme.InputBg);
            btn.HoverColor = _theme.CardHoverBg;
            btn.TextColor = fg;
            btn.BorderColor = _theme.Border;
            btn.BorderWidth = 1f;
            btn.Invalidate();
        }

        private void StyleModeButton(RoundedButton btn, bool active)
        {
            if (active) StylePrimaryButton(btn);
            else StyleSecondaryButton(btn, _theme.TextPrimary);
        }

        private void UpdateTabStyles()
        {
            RoundedButton[] tabs = new[] { _btnTabVpn, _btnTabDns, _btnTabTheme };
            for (int i = 0; i < tabs.Length; i++)
            {
                if (i == _activeTab) StylePrimaryButton(tabs[i]);
                else
                {
                    tabs[i].FillColor = Color.Transparent;
                    tabs[i].HoverColor = Color.FromArgb(40, _theme.Accent);
                    tabs[i].TextColor = _theme.TextMuted;
                    tabs[i].BorderWidth = 0;
                    tabs[i].Invalidate();
                }
            }
        }

        private void SwitchTab(int idx)
        {
            _activeTab = idx;
            _pnlVpn.Visible = (idx == 0);
            _pnlDns.Visible = (idx == 1);
            _pnlTheme.Visible = (idx == 2);
            UpdateTabStyles();
            if (idx == 1) { RefreshAdapters(); RebuildDnsPresetCards(); }
            if (idx == 2) { RebuildPaletteCards(); }
        }

        // -------------------- Tray & VPN Actions --------------------

        private void BuildTray()
        {
            _trayMenu = new ContextMenuStrip();
            _miTrayShow = new ToolStripMenuItem("Open AeroGate VPN", null, (s, e) => RestoreFromTray());
            _miTrayDisc = new ToolStripMenuItem("Disconnect VPN", null, (s, e) => { _engine.Disconnect(); RefreshAllUi(); });
            _miTrayResetDns = new ToolStripMenuItem("Reset Windows DNS (Auto)", null, (s, e) => OnResetWindowsDns());
            _miTrayQuit = new ToolStripMenuItem("Quit AeroGate VPN", null, (s, e) => { _forceQuit = true; Close(); });
            _trayMenu.Items.AddRange(new ToolStripItem[] { _miTrayShow, _miTrayDisc, _miTrayResetDns, new ToolStripSeparator(), _miTrayQuit });

            _tray = new NotifyIcon
            {
                Icon = Icon ?? CreateStatusIcon(false),
                Text = "AeroGate VPN — Ready",
                ContextMenuStrip = _trayMenu,
                Visible = true
            };
            _tray.DoubleClick += (s, e) => RestoreFromTray();
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void OnPowerClick()
        {
            if (_engine.IsConnected || _engine.IsConnecting)
            {
                _engine.Disconnect();
                _connectingStep = "";
                _lastError = "";
                _ipResult = null;
                RefreshAllUi();
            }
            else
            {
                TriggerConnect(_selectedCountry, false);
            }
        }

        private void TriggerConnect(string countryCode, bool rotate)
        {
            _selectedCountry = countryCode;
            _lastError = "";
            _ipResult = null;
            _connectingStep = "Scanning ping near -> far...";
            RefreshAllUi();

            Task.Run(async () =>
            {
                try
                {
                    await _engine.ConnectCountryAsync(countryCode, rotate).ConfigureAwait(false);
                    SafeUi(() =>
                    {
                        _connectingStep = "";
                        _pings = _engine.GetPingSnapshot();
                        RefreshAllUi();
                    });
                }
                catch (Exception ex)
                {
                    SafeUi(() =>
                    {
                        _connectingStep = "";
                        _lastError = ex.Message;
                        RefreshAllUi();
                    });
                }
            });
        }

        private void TriggerPingSweep(bool force)
        {
            if (_scanningPings) return;
            _scanningPings = true;
            RefreshPingButton();
            _countryList.ScanningPings = true;
            _countryList.Invalidate();
            Task.Run(async () =>
            {
                try
                {
                    var res = await _engine.MeasureAllCountriesPingAsync(force).ConfigureAwait(false);
                    SafeUi(() =>
                    {
                        _pings = res;
                        _scanningPings = false;
                        _countryList.ScanningPings = false;
                        RefreshPingButton();
                        RebuildCountryList(false);
                    });
                }
                catch
                {
                    SafeUi(() =>
                    {
                        _scanningPings = false;
                        _countryList.ScanningPings = false;
                        RefreshPingButton();
                    });
                }
            });
        }

        private void TriggerCheckIp()
        {
            if (_checkingIp) return;
            _checkingIp = true;
            _btnCheckIp.Enabled = false;
            _btnCheckIp.Text = I18n.Get(_engine.Settings.Language).BtnCheckingIp;
            Task.Run(async () =>
            {
                var res = await _engine.CheckExitIpAsync().ConfigureAwait(false);
                SafeUi(() =>
                {
                    _checkingIp = false;
                    _btnCheckIp.Enabled = true;
                    _btnCheckIp.Text = I18n.Get(_engine.Settings.Language).BtnCheckIp;
                    _ipResult = res;
                    if (res == null) _lastError = "Could not verify current IP.";
                    RefreshHeroUi();
                });
            });
        }

        // -------------------- DNS Manager --------------------

        private void RefreshAdapters()
        {
            _adapters = WindowsNetwork.GetActiveAdapters();
            string prev = _cmbAdapters.SelectedItem != null ? _cmbAdapters.SelectedItem.ToString() : "";
            _cmbAdapters.Items.Clear();
            foreach (var a in _adapters) _cmbAdapters.Items.Add(a.Name);
            if (_cmbAdapters.Items.Count > 0) _cmbAdapters.SelectedIndex = Math.Max(0, _cmbAdapters.Items.IndexOf(prev));
            UpdateCurrentDnsDisplay();
        }

        private void UpdateCurrentDnsDisplay()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            if (_cmbAdapters.SelectedIndex >= 0 && _cmbAdapters.SelectedIndex < _adapters.Count)
            {
                var a = _adapters[_cmbAdapters.SelectedIndex];
                string dns = (a.DnsServers != null && a.DnsServers.Length > 0) ? string.Join(", ", a.DnsServers) : "Auto (DHCP)";
                _lblCurrentDns.Text = tr.DnsCurrentLabel + "  " + dns;
            }
            else _lblCurrentDns.Text = tr.DnsCurrentLabel + "  --";
        }

        private void RebuildDnsPresetCards()
        {
            _dnsPresetsFlow.Controls.Clear();
            bool isVi = _engine.Settings.Language == "vi";
            int cardW = Math.Max(340, _dnsPresetsFlow.ClientSize.Width - 18);

            foreach (var preset in Catalog.DnsPresets)
            {
                var p = preset;
                bool active = _txtDnsPrimary.Text.Trim() == p.Primary;
                int ms;
                bool hasPing = _dnsPings.TryGetValue(p.Primary, out ms);

                var card = new RoundedCard
                {
                    Size = new Size(cardW, 68),
                    CornerRadius = 12,
                    FillColor = Color.FromArgb(_theme.CardAlpha, active ? ThemeManager.Blend(_theme.CardBg, _theme.Accent, 0.16f) : _theme.InputBg),
                    BorderColor = active ? _theme.Accent : _theme.Border,
                    BorderWidth = active ? 1.8f : 1f,
                    Cursor = Cursors.Hand,
                    Margin = new Padding(0, 0, 0, 8)
                };

                var lblName = new Label
                {
                    Text = p.Name,
                    UseMnemonic = false,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    ForeColor = active ? _theme.Accent : _theme.TextPrimary,
                    Location = new Point(14, 9),
                    AutoSize = true,
                    BackColor = Color.Transparent
                };
                var lblPing = new Label
                {
                    Text = hasPing ? (ms > 0 ? (ms + "ms") : "timeout") : "",
                    UseMnemonic = false,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                    ForeColor = (hasPing && ms > 0 && ms < 80) ? _theme.Green : _theme.Amber,
                    Location = new Point(cardW - 84, 10),
                    Size = new Size(72, 18),
                    TextAlign = ContentAlignment.MiddleRight,
                    BackColor = Color.Transparent
                };
                var lblIp = new Label
                {
                    Text = p.Primary + " / " + p.Secondary,
                    UseMnemonic = false,
                    Font = new Font("Consolas", 8.6f, FontStyle.Bold),
                    ForeColor = _theme.Green,
                    Location = new Point(14, 29),
                    Size = new Size(cardW - 28, 16),
                    BackColor = Color.Transparent
                };
                var lblDesc = new Label
                {
                    Text = isVi ? p.DescVi : p.DescEn,
                    UseMnemonic = false,
                    Font = new Font("Segoe UI", 7.8f),
                    ForeColor = _theme.TextMuted,
                    Location = new Point(14, 47),
                    Size = new Size(cardW - 28, 16),
                    BackColor = Color.Transparent
                };

                EventHandler pick = (s, e) =>
                {
                    _txtDnsPrimary.Text = p.Primary;
                    _txtDnsSecondary.Text = p.Secondary;
                    RebuildDnsPresetCards();
                };
                card.Click += pick; lblName.Click += pick; lblPing.Click += pick; lblIp.Click += pick; lblDesc.Click += pick;
                card.Controls.AddRange(new Control[] { lblName, lblPing, lblIp, lblDesc });
                _dnsPresetsFlow.Controls.Add(card);
            }
        }

        private void OnApplyXrayDns()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            string p1 = _txtDnsPrimary.Text.Trim(), p2 = _txtDnsSecondary.Text.Trim();
            if (!WindowsNetwork.IsValidIpv4(p1) || (!string.IsNullOrEmpty(p2) && !WindowsNetwork.IsValidIpv4(p2)))
            {
                SetDnsFeedback(tr.DnsInvalidIp, false); return;
            }
            _engine.Settings.DnsPrimary = p1;
            _engine.Settings.DnsSecondary = string.IsNullOrEmpty(p2) ? "1.0.0.1" : p2;
            _engine.SaveSettings();
            RefreshDnsBadge();
            SetDnsFeedback(string.Format(tr.DnsXrayAppliedFmt, p1), true);
        }

        private void OnApplyWindowsDns()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            string p1 = _txtDnsPrimary.Text.Trim(), p2 = _txtDnsSecondary.Text.Trim();
            if (!WindowsNetwork.IsValidIpv4(p1) || (!string.IsNullOrEmpty(p2) && !WindowsNetwork.IsValidIpv4(p2)))
            {
                SetDnsFeedback(tr.DnsInvalidIp, false); return;
            }
            string adapter = _cmbAdapters.SelectedItem != null ? _cmbAdapters.SelectedItem.ToString() : "";
            string err;
            if (WindowsNetwork.ApplyAdapterDns(adapter, p1, p2, out err))
            {
                _engine.Settings.DnsPrimary = p1;
                _engine.Settings.DnsSecondary = string.IsNullOrEmpty(p2) ? p1 : p2;
                _engine.SaveSettings();
                RefreshAdapters();
                RefreshDnsBadge();
                SetDnsFeedback(string.Format(tr.DnsWinAppliedFmt, adapter, p1, string.IsNullOrEmpty(p2) ? "-" : p2), true);
            }
            else SetDnsFeedback(err, false);
        }

        private void OnResetWindowsDns()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            string adapter = _cmbAdapters.SelectedItem != null ? _cmbAdapters.SelectedItem.ToString() : "";
            if (string.IsNullOrEmpty(adapter) && _adapters.Count > 0) adapter = _adapters[0].Name;
            string err;
            if (WindowsNetwork.ResetAdapterDnsAuto(adapter, out err))
            {
                RefreshAdapters();
                SetDnsFeedback(tr.DnsWinResetOk, true);
            }
            else SetDnsFeedback(err, false);
        }

        private void OnFlushDns()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            string err;
            if (WindowsNetwork.FlushDnsCache(out err)) SetDnsFeedback(tr.DnsFlushedOk, true);
            else SetDnsFeedback(err, false);
        }

        private void RunDnsSpeedTest()
        {
            _btnTestDnsSpeed.Enabled = false;
            Task.Run(async () =>
            {
                var results = new Dictionary<string, int>();
                var tasks = Catalog.DnsPresets.Select(async p =>
                {
                    int ms = await WindowsNetwork.MeasureDnsLatencyMsAsync(p.Primary, 1500).ConfigureAwait(false);
                    lock (results) { results[p.Primary] = ms; }
                }).ToArray();
                await Task.WhenAll(tasks).ConfigureAwait(false);
                SafeUi(() =>
                {
                    _dnsPings = results;
                    _btnTestDnsSpeed.Enabled = true;
                    RebuildDnsPresetCards();
                });
            });
        }

        private void SetDnsFeedback(string msg, bool ok)
        {
            _lblDnsFeedback.ForeColor = ok ? _theme.Green : _theme.Red;
            _lblDnsFeedback.Text = msg;
        }

        // -------------------- Dialogs (+Config & Settings) --------------------

        private void ShowAddConfigDialog()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            using (var dlg = new Form
            {
                Text = tr.AddConfigTitle, Size = new Size(470, 340),
                FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false, MinimizeBox = false, BackColor = _theme.WindowBg, ForeColor = _theme.TextPrimary
            })
            {
                var cmb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(16, 16), Width = 422, BackColor = _theme.CardBg, ForeColor = _theme.TextPrimary };
                foreach (var c in Catalog.Countries) cmb.Items.Add(c.Code + " — " + I18n.CountryName(_engine.Settings.Language, c.Code));
                cmb.SelectedIndex = Math.Max(0, Array.FindIndex(Catalog.Countries, c => c.Code == _selectedCountry));

                var lbl = new Label { Text = tr.AddConfigHint, UseMnemonic = false, Location = new Point(16, 48), Size = new Size(422, 30), ForeColor = _theme.TextMuted };
                var txt = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Location = new Point(16, 82), Size = new Size(422, 136), BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary, Font = new Font("Consolas", 9f) };
                var lblMsg = new Label { Text = "", UseMnemonic = false, Location = new Point(16, 224), Size = new Size(422, 20), ForeColor = _theme.Red };

                var btnSave = new RoundedButton { Text = tr.BtnSaveConnect, CornerRadius = 10, Location = new Point(268, 252), Size = new Size(170, 36) };
                StylePrimaryButton(btnSave);
                var btnCancel = new RoundedButton { Text = tr.BtnCancel, CornerRadius = 10, Location = new Point(148, 252), Size = new Size(110, 36) };
                StyleSecondaryButton(btnCancel, _theme.TextPrimary);
                btnCancel.Click += (s, e) => dlg.Close();

                btnSave.Click += async (s, e) =>
                {
                    btnSave.Enabled = false;
                    string cc = Catalog.Countries[Math.Max(0, cmb.SelectedIndex)].Code;
                    var res = await _engine.AddCustomInputAsync(txt.Text, cc);
                    btnSave.Enabled = true;
                    if (res.Item1 <= 0) { lblMsg.Text = res.Item2; return; }
                    dlg.Close();
                    TriggerConnect(cc, false);
                };

                dlg.Controls.AddRange(new Control[] { cmb, lbl, txt, lblMsg, btnCancel, btnSave });
                dlg.ShowDialog(this);
            }
        }

        private void ShowSettingsDialog()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            using (var dlg = new Form
            {
                Text = tr.SettingsTitle, Size = new Size(484, 420),
                FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false, MinimizeBox = false, BackColor = _theme.WindowBg, ForeColor = _theme.TextPrimary
            })
            {
                var chkStart = new CheckBox { Text = tr.ChkAutoStart, UseMnemonic = false, Location = new Point(16, 16), Size = new Size(436, 24), Checked = WindowsNetwork.GetAutoStartEnabled(), ForeColor = _theme.TextPrimary };
                chkStart.CheckedChanged += (s, e) =>
                {
                    WindowsNetwork.SetAutoStartEnabled(chkStart.Checked, Application.ExecutablePath);
                    _chkAutoStart.Checked = chkStart.Checked;
                };

                var chkProxy = new CheckBox { Text = tr.ChkAutoProxy, UseMnemonic = false, Location = new Point(16, 46), Size = new Size(436, 24), Checked = _engine.Settings.AutoSystemProxy, ForeColor = _theme.TextPrimary };
                chkProxy.CheckedChanged += (s, e) =>
                {
                    _engine.Settings.AutoSystemProxy = chkProxy.Checked;
                    _engine.SaveSettings();
                    _chkSysProxy.Checked = chkProxy.Checked;
                };

                var chkTray = new CheckBox { Text = tr.ChkMinTray, UseMnemonic = false, Location = new Point(16, 76), Size = new Size(436, 24), Checked = _engine.Settings.MinimizeToTray, ForeColor = _theme.TextPrimary };
                chkTray.CheckedChanged += (s, e) => { _engine.Settings.MinimizeToTray = chkTray.Checked; _engine.SaveSettings(); };

                var btnExp = new RoundedButton { Text = tr.BtnExportJson, CornerRadius = 10, Location = new Point(16, 114), Size = new Size(212, 34) };
                StyleSecondaryButton(btnExp, _theme.Accent);
                var btnImp = new RoundedButton { Text = tr.BtnImportJson, CornerRadius = 10, Location = new Point(238, 114), Size = new Size(212, 34) };
                StyleSecondaryButton(btnImp, _theme.Green);

                var lblSaved = new Label { Text = "Saved custom configs:", UseMnemonic = false, Location = new Point(16, 158), AutoSize = true, ForeColor = _theme.TextMuted };
                var lst = new ListBox { Location = new Point(16, 180), Size = new Size(434, 130), BackColor = _theme.CardBg, ForeColor = _theme.TextPrimary, BorderStyle = BorderStyle.FixedSingle };

                Action reloadSaved = () =>
                {
                    lst.Items.Clear();
                    var nodes = _engine.LoadCustomNodes();
                    lblSaved.Text = "Saved custom configs (" + nodes.Count + ") — double-click to delete:";
                    foreach (var n in nodes) lst.Items.Add(n.Country + " · " + n.Protocol + " · " + n.Host + ":" + n.Port + "|" + n.Id);
                };
                reloadSaved();

                lst.DoubleClick += (s, e) =>
                {
                    if (lst.SelectedItem == null) return;
                    string item = lst.SelectedItem.ToString();
                    int bar = item.LastIndexOf('|');
                    if (bar > 0) { _engine.DeleteCustomNode(item.Substring(bar + 1)); reloadSaved(); }
                };

                var lblMsg = new Label { Text = "", UseMnemonic = false, Location = new Point(16, 316), Size = new Size(434, 20), ForeColor = _theme.Green };
                btnExp.Click += (s, e) => { Clipboard.SetText(_engine.ExportCustomNodesJson()); lblMsg.Text = "Copied JSON to clipboard!"; };
                btnImp.Click += (s, e) =>
                {
                    try { int n = _engine.ImportCustomNodesJson(Clipboard.GetText()); reloadSaved(); lblMsg.Text = "Imported " + n + " config(s)!"; }
                    catch { lblMsg.Text = "Clipboard does not contain valid JSON."; }
                };

                var lblLic = new Label { Text = "MIT License © 2026-2027 HuuTrong-2OO6", UseMnemonic = false, Location = new Point(16, 348), AutoSize = true, ForeColor = _theme.TextMuted };
                var btnClose = new RoundedButton { Text = tr.BtnClose, CornerRadius = 10, Location = new Point(330, 340), Size = new Size(120, 34) };
                StylePrimaryButton(btnClose);
                btnClose.Click += (s, e) => dlg.Close();

                dlg.Controls.AddRange(new Control[] { chkStart, chkProxy, chkTray, btnExp, btnImp, lblSaved, lst, lblMsg, lblLic, btnClose });
                dlg.ShowDialog(this);
            }
        }

        // -------------------- Localization & Refresh --------------------

        private void ApplyLocalization()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            bool isVi = _engine.Settings.Language == "vi";
            _btnTabVpn.Text = "VPN";
            _btnTabDns.Text = "DNS";
            _btnTabTheme.Text = isVi ? "Giao di\u1EC7n" : "Theme";
            _btnAddConfig.Text = tr.BtnAddConfig;
            _btnSettings.Text = tr.BtnSettings;
            _btnSwitchNode.Text = tr.BtnSwitchNode;
            if (!_checkingIp) _btnCheckIp.Text = tr.BtnCheckIp;
            _chkSysProxy.Text = isVi ? "System Proxy to\u00E0n m\u00E1y (Steam, Chrome, Edge)" : "System Proxy (Steam, Chrome, Edge)";
            _chkAutoStart.Text = isVi ? "Kh\u1EDFi \u0111\u1ED9ng AeroGate VPN c\u00F9ng Windows" : "Start AeroGate VPN with Windows";
            _lblCountriesTitle.Text = tr.CountriesTitle;
            if (_searchQuery.Length == 0 && !_txtSearch.Focused)
            {
                _txtSearch.ForeColor = _theme.TextMuted;
                _txtSearch.Text = tr.SearchPlaceholder;
            }
            _countryList.Language = _engine.Settings.Language;
            _countryList.EmptyText = tr.NoSearchMatch;

            _lblDnsTitle.Text = tr.DnsSectionTitle;
            _lblAdapterLabel.Text = tr.DnsAdapterLabel;
            _lblPresetsTitle.Text = tr.DnsPresetsTitle;
            _lblPrimary.Text = tr.DnsPrimaryLabel;
            _lblSecondary.Text = tr.DnsSecondaryLabel;
            _btnApplyWinDns.Text = tr.BtnApplyWinDns;
            _btnApplyXrayDns.Text = tr.BtnApplyXrayDns;
            _btnResetWinDns.Text = isVi ? "\u0110\u1EB7t l\u1EA1i Auto (DHCP)" : "Reset Auto (DHCP)";
            _btnFlushDns.Text = tr.BtnFlushDns;
            _btnTestDnsSpeed.Text = tr.BtnTestDnsPing;

            _lblThemeModeTitle.Text = isVi ? "Ch\u1EBF \u0111\u1ED9 S\u00E1ng / T\u1ED1i" : "Appearance Mode (Light / Dark)";
            _btnModeDark.Text = isVi ? "T\u1ED1i" : "Dark";
            _btnModeLight.Text = isVi ? "S\u00E1ng" : "Light";
            _btnModeAuto.Text = isVi ? "T\u1EF1 \u0111\u1ED9ng" : "Auto";
            _lblWallpaperTitle.Text = isVi ? "\u1EA2nh n\u1EC1n t\u00F9y ch\u1EC9nh" : "Custom Wallpaper Background";
            _btnPickWallpaper.Text = isVi ? "Ch\u1ECDn \u1EA3nh n\u1EC1n..." : "Choose Wallpaper Image...";
            _btnClearWallpaper.Text = isVi ? "X\u00F3a n\u1EC1n" : "Clear";
            _lblTextColorsTitle.Text = isVi ? "M\u00E0u ch\u1EEF (T\u1EF1 \u0111\u1ED9ng WCAG ho\u1EB7c t\u1EF1 ch\u1ECDn)" : "Text Color (Auto WCAG Contrast or Custom)";
            _btnCustomTextColor.Text = isVi ? "M\u00E0u ch\u1EEF kh\u00E1c..." : "Custom Text...";
            _lblPalettesTitle.Text = isVi ? "B\u1EA3ng m\u00E0u nh\u1EA5n & n\u1EC1n card" : "Accent & Surface Palettes";
            _btnCustomAccentColor.Text = isVi ? "M\u00E0u nh\u1EA5n kh\u00E1c..." : "Custom Accent...";
            _lblContrastNote.Text = isVi
                ? "Khi b\u1EA1n ch\u1ECDn b\u1EA5t k\u1EF3 \u1EA3nh n\u1EC1n n\u00E0o, h\u1EC7 th\u1ED1ng t\u1EF1 t\u00EDnh \u0111\u1ED9 t\u01B0\u01A1ng ph\u1EA3n WCAG \u0111\u1EC3 ch\u1ECDn m\u00E0u ch\u1EEF d\u1EC5 nh\u00ECn nh\u1EA5t — ho\u1EB7c b\u1EA1n c\u00F3 th\u1EC3 t\u1EF1 ch\u1EC9nh m\u00E0u ch\u1EEF & m\u00E0u nh\u1EA5n b\u00EAn ph\u1EA3i."
                : "Choosing any wallpaper automatically calculates WCAG high-contrast text colors, or you can pick custom text & accent colors on the right.";

            if (_miTrayShow != null)
            {
                _miTrayShow.Text = tr.TrayShow;
                _miTrayDisc.Text = tr.TrayDisconnect;
                _miTrayResetDns.Text = tr.TrayResetDns;
                _miTrayQuit.Text = tr.TrayQuit;
            }

            RefreshPingButton();
            RefreshDnsBadge();
            RebuildContinentChips();
            RebuildDnsPresetCards();
            RebuildPaletteCards();
            UpdateCurrentDnsDisplay();
        }

        private void RefreshAllUi()
        {
            RefreshHeroUi();
            RefreshDnsBadge();
            RebuildCountryList(false);
            UpdateTrayStatus();
        }

        private void RefreshHeroUi()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            string code = (_engine.IsConnected && _engine.ActiveNode != null) ? _engine.ActiveNode.Country : _selectedCountry;
            string cName = I18n.CountryName(_engine.Settings.Language, code);
            _picHeroFlag.Image = FlagRenderer.GetFlag(code, 42, 28);

            if (_engine.IsConnected && _engine.ActiveNode != null)
            {
                _lblHeroStatus.Text = tr.StatusConnected + " · " + cName + " (" + code + ")";
                _lblHeroStatus.ForeColor = _theme.Green;
                UpdateConnectedSubtitle();
                _heroBtnWrap.Visible = true;
            }
            else if (_engine.IsConnecting)
            {
                _lblHeroStatus.Text = tr.StatusConnecting + " · " + cName + " (" + code + ")";
                _lblHeroStatus.ForeColor = _theme.Amber;
                _lblHeroSub.Text = string.IsNullOrEmpty(_connectingStep) ? tr.RowConnecting : _connectingStep;
                _lblHeroSub.ForeColor = _theme.Amber;
                _heroBtnWrap.Visible = false;
            }
            else
            {
                _lblHeroStatus.Text = tr.StatusReady + " · " + cName + " (" + code + ")";
                _lblHeroStatus.ForeColor = _theme.TextPrimary;
                _lblHeroSub.Text = tr.TapHint;
                _lblHeroSub.ForeColor = _theme.TextMuted;
                _heroBtnWrap.Visible = false;
            }

            if (_ipResult != null && !string.IsNullOrEmpty(_ipResult.Ip))
            {
                string loc = string.IsNullOrEmpty(_ipResult.City) ? _ipResult.Country : (_ipResult.City + ", " + _ipResult.Country);
                _lblIpPill.Text = "IP: " + _ipResult.Ip + " · " + loc + " (" + _ipResult.LatencyMs + "ms)";
                _lblIpPill.Visible = true;
                _lblError.Visible = false;
            }
            else if (!string.IsNullOrEmpty(_lastError))
            {
                _lblError.Text = _lastError;
                _lblError.Visible = true;
                _lblIpPill.Visible = false;
            }
            else
            {
                _lblIpPill.Visible = false;
                _lblError.Visible = false;
            }

            _countryList.ConnectedCountry = (_engine.IsConnected && _engine.ActiveNode != null) ? _engine.ActiveNode.Country : "";
            _countryList.ConnectingCountry = _engine.IsConnecting ? _selectedCountry : "";
            _countryList.Invalidate();
            _powerPanel.Invalidate();
        }

        private void UpdateConnectedSubtitle()
        {
            if (!_engine.IsConnected || _engine.ActiveNode == null) return;
            var n = _engine.ActiveNode;
            int sec = Math.Max(0, (int)(DateTime.UtcNow - _engine.ConnectedSinceUtc).TotalSeconds);
            string dur = (sec >= 3600)
                ? string.Format("{0:D2}:{1:D2}:{2:D2}", sec / 3600, (sec % 3600) / 60, sec % 60)
                : string.Format("{0:D2}:{1:D2}", sec / 60, sec % 60);
            string steam = n.SteamOk ? " · Steam OK" : "";
            string geo = !string.IsNullOrEmpty(n.ExitCountry) ? (" · IP:" + n.ExitCountry) : "";
            _lblHeroSub.Text = n.Protocol + " · " + n.LatencyMs + "ms" + geo + steam + " · " + dur;
            _lblHeroSub.ForeColor = _theme.Green;
        }

        private void RefreshDnsBadge()
        {
            bool isVi = _engine.Settings.Language == "vi";
            _btnDnsQuickPill.Text = "DNS: " + _engine.Settings.DnsPrimary + (isVi ? "  (\u0110\u1ED5i DNS ->)" : "  (Change DNS ->)");
        }

        private void RefreshPingButton()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            _btnPingAll.Enabled = !_scanningPings;
            _btnPingAll.Text = _scanningPings ? tr.BtnPinging : tr.BtnPing;
        }

        private void UpdateTrayStatus()
        {
            if (_tray == null) return;
            bool conn = _engine.IsConnected && _engine.ActiveNode != null;
            _tray.Icon = conn ? CreateStatusIcon(true) : (Icon ?? CreateStatusIcon(false));
            string txt = conn ? ("AeroGate VPN — Connected (" + _engine.ActiveNode.Country + ")") : "AeroGate VPN — Ready";
            _tray.Text = txt.Length > 63 ? txt.Substring(0, 63) : txt;
        }

        private void RebuildContinentChips()
        {
            _continentFlow.Controls.Clear();
            foreach (string code in Catalog.ContinentCodes)
            {
                string c = code;
                int cnt = (c == "ALL") ? Catalog.Countries.Length : Catalog.Countries.Count(x => x.Continent == c);
                bool active = (_selectedContinent == c);
                string txt = (c == "ALL") ? (I18n.ContinentName(_engine.Settings.Language, c) + " (" + cnt + ")") : I18n.ContinentName(_engine.Settings.Language, c);
                int chipW = Math.Max(48, TextRenderer.MeasureText(txt, new Font("Segoe UI", 8f, FontStyle.Bold)).Width + 14);
                var btn = new RoundedButton
                {
                    Text = txt,
                    CornerRadius = 12,
                    Size = new Size(chipW, 25),
                    Font = new Font("Segoe UI", 7.8f, active ? FontStyle.Bold : FontStyle.Regular),
                    Margin = new Padding(0, 0, 5, 0)
                };
                if (active) StylePrimaryButton(btn);
                else StyleSecondaryButton(btn, _theme.TextMuted);
                btn.Click += (s, e) =>
                {
                    _selectedContinent = c;
                    RebuildContinentChips();
                    RebuildCountryList(true);
                };
                _continentFlow.Controls.Add(btn);
            }
        }

        private void RebuildCountryList(bool resetScroll)
        {
            string q = NormalizeSearch(_searchQuery);
            IEnumerable<CountryInfo> src;
            if (!string.IsNullOrEmpty(q))
            {
                src = Catalog.Countries.Where(c =>
                {
                    string loc = I18n.CountryName(_engine.Settings.Language, c.Code);
                    string hay = NormalizeSearch(loc + " " + c.NameEn + " " + c.NameVi + " " + c.Code + " " + c.CityHint);
                    return hay.Contains(q);
                });
            }
            else if (_selectedContinent == "ALL") src = Catalog.Countries;
            else src = Catalog.Countries.Where(c => c.Continent == _selectedContinent);

            _visibleCountries = src
                .OrderBy(c =>
                {
                    CountryPingSummary s;
                    return (_pings.TryGetValue(c.Code, out s) && s.BestPingMs > 0) ? s.BestPingMs : 999999;
                })
                .ThenBy(c => Array.IndexOf(Catalog.Countries, c))
                .ToList();

            _countryList.ConnectedCountry = (_engine.IsConnected && _engine.ActiveNode != null) ? _engine.ActiveNode.Country : "";
            _countryList.ConnectingCountry = _engine.IsConnecting ? _selectedCountry : "";
            _countryList.SetData(_visibleCountries, _pings, resetScroll);
        }

        private void PaintPowerButton(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool connected = _engine.IsConnected;
            bool connecting = _engine.IsConnecting;

            Color stroke = connected ? _theme.Green : (connecting ? _theme.Amber : _theme.Accent);
            Color fill = Color.FromArgb(_theme.IsDark ? 45 : 34, stroke);

            using (var b = new SolidBrush(fill)) g.FillEllipse(b, 8, 8, 92, 92);
            using (var p = new Pen(Color.FromArgb(65, stroke), 3.2f)) g.DrawEllipse(p, 8, 8, 92, 92);

            if (connecting)
            {
                using (var p = new Pen(_theme.Amber, 4f))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawArc(p, 8, 8, 92, 92, _spinnerAngle, 110);
                }
            }
            else
            {
                using (var p = new Pen(stroke, 2.8f)) g.DrawEllipse(p, 8, 8, 92, 92);
            }

            using (var p = new Pen(stroke, 3.8f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                g.DrawLine(p, 54, 34, 54, 52);
                g.DrawArc(p, 37, 39, 34, 34, -50, 280);
            }
        }

        // -------------------- Helpers --------------------

        private void SelectLanguageCombo(string code)
        {
            for (int i = 0; i < _cmbLang.Items.Count; i++)
            {
                var opt = _cmbLang.Items[i] as LangOption;
                if (opt != null && opt.Code.Equals(code, StringComparison.OrdinalIgnoreCase))
                {
                    _cmbLang.SelectedIndex = i;
                    return;
                }
            }
            if (_cmbLang.Items.Count > 0) _cmbLang.SelectedIndex = 0;
        }

        private static string NormalizeSearch(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            string norm = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(norm.Length);
            foreach (char ch in norm)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                {
                    if (ch == '\u0111' || ch == '\u0110') sb.Append('d');
                    else sb.Append(char.ToLowerInvariant(ch));
                }
            }
            return sb.ToString().Trim();
        }

        private static Icon CreateStatusIcon(bool connected)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                Color accent = connected ? Color.FromArgb(34, 197, 94) : Color.FromArgb(56, 189, 248);
                using (var bg = new SolidBrush(Color.FromArgb(13, 25, 48))) g.FillEllipse(bg, 2, 2, 28, 28);
                using (var pen = new Pen(accent, 3f)) g.DrawEllipse(pen, 2, 2, 28, 28);
                using (var pen = new Pen(Color.White, 2.5f))
                {
                    pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, 16, 9, 16, 16);
                    g.DrawArc(pen, 10, 11, 12, 12, -45, 270);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        private void SafeUi(Action action)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { try { BeginInvoke(action); } catch { } }
            else action();
        }
    }
}
