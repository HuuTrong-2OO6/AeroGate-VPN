using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AeroGateDesktop
{
    public sealed class MainForm : Form
    {
        // Theme Palette (matching AeroGate dark design)
        private static readonly Color BgDark = Color.FromArgb(9, 15, 30);
        private static readonly Color BgHeader = Color.FromArgb(13, 21, 40);
        private static readonly Color BgCard = Color.FromArgb(17, 26, 46);
        private static readonly Color BgCardHover = Color.FromArgb(24, 37, 64);
        private static readonly Color BgInput = Color.FromArgb(11, 19, 36);
        private static readonly Color BorderSubtle = Color.FromArgb(30, 41, 59);
        private static readonly Color TextPrimary = Color.FromArgb(241, 245, 249);
        private static readonly Color TextMuted = Color.FromArgb(148, 163, 184);
        private static readonly Color AccentSky = Color.FromArgb(56, 189, 248);
        private static readonly Color AccentGreen = Color.FromArgb(34, 197, 94);
        private static readonly Color AccentAmber = Color.FromArgb(245, 158, 11);
        private static readonly Color AccentRed = Color.FromArgb(248, 113, 113);

        private readonly XrayEngine _engine;
        private readonly bool _startMinimized;
        private bool _forceQuit;

        // State
        private string _selectedCountry = "JP";
        private string _selectedContinent = "ALL";
        private string _searchQuery = "";
        private string _connectingStep = "";
        private string _lastError = "";
        private IpCheckResult _ipResult;
        private bool _scanningPings;
        private bool _checkingIp;
        private int _spinnerAngle;
        private int _hoverRowIndex = -1;
        private Dictionary<string, CountryPingSummary> _pings = new Dictionary<string, CountryPingSummary>();
        private List<CountryInfo> _visibleCountries = new List<CountryInfo>();
        private Dictionary<string, int> _dnsPings = new Dictionary<string, int>();
        private List<AdapterDnsInfo> _adapters = new List<AdapterDnsInfo>();

        // Top Bar & Tabs
        private Label _lblBrandSub;
        private ComboBox _cmbLang;
        private Button _btnAddConfig;
        private Button _btnSettings;
        private Button _btnTabVpn;
        private Button _btnTabDns;
        private Panel _pnlVpn;
        private Panel _pnlDns;

        // VPN Controls
        private Panel _powerPanel;
        private Label _lblHeroStatus;
        private Label _lblHeroSub;
        private Label _lblIpPill;
        private Label _lblError;
        private FlowLayoutPanel _heroActions;
        private Button _btnSwitchNode;
        private Button _btnCheckIp;
        private CheckBox _chkSysProxy;
        private LinkLabel _lnkDnsBadge;
        private Label _lblCountriesTitle;
        private Button _btnPingAll;
        private TextBox _txtSearch;
        private Button _btnClearSearch;
        private FlowLayoutPanel _continentFlow;
        private CountryListBox _lstCountries;

        // DNS Controls
        private Label _lblDnsTitle;
        private Label _lblAdapterLabel;
        private ComboBox _cmbAdapters;
        private Button _btnRefreshAdapters;
        private Label _lblCurrentDns;
        private Label _lblPresetsTitle;
        private FlowLayoutPanel _dnsPresetsFlow;
        private Label _lblPrimary;
        private Label _lblSecondary;
        private TextBox _txtDnsPrimary;
        private TextBox _txtDnsSecondary;
        private Button _btnApplyWinDns;
        private Button _btnApplyXrayDns;
        private Button _btnResetWinDns;
        private Button _btnFlushDns;
        private Button _btnTestDnsSpeed;
        private Label _lblDnsFeedback;

        // Tray & Timers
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

            Text = "AeroGate VPN v1.0 — PC VPN & DNS Manager";
            Size = new Size(612, 804);
            MinimumSize = new Size(580, 700);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgDark;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            DoubleBuffered = true;
            Icon = CreateShieldIcon(false);

            BuildLayout();
            BuildTray();

            _engine.OnConnectionStep += step =>
            {
                SafeUi(() =>
                {
                    _connectingStep = step;
                    RefreshHeroUi();
                });
            };
            _engine.OnTunnelDropped += () =>
            {
                SafeUi(() =>
                {
                    _connectingStep = "";
                    RefreshAllUi();
                });
            };

            _uiTimer = new Timer { Interval = 80 };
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

            ApplyLocalization();
            RefreshAdapters();
            RefreshAllUi();

            Shown += OnFormShown;
            FormClosing += OnFormClosing;
        }

        public void SelectTabForScreenshot(bool dnsTab)
        {
            SwitchTab(dnsTab ? 1 : 0);
        }

        private void OnFormShown(object sender, EventArgs e)
        {
            if (_startMinimized)
            {
                Hide();
            }
            if (!_engine.Settings.TermsAccepted)
            {
                ShowTermsDialog(true);
            }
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
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
            }
        }

        // -------------------- Layout Construction --------------------

        private void BuildLayout()
        {
            // 1. Header Bar
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                BackColor = BgHeader,
                Padding = new Padding(16, 10, 14, 10)
            };

            var lblTitle = new Label
            {
                Text = "AeroGate VPN",
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                ForeColor = TextPrimary,
                AutoSize = true,
                Location = new Point(16, 8)
            };
            _lblBrandSub = new Label
            {
                Text = "Xray-core " + _engine.XrayVersion + " · PC VPN & DNS",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = AccentSky,
                AutoSize = true,
                Location = new Point(17, 35)
            };

            var rightHeader = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = BgHeader
            };

            _cmbLang = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 64,
                BackColor = BgCard,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Margin = new Padding(0, 2, 6, 0)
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

            _btnAddConfig = MakeSmallButton("+ Config", 78, AccentSky);
            _btnAddConfig.Click += (s, e) => ShowAddConfigDialog();

            _btnSettings = MakeSmallButton("Settings", 78, TextPrimary);
            _btnSettings.Click += (s, e) => ShowSettingsDialog();

            rightHeader.Controls.Add(_cmbLang);
            rightHeader.Controls.Add(_btnAddConfig);
            rightHeader.Controls.Add(_btnSettings);
            header.Controls.Add(lblTitle);
            header.Controls.Add(_lblBrandSub);
            header.Controls.Add(rightHeader);

            // 2. Navigation Tabs Bar
            var tabBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = BgDark,
                Padding = new Padding(16, 6, 16, 4)
            };
            var tabGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = BgCard
            };
            tabGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tabGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            _btnTabVpn = new Button
            {
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(2)
            };
            _btnTabVpn.FlatAppearance.BorderSize = 0;
            _btnTabVpn.Click += (s, e) => SwitchTab(0);

            _btnTabDns = new Button
            {
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(2)
            };
            _btnTabDns.FlatAppearance.BorderSize = 0;
            _btnTabDns.Click += (s, e) => SwitchTab(1);

            tabGrid.Controls.Add(_btnTabVpn, 0, 0);
            tabGrid.Controls.Add(_btnTabDns, 1, 0);
            tabBar.Controls.Add(tabGrid);

            // 3. Content Panels
            _pnlVpn = BuildVpnPanel();
            _pnlDns = BuildDnsPanel();
            _pnlDns.Visible = false;

            var host = new Panel { Dock = DockStyle.Fill, BackColor = BgDark };
            host.Controls.Add(_pnlVpn);
            host.Controls.Add(_pnlDns);

            Controls.Add(host);
            Controls.Add(tabBar);
            Controls.Add(header);

            SwitchTab(0);
        }

        private Panel BuildVpnPanel()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BgDark,
                Padding = new Padding(16, 8, 16, 12)
            };

            // Hero Card
            var hero = new Panel
            {
                Dock = DockStyle.Top,
                Height = 228,
                BackColor = BgCard,
                Padding = new Padding(14, 12, 14, 10)
            };
            hero.Paint += (s, e) => DrawBorder(e.Graphics, hero.ClientRectangle, BorderSubtle);

            _powerPanel = new Panel
            {
                Size = new Size(88, 88),
                BackColor = BgCard,
                Cursor = Cursors.Hand
            };
            _powerPanel.Paint += PaintPowerButton;
            _powerPanel.Click += (s, e) => OnPowerClick();
            hero.Resize += (s, e) => CenterControl(_powerPanel, hero, 12);

            _lblHeroStatus = new Label
            {
                Text = "Ready · Japan",
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = TextPrimary,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.None,
                Height = 26
            };
            _lblHeroSub = new Label
            {
                Text = "Click Power or pick any country below to connect",
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = TextMuted,
                TextAlign = ContentAlignment.MiddleCenter,
                Height = 20
            };
            _lblIpPill = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = AccentSky,
                BackColor = BgInput,
                TextAlign = ContentAlignment.MiddleCenter,
                Height = 22,
                Visible = false
            };
            _lblError = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = AccentRed,
                TextAlign = ContentAlignment.MiddleCenter,
                Height = 20,
                Visible = false
            };

            _heroActions = new FlowLayoutPanel
            {
                Height = 32,
                AutoSize = false,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = BgCard,
                Visible = false
            };
            _btnSwitchNode = MakeSmallButton("Switch Node", 118, TextPrimary);
            _btnSwitchNode.Height = 28;
            _btnSwitchNode.Click += (s, e) => TriggerConnect(_selectedCountry, true);

            _btnCheckIp = MakeSmallButton("Check IP", 108, AccentSky);
            _btnCheckIp.Height = 28;
            _btnCheckIp.Click += (s, e) => TriggerCheckIp();

            _heroActions.Controls.Add(_btnSwitchNode);
            _heroActions.Controls.Add(_btnCheckIp);

            hero.Resize += (s, e) =>
            {
                int w = hero.ClientSize.Width - 28;
                CenterControl(_powerPanel, hero, 10);
                _lblHeroStatus.SetBounds(14, 104, w, 24);
                _lblHeroSub.SetBounds(14, 130, w, 20);
                _lblIpPill.SetBounds(28, 154, w - 28, 22);
                _lblError.SetBounds(14, 154, w, 22);
                _heroActions.SetBounds((hero.ClientSize.Width - 236) / 2, 184, 240, 32);
            };
            hero.Controls.AddRange(new Control[] { _powerPanel, _lblHeroStatus, _lblHeroSub, _lblIpPill, _lblError, _heroActions });

            // Quick Proxy & DNS Strip
            var quickStrip = new Panel
            {
                Dock = DockStyle.Top,
                Height = 32,
                BackColor = BgDark,
                Padding = new Padding(0, 6, 0, 2)
            };
            _chkSysProxy = new CheckBox
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                Checked = _engine.Settings.AutoSystemProxy,
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 8.5f),
                Cursor = Cursors.Hand
            };
            _chkSysProxy.CheckedChanged += (s, e) =>
            {
                _engine.Settings.AutoSystemProxy = _chkSysProxy.Checked;
                _engine.SaveSettings();
                if (_engine.IsConnected && _engine.ActiveHttpPort > 0)
                    WindowsNetwork.SetSystemProxy(_chkSysProxy.Checked, _engine.ActiveHttpPort);
            };
            _lnkDnsBadge = new LinkLabel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                LinkColor = AccentSky,
                ActiveLinkColor = Color.White,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 3, 0, 0)
            };
            _lnkDnsBadge.Click += (s, e) => SwitchTab(1);
            quickStrip.Controls.Add(_chkSysProxy);
            quickStrip.Controls.Add(_lnkDnsBadge);

            // Section Header (29 Countries + Ping)
            var secHead = new Panel
            {
                Dock = DockStyle.Top,
                Height = 32,
                BackColor = BgDark,
                Padding = new Padding(0, 4, 0, 2)
            };
            _lblCountriesTitle = new Label
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Padding = new Padding(0, 3, 0, 0)
            };
            _btnPingAll = MakeSmallButton("Ping", 78, AccentSky);
            _btnPingAll.Dock = DockStyle.Right;
            _btnPingAll.Height = 26;
            _btnPingAll.Click += (s, e) => TriggerPingSweep(true);
            secHead.Controls.Add(_lblCountriesTitle);
            secHead.Controls.Add(_btnPingAll);

            // Search Box
            var searchWrap = new Panel
            {
                Dock = DockStyle.Top,
                Height = 34,
                BackColor = BgCard,
                Padding = new Padding(10, 6, 6, 4)
            };
            searchWrap.Paint += (s, e) => DrawBorder(e.Graphics, searchWrap.ClientRectangle, BorderSubtle);
            _txtSearch = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = BgCard,
                ForeColor = TextMuted,
                Font = new Font("Segoe UI", 9.5f)
            };
            _txtSearch.GotFocus += (s, e) =>
            {
                if (_searchQuery.Length == 0)
                {
                    _txtSearch.Text = "";
                    _txtSearch.ForeColor = TextPrimary;
                }
            };
            _txtSearch.LostFocus += (s, e) =>
            {
                if (string.IsNullOrEmpty(_txtSearch.Text))
                {
                    _txtSearch.ForeColor = TextMuted;
                    _txtSearch.Text = I18n.Get(_engine.Settings.Language).SearchPlaceholder;
                }
            };
            _txtSearch.TextChanged += (s, e) =>
            {
                if (!_txtSearch.Focused && _txtSearch.ForeColor == TextMuted) return;
                _searchQuery = _txtSearch.Text;
                _btnClearSearch.Visible = _searchQuery.Length > 0;
                RebuildCountryList();
            };

            _btnClearSearch = new Button
            {
                Text = "X",
                Dock = DockStyle.Right,
                Width = 26,
                FlatStyle = FlatStyle.Flat,
                BackColor = BgCard,
                ForeColor = TextMuted,
                Cursor = Cursors.Hand,
                Visible = false
            };
            _btnClearSearch.FlatAppearance.BorderSize = 0;
            _btnClearSearch.Click += (s, e) =>
            {
                _searchQuery = "";
                _txtSearch.Text = "";
                _txtSearch.Focus();
                _btnClearSearch.Visible = false;
                RebuildCountryList();
            };
            searchWrap.Controls.Add(_txtSearch);
            searchWrap.Controls.Add(_btnClearSearch);

            // Continent Chips
            _continentFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = BgDark,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = false,
                Padding = new Padding(0, 6, 0, 4)
            };

            // Country List (Owner Drawn)
            _lstCountries = new CountryListBox
            {
                Dock = DockStyle.Fill,
                BackColor = BgDark,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 56,
                IntegralHeight = false
            };
            _lstCountries.DrawItem += DrawCountryRow;
            _lstCountries.MouseMove += (s, e) =>
            {
                int idx = _lstCountries.IndexFromPoint(e.Location);
                if (idx != _hoverRowIndex)
                {
                    _hoverRowIndex = idx;
                    _lstCountries.Invalidate();
                }
            };
            _lstCountries.MouseLeave += (s, e) =>
            {
                if (_hoverRowIndex != -1) { _hoverRowIndex = -1; _lstCountries.Invalidate(); }
            };
            _lstCountries.MouseClick += (s, e) =>
            {
                int idx = _lstCountries.IndexFromPoint(e.Location);
                if (idx >= 0 && idx < _visibleCountries.Count)
                {
                    var c = _visibleCountries[idx];
                    if (_engine.IsConnected && _engine.ActiveNode != null && _engine.ActiveNode.Country == c.Code)
                        return;
                    TriggerConnect(c.Code, false);
                }
            };

            var spacer1 = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = BgDark };

            root.Controls.Add(_lstCountries);
            root.Controls.Add(_continentFlow);
            root.Controls.Add(searchWrap);
            root.Controls.Add(secHead);
            root.Controls.Add(quickStrip);
            root.Controls.Add(spacer1);
            root.Controls.Add(hero);
            return root;
        }

        private Panel BuildDnsPanel()
        {
            var root = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BgDark,
                Padding = new Padding(16, 10, 16, 14),
                AutoScroll = true
            };

            var stack = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = BgDark
            };
            root.Resize += (s, e) =>
            {
                int w = Math.Max(420, root.ClientSize.Width - 36);
                foreach (Control c in stack.Controls) c.Width = w;
            };

            _lblDnsTitle = new Label
            {
                Text = "Windows & Xray DNS Manager",
                UseMnemonic = false,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Height = 28,
                Width = 516
            };

            // Card 1: Active Windows Adapter & Live DNS
            var adapterCard = new Panel
            {
                BackColor = BgCard,
                Height = 104,
                Width = 490,
                Padding = new Padding(14, 10, 14, 10),
                Margin = new Padding(0, 4, 0, 10)
            };
            adapterCard.Paint += (s, e) => DrawBorder(e.Graphics, adapterCard.ClientRectangle, BorderSubtle);

            _lblAdapterLabel = new Label
            {
                Text = "Active Network Adapter:",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = TextMuted,
                Location = new Point(14, 10),
                AutoSize = true
            };
            _cmbAdapters = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(14, 32),
                Width = 370,
                BackColor = BgInput,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat
            };
            _cmbAdapters.SelectedIndexChanged += (s, e) => UpdateCurrentDnsDisplay();

            _btnRefreshAdapters = MakeSmallButton("Refresh", 80, AccentSky);
            _btnRefreshAdapters.Location = new Point(394, 30);
            _btnRefreshAdapters.Height = 26;
            _btnRefreshAdapters.Click += (s, e) => RefreshAdapters();

            _lblCurrentDns = new Label
            {
                Text = "Current Windows DNS: ...",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = AccentGreen,
                Location = new Point(14, 68),
                Size = new Size(460, 22)
            };
            adapterCard.Controls.AddRange(new Control[] { _lblAdapterLabel, _cmbAdapters, _btnRefreshAdapters, _lblCurrentDns });

            // Card 2: Quick DNS Presets + Speed Test
            var presetHeader = new Panel { Height = 30, Width = 490, BackColor = BgDark };
            _lblPresetsTitle = new Label
            {
                Text = "Quick DNS Presets (Click to select)",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Dock = DockStyle.Left,
                AutoSize = true,
                Padding = new Padding(0, 4, 0, 0)
            };
            _btnTestDnsSpeed = MakeSmallButton("Test DNS Speed", 122, AccentSky);
            _btnTestDnsSpeed.Dock = DockStyle.Right;
            _btnTestDnsSpeed.Height = 26;
            _btnTestDnsSpeed.Click += (s, e) => RunDnsSpeedTest();
            presetHeader.Controls.Add(_lblPresetsTitle);
            presetHeader.Controls.Add(_btnTestDnsSpeed);

            _dnsPresetsFlow = new FlowLayoutPanel
            {
                Width = 524,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                BackColor = BgDark,
                Margin = new Padding(0, 4, 0, 10)
            };

            // Card 3: Primary & Secondary Inputs + Actions
            var customCard = new Panel
            {
                BackColor = BgCard,
                Height = 226,
                Width = 490,
                Padding = new Padding(14),
                Margin = new Padding(0, 2, 0, 8)
            };
            customCard.Paint += (s, e) => DrawBorder(e.Graphics, customCard.ClientRectangle, BorderSubtle);

            _lblPrimary = new Label { Text = "Primary IPv4 DNS:", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(14, 12), AutoSize = true };
            _txtDnsPrimary = new TextBox
            {
                Text = _engine.Settings.DnsPrimary,
                Location = new Point(14, 34),
                Width = 215,
                BackColor = BgInput,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 10.5f, FontStyle.Bold)
            };

            _lblSecondary = new Label { Text = "Secondary IPv4 DNS:", ForeColor = TextMuted, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), Location = new Point(250, 12), AutoSize = true };
            _txtDnsSecondary = new TextBox
            {
                Text = _engine.Settings.DnsSecondary,
                Location = new Point(250, 34),
                Width = 215,
                BackColor = BgInput,
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 10.5f, FontStyle.Bold)
            };

            _btnApplyWinDns = new Button
            {
                Text = "Apply to Windows Adapter (Admin)",
                Location = new Point(14, 76),
                Size = new Size(451, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = AccentSky,
                ForeColor = Color.FromArgb(6, 19, 31),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnApplyWinDns.FlatAppearance.BorderSize = 0;
            _btnApplyWinDns.Click += (s, e) => OnApplyWindowsDns();

            _btnApplyXrayDns = new Button
            {
                Text = "Apply to VPN Tunnel DNS",
                Location = new Point(14, 120),
                Size = new Size(451, 32),
                FlatStyle = FlatStyle.Flat,
                BackColor = BgInput,
                ForeColor = AccentGreen,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnApplyXrayDns.FlatAppearance.BorderColor = AccentGreen;
            _btnApplyXrayDns.Click += (s, e) => OnApplyXrayDns();

            _btnResetWinDns = MakeSmallButton("Reset Windows DNS (Auto / DHCP)", 275, AccentAmber);
            _btnResetWinDns.Location = new Point(14, 162);
            _btnResetWinDns.Height = 32;
            _btnResetWinDns.Click += (s, e) => OnResetWindowsDns();

            _btnFlushDns = MakeSmallButton("Flush DNS Cache", 168, TextPrimary);
            _btnFlushDns.Location = new Point(297, 162);
            _btnFlushDns.Height = 32;
            _btnFlushDns.Click += (s, e) => OnFlushDns();

            _lblDnsFeedback = new Label
            {
                Text = "",
                Location = new Point(14, 200),
                Size = new Size(455, 20),
                ForeColor = AccentGreen,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };

            customCard.Controls.AddRange(new Control[] {
                _lblPrimary, _txtDnsPrimary, _lblSecondary, _txtDnsSecondary,
                _btnApplyWinDns, _btnApplyXrayDns, _btnResetWinDns, _btnFlushDns, _lblDnsFeedback
            });

            stack.Controls.Add(_lblDnsTitle);
            stack.Controls.Add(adapterCard);
            stack.Controls.Add(presetHeader);
            stack.Controls.Add(_dnsPresetsFlow);
            stack.Controls.Add(customCard);
            root.Controls.Add(stack);
            return root;
        }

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
                Icon = CreateShieldIcon(false),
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

        // -------------------- Actions --------------------

        private void SwitchTab(int tabIndex)
        {
            bool vpn = (tabIndex == 0);
            _pnlVpn.Visible = vpn;
            _pnlDns.Visible = !vpn;

            _btnTabVpn.BackColor = vpn ? AccentSky : BgCard;
            _btnTabVpn.ForeColor = vpn ? Color.FromArgb(6, 19, 31) : TextMuted;

            _btnTabDns.BackColor = !vpn ? AccentSky : BgCard;
            _btnTabDns.ForeColor = !vpn ? Color.FromArgb(6, 19, 31) : TextMuted;

            if (!vpn)
            {
                RefreshAdapters();
                RebuildDnsPresetCards();
            }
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
            Task.Run(async () =>
            {
                try
                {
                    var res = await _engine.MeasureAllCountriesPingAsync(force).ConfigureAwait(false);
                    SafeUi(() =>
                    {
                        _pings = res;
                        _scanningPings = false;
                        RefreshPingButton();
                        RebuildCountryList();
                    });
                }
                catch
                {
                    SafeUi(() =>
                    {
                        _scanningPings = false;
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

        // -------------------- DNS Manager Actions --------------------

        private void RefreshAdapters()
        {
            _adapters = WindowsNetwork.GetActiveAdapters();
            string prevName = _cmbAdapters.SelectedItem != null ? _cmbAdapters.SelectedItem.ToString() : "";
            _cmbAdapters.Items.Clear();
            foreach (var a in _adapters) _cmbAdapters.Items.Add(a.Name);
            if (_cmbAdapters.Items.Count > 0)
            {
                int idx = Math.Max(0, _cmbAdapters.Items.IndexOf(prevName));
                _cmbAdapters.SelectedIndex = idx;
            }
            UpdateCurrentDnsDisplay();
        }

        private void UpdateCurrentDnsDisplay()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            if (_cmbAdapters.SelectedIndex >= 0 && _cmbAdapters.SelectedIndex < _adapters.Count)
            {
                var a = _adapters[_cmbAdapters.SelectedIndex];
                string dns = (a.DnsServers != null && a.DnsServers.Length > 0)
                    ? string.Join(", ", a.DnsServers)
                    : "Auto (DHCP)";
                _lblCurrentDns.Text = tr.DnsCurrentLabel + "  " + dns;
            }
            else
            {
                _lblCurrentDns.Text = tr.DnsCurrentLabel + "  --";
            }
        }

        private void RebuildDnsPresetCards()
        {
            _dnsPresetsFlow.Controls.Clear();
            bool isVi = _engine.Settings.Language == "vi";
            int cardW = Math.Max(246, (_dnsPresetsFlow.Width - 16) / 2);

            foreach (var preset in Catalog.DnsPresets)
            {
                var p = preset;
                bool active = _txtDnsPrimary.Text.Trim() == p.Primary;
                int ms;
                bool hasPing = _dnsPings.TryGetValue(p.Primary, out ms);

                var card = new Panel
                {
                    Size = new Size(cardW, 66),
                    BackColor = active ? Color.FromArgb(16, 42, 68) : BgCard,
                    Cursor = Cursors.Hand,
                    Margin = new Padding(0, 0, 8, 8),
                    Padding = new Padding(10, 8, 10, 6)
                };
                card.Paint += (s, e) => DrawBorder(e.Graphics, card.ClientRectangle, active ? AccentSky : BorderSubtle);

                var lblName = new Label
                {
                    Text = p.Name + (hasPing ? (ms > 0 ? ("  (" + ms + "ms)") : "  (timeout)") : ""),
                    UseMnemonic = false,
                    Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                    ForeColor = active ? AccentSky : TextPrimary,
                    Location = new Point(10, 7),
                    AutoSize = true
                };
                var lblIp = new Label
                {
                    Text = p.Primary + " / " + p.Secondary,
                    UseMnemonic = false,
                    Font = new Font("Consolas", 8.2f, FontStyle.Bold),
                    ForeColor = AccentGreen,
                    Location = new Point(10, 27),
                    Size = new Size(cardW - 18, 16)
                };
                var lblDesc = new Label
                {
                    Text = isVi ? p.DescVi : p.DescEn,
                    UseMnemonic = false,
                    Font = new Font("Segoe UI", 7.6f),
                    ForeColor = TextMuted,
                    Location = new Point(10, 45),
                    Size = new Size(cardW - 18, 16)
                };

                EventHandler pick = (s, e) =>
                {
                    _txtDnsPrimary.Text = p.Primary;
                    _txtDnsSecondary.Text = p.Secondary;
                    RebuildDnsPresetCards();
                };
                card.Click += pick;
                lblName.Click += pick;
                lblIp.Click += pick;
                lblDesc.Click += pick;

                card.Controls.AddRange(new Control[] { lblName, lblIp, lblDesc });
                _dnsPresetsFlow.Controls.Add(card);
            }
        }

        private void OnApplyXrayDns()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            string p1 = _txtDnsPrimary.Text.Trim();
            string p2 = _txtDnsSecondary.Text.Trim();
            if (!WindowsNetwork.IsValidIpv4(p1) || (!string.IsNullOrEmpty(p2) && !WindowsNetwork.IsValidIpv4(p2)))
            {
                SetDnsFeedback(tr.DnsInvalidIp, false);
                return;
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
            string p1 = _txtDnsPrimary.Text.Trim();
            string p2 = _txtDnsSecondary.Text.Trim();
            if (!WindowsNetwork.IsValidIpv4(p1) || (!string.IsNullOrEmpty(p2) && !WindowsNetwork.IsValidIpv4(p2)))
            {
                SetDnsFeedback(tr.DnsInvalidIp, false);
                return;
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
            else
            {
                SetDnsFeedback(err, false);
            }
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
            else
            {
                SetDnsFeedback(err, false);
            }
        }

        private void OnFlushDns()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            string err;
            if (WindowsNetwork.FlushDnsCache(out err))
                SetDnsFeedback(tr.DnsFlushedOk, true);
            else
                SetDnsFeedback(err, false);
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
            _lblDnsFeedback.ForeColor = ok ? AccentGreen : AccentRed;
            _lblDnsFeedback.Text = msg;
        }

        // -------------------- Dialogs (Terms, +Config, Settings) --------------------

        private void ShowTermsDialog(bool mandatory)
        {
            var tr = I18n.Get(_engine.Settings.Language);
            using (var dlg = new Form
            {
                Text = tr.TermsTitle,
                Size = new Size(470, 390),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = BgDark,
                ForeColor = TextPrimary
            })
            {
                var txt = new TextBox
                {
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    Location = new Point(16, 16),
                    Size = new Size(422, 230),
                    BackColor = BgCard,
                    ForeColor = TextPrimary,
                    Font = new Font("Consolas", 8.5f),
                    Text =
                        "MIT License — Copyright (c) 2026-2027 HuuTrong-2OO6 (AeroGate VPN)\r\n\r\n" +
                        "Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files, to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software.\r\n\r\n" +
                        "THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND.\r\n\r\n" +
                        "PRIVACY & FAIR USE:\r\n" +
                        "- AeroGate VPN collects zero telemetry; all settings stay locally on your PC.\r\n" +
                        "- Public community Xray nodes are third-party endpoints; use your own server via + Config for sensitive accounts.\r\n" +
                        "- You are responsible for complying with applicable laws."
                };
                var chk = new CheckBox
                {
                    Text = tr.TermsCheckLabel,
                    Location = new Point(16, 258),
                    Size = new Size(422, 24),
                    ForeColor = TextPrimary,
                    Checked = _engine.Settings.TermsAccepted
                };
                var btnOk = new Button
                {
                    Text = tr.BtnAcceptContinue,
                    Location = new Point(16, 294),
                    Size = new Size(422, 36),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = AccentSky,
                    ForeColor = Color.FromArgb(6, 19, 31),
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Enabled = chk.Checked
                };
                btnOk.FlatAppearance.BorderSize = 0;
                chk.CheckedChanged += (s, e) => btnOk.Enabled = chk.Checked;
                btnOk.Click += (s, e) =>
                {
                    _engine.Settings.TermsAccepted = true;
                    _engine.SaveSettings();
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };
                dlg.FormClosing += (s, e) =>
                {
                    if (mandatory && !_engine.Settings.TermsAccepted && dlg.DialogResult != DialogResult.OK)
                    {
                        _forceQuit = true;
                        Application.Exit();
                    }
                };
                dlg.Controls.AddRange(new Control[] { txt, chk, btnOk });
                dlg.ShowDialog(this);
            }
        }

        private void ShowAddConfigDialog()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            using (var dlg = new Form
            {
                Text = tr.AddConfigTitle,
                Size = new Size(470, 340),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = BgDark,
                ForeColor = TextPrimary
            })
            {
                var cmb = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Location = new Point(16, 16),
                    Width = 422,
                    BackColor = BgCard,
                    ForeColor = TextPrimary
                };
                foreach (var c in Catalog.Countries)
                    cmb.Items.Add(c.Code + " — " + I18n.CountryName(_engine.Settings.Language, c.Code));
                int selIdx = Array.FindIndex(Catalog.Countries, c => c.Code == _selectedCountry);
                cmb.SelectedIndex = Math.Max(0, selIdx);

                var lbl = new Label { Text = tr.AddConfigHint, Location = new Point(16, 48), Size = new Size(422, 30), ForeColor = TextMuted };
                var txt = new TextBox
                {
                    Multiline = true,
                    ScrollBars = ScrollBars.Vertical,
                    Location = new Point(16, 82),
                    Size = new Size(422, 136),
                    BackColor = BgInput,
                    ForeColor = TextPrimary,
                    Font = new Font("Consolas", 9f)
                };
                var lblMsg = new Label { Text = "", Location = new Point(16, 224), Size = new Size(422, 20), ForeColor = AccentRed };
                var btnSave = new Button
                {
                    Text = tr.BtnSaveConnect,
                    Location = new Point(268, 252),
                    Size = new Size(170, 34),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = AccentSky,
                    ForeColor = Color.FromArgb(6, 19, 31),
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
                };
                btnSave.FlatAppearance.BorderSize = 0;
                var btnCancel = MakeSmallButton(tr.BtnCancel, 110, TextPrimary);
                btnCancel.Location = new Point(148, 252);
                btnCancel.Height = 34;
                btnCancel.Click += (s, e) => dlg.Close();

                btnSave.Click += async (s, e) =>
                {
                    btnSave.Enabled = false;
                    string cc = Catalog.Countries[Math.Max(0, cmb.SelectedIndex)].Code;
                    var res = await _engine.AddCustomInputAsync(txt.Text, cc);
                    btnSave.Enabled = true;
                    if (res.Item1 <= 0)
                    {
                        lblMsg.Text = res.Item2;
                        return;
                    }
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
                Text = tr.SettingsTitle,
                Size = new Size(480, 440),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = BgDark,
                ForeColor = TextPrimary
            })
            {
                var chkStart = new CheckBox
                {
                    Text = tr.ChkAutoStart,
                    Location = new Point(16, 16),
                    Size = new Size(430, 24),
                    Checked = WindowsNetwork.GetAutoStartEnabled(),
                    ForeColor = TextPrimary
                };
                chkStart.CheckedChanged += (s, e) => WindowsNetwork.SetAutoStartEnabled(chkStart.Checked, Application.ExecutablePath);

                var chkProxy = new CheckBox
                {
                    Text = tr.ChkAutoProxy,
                    Location = new Point(16, 46),
                    Size = new Size(430, 24),
                    Checked = _engine.Settings.AutoSystemProxy,
                    ForeColor = TextPrimary
                };
                chkProxy.CheckedChanged += (s, e) =>
                {
                    _engine.Settings.AutoSystemProxy = chkProxy.Checked;
                    _engine.SaveSettings();
                    _chkSysProxy.Checked = chkProxy.Checked;
                };

                var chkTray = new CheckBox
                {
                    Text = tr.ChkMinTray,
                    Location = new Point(16, 76),
                    Size = new Size(430, 24),
                    Checked = _engine.Settings.MinimizeToTray,
                    ForeColor = TextPrimary
                };
                chkTray.CheckedChanged += (s, e) =>
                {
                    _engine.Settings.MinimizeToTray = chkTray.Checked;
                    _engine.SaveSettings();
                };

                var btnExp = MakeSmallButton(tr.BtnExportJson, 210, AccentSky);
                btnExp.Location = new Point(16, 114);
                btnExp.Height = 32;

                var btnImp = MakeSmallButton(tr.BtnImportJson, 210, AccentGreen);
                btnImp.Location = new Point(236, 114);
                btnImp.Height = 32;

                var lblSaved = new Label { Text = "Saved custom configs:", Location = new Point(16, 158), AutoSize = true, ForeColor = TextMuted };
                var lst = new ListBox
                {
                    Location = new Point(16, 180),
                    Size = new Size(430, 145),
                    BackColor = BgCard,
                    ForeColor = TextPrimary,
                    BorderStyle = BorderStyle.FixedSingle
                };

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
                    if (bar > 0)
                    {
                        _engine.DeleteCustomNode(item.Substring(bar + 1));
                        reloadSaved();
                    }
                };

                var lblMsg = new Label { Text = "", Location = new Point(16, 330), Size = new Size(430, 20), ForeColor = AccentGreen };

                btnExp.Click += (s, e) =>
                {
                    Clipboard.SetText(_engine.ExportCustomNodesJson());
                    lblMsg.Text = "Copied JSON to clipboard!";
                };
                btnImp.Click += (s, e) =>
                {
                    try
                    {
                        int n = _engine.ImportCustomNodesJson(Clipboard.GetText());
                        reloadSaved();
                        lblMsg.Text = "Imported " + n + " config(s) from clipboard!";
                    }
                    catch { lblMsg.Text = "Clipboard does not contain valid AeroGate JSON."; }
                };

                var btnLic = MakeSmallButton(tr.BtnViewLicense, 200, TextPrimary);
                btnLic.Location = new Point(16, 358);
                btnLic.Height = 32;
                btnLic.Click += (s, e) => ShowTermsDialog(false);

                var btnClose = MakeSmallButton(tr.BtnClose, 120, AccentSky);
                btnClose.Location = new Point(326, 358);
                btnClose.Height = 32;
                btnClose.Click += (s, e) => dlg.Close();

                dlg.Controls.AddRange(new Control[] { chkStart, chkProxy, chkTray, btnExp, btnImp, lblSaved, lst, lblMsg, btnLic, btnClose });
                dlg.ShowDialog(this);
            }
        }

        // -------------------- UI Refresh & Custom Drawing --------------------

        private void ApplyLocalization()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            _btnTabVpn.Text = tr.TabVpn;
            _btnTabDns.Text = tr.TabDns;
            _btnAddConfig.Text = tr.BtnAddConfig;
            _btnSettings.Text = tr.BtnSettings;
            _btnSwitchNode.Text = tr.BtnSwitchNode;
            if (!_checkingIp) _btnCheckIp.Text = tr.BtnCheckIp;
            _chkSysProxy.Text = tr.SysProxyLabel;
            _lblCountriesTitle.Text = tr.CountriesTitle;
            if (_searchQuery.Length == 0 && !_txtSearch.Focused)
            {
                _txtSearch.ForeColor = TextMuted;
                _txtSearch.Text = tr.SearchPlaceholder;
            }

            _lblDnsTitle.Text = tr.DnsSectionTitle;
            _lblAdapterLabel.Text = tr.DnsAdapterLabel;
            _lblPresetsTitle.Text = tr.DnsPresetsTitle;
            _lblPrimary.Text = tr.DnsPrimaryLabel;
            _lblSecondary.Text = tr.DnsSecondaryLabel;
            _btnApplyWinDns.Text = tr.BtnApplyWinDns;
            _btnApplyXrayDns.Text = tr.BtnApplyXrayDns;
            _btnResetWinDns.Text = tr.BtnResetWinDns;
            _btnFlushDns.Text = tr.BtnFlushDns;
            _btnTestDnsSpeed.Text = tr.BtnTestDnsPing;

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
            UpdateCurrentDnsDisplay();
        }

        private void RefreshAllUi()
        {
            RefreshHeroUi();
            RefreshDnsBadge();
            RebuildCountryList();
            UpdateTrayStatus();
        }

        private void RefreshHeroUi()
        {
            var tr = I18n.Get(_engine.Settings.Language);
            string code = (_engine.IsConnected && _engine.ActiveNode != null) ? _engine.ActiveNode.Country : _selectedCountry;
            string cName = I18n.CountryName(_engine.Settings.Language, code);

            if (_engine.IsConnected && _engine.ActiveNode != null)
            {
                _lblHeroStatus.Text = tr.StatusConnected + " · " + cName + " (" + code + ")";
                _lblHeroStatus.ForeColor = AccentGreen;
                UpdateConnectedSubtitle();
                _heroActions.Visible = true;
            }
            else if (_engine.IsConnecting)
            {
                _lblHeroStatus.Text = tr.StatusConnecting + " · " + cName + " (" + code + ")";
                _lblHeroStatus.ForeColor = AccentAmber;
                _lblHeroSub.Text = string.IsNullOrEmpty(_connectingStep) ? tr.RowConnecting : _connectingStep;
                _lblHeroSub.ForeColor = AccentAmber;
                _heroActions.Visible = false;
            }
            else
            {
                _lblHeroStatus.Text = tr.StatusReady + " · " + cName + " (" + code + ")";
                _lblHeroStatus.ForeColor = TextPrimary;
                _lblHeroSub.Text = tr.TapHint;
                _lblHeroSub.ForeColor = TextMuted;
                _heroActions.Visible = false;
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
            _lblHeroSub.ForeColor = AccentGreen;
        }

        private void RefreshDnsBadge()
        {
            _lnkDnsBadge.Text = "DNS: " + _engine.Settings.DnsPrimary;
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
            _tray.Icon = CreateShieldIcon(conn);
            string txt = conn
                ? ("AeroGate VPN — Connected (" + _engine.ActiveNode.Country + ")")
                : "AeroGate VPN — Ready";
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
                var btn = new Button
                {
                    Text = I18n.ContinentName(_engine.Settings.Language, c) + " (" + cnt + ")",
                    UseMnemonic = false,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Height = 25,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = active ? Color.FromArgb(14, 52, 82) : BgCard,
                    ForeColor = active ? AccentSky : TextMuted,
                    Font = new Font("Segoe UI", 7.8f, active ? FontStyle.Bold : FontStyle.Regular),
                    Cursor = Cursors.Hand,
                    Margin = new Padding(0, 0, 4, 0),
                    Padding = new Padding(3, 0, 3, 0)
                };
                btn.FlatAppearance.BorderColor = active ? AccentSky : BorderSubtle;
                btn.Click += (s, e) =>
                {
                    _selectedContinent = c;
                    RebuildContinentChips();
                    RebuildCountryList();
                };
                _continentFlow.Controls.Add(btn);
            }
        }

        private void RebuildCountryList()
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
            else if (_selectedContinent == "ALL")
            {
                src = Catalog.Countries;
            }
            else
            {
                src = Catalog.Countries.Where(c => c.Continent == _selectedContinent);
            }

            _visibleCountries = src
                .OrderBy(c =>
                {
                    CountryPingSummary s;
                    return (_pings.TryGetValue(c.Code, out s) && s.BestPingMs > 0) ? s.BestPingMs : 999999;
                })
                .ThenBy(c => Array.IndexOf(Catalog.Countries, c))
                .ToList();

            _lstCountries.BeginUpdate();
            _lstCountries.Items.Clear();
            if (_visibleCountries.Count == 0)
            {
                _lstCountries.Items.Add(I18n.Get(_engine.Settings.Language).NoSearchMatch);
            }
            else
            {
                foreach (var c in _visibleCountries) _lstCountries.Items.Add(c.Code);
            }
            _lstCountries.EndUpdate();
        }

        private void PaintPowerButton(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BgCard);

            bool connected = _engine.IsConnected;
            bool connecting = _engine.IsConnecting;

            Color fill = connected ? Color.FromArgb(20, 62, 42) : (connecting ? Color.FromArgb(62, 45, 16) : Color.FromArgb(18, 36, 64));
            Color stroke = connected ? AccentGreen : (connecting ? AccentAmber : AccentSky);

            using (var b = new SolidBrush(fill)) g.FillEllipse(b, 6, 6, 76, 76);
            using (var p = new Pen(Color.FromArgb(55, stroke), 3f)) g.DrawEllipse(p, 6, 6, 76, 76);

            if (connecting)
            {
                using (var p = new Pen(AccentAmber, 3.5f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawArc(p, 6, 6, 76, 76, _spinnerAngle, 105);
                }
            }
            else
            {
                using (var p = new Pen(stroke, 2.5f)) g.DrawEllipse(p, 6, 6, 76, 76);
            }

            // Crisp Power Icon
            using (var p = new Pen(stroke, 3.2f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, 44, 28, 44, 43);
                g.DrawArc(p, 30, 31, 28, 28, -50, 280);
            }
        }

        private void DrawCountryRow(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (var bg = new SolidBrush(BgDark)) g.FillRectangle(bg, e.Bounds);

            if (_visibleCountries.Count == 0)
            {
                TextRenderer.DrawText(g, I18n.Get(_engine.Settings.Language).NoSearchMatch, Font, e.Bounds, TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            if (e.Index >= _visibleCountries.Count) return;

            var c = _visibleCountries[e.Index];
            var tr = I18n.Get(_engine.Settings.Language);
            bool isConn = _engine.IsConnected && _engine.ActiveNode != null && _engine.ActiveNode.Country == c.Code;
            bool isTrying = _engine.IsConnecting && _selectedCountry == c.Code;
            bool hovered = (e.Index == _hoverRowIndex);

            Rectangle cardRect = new Rectangle(e.Bounds.X + 2, e.Bounds.Y + 3, e.Bounds.Width - 6, e.Bounds.Height - 6);
            Color cardBg = isConn ? Color.FromArgb(14, 46, 35) : (isTrying ? Color.FromArgb(46, 37, 16) : (hovered ? BgCardHover : BgCard));
            Color border = isConn ? AccentGreen : (isTrying ? AccentAmber : (hovered ? AccentSky : BorderSubtle));

            using (var path = RoundedRect(cardRect, 10))
            using (var b = new SolidBrush(cardBg))
            using (var pen = new Pen(border, isConn || isTrying ? 1.5f : 1f))
            {
                g.FillPath(b, path);
                g.DrawPath(pen, path);
            }

            // 2-Letter Code Badge
            Rectangle badge = new Rectangle(cardRect.X + 12, cardRect.Y + 10, 36, 30);
            using (var path = RoundedRect(badge, 7))
            using (var b = new SolidBrush(isConn ? Color.FromArgb(24, 92, 58) : BgInput))
            {
                g.FillPath(b, path);
            }
            using (var fBadge = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, c.Code, fBadge, badge, isConn ? AccentGreen : AccentSky,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            // Country Name & Meta
            string cName = I18n.CountryName(_engine.Settings.Language, c.Code);
            CountryPingSummary sum;
            _pings.TryGetValue(c.Code, out sum);
            string sub = isConn ? tr.RowConnected
                : (isTrying ? tr.RowConnecting
                : ((sum != null && sum.AliveCount > 0) ? (c.CityHint + " · " + string.Format(tr.NodesReadyFmt, sum.AliveCount)) : c.CityHint));

            using (var fName = new Font("Segoe UI", 10f, FontStyle.Bold))
            using (var fSub = new Font("Segoe UI", 8.2f))
            {
                TextRenderer.DrawText(g, cName, fName, new Rectangle(cardRect.X + 58, cardRect.Y + 6, cardRect.Width - 150, 20), TextPrimary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                TextRenderer.DrawText(g, sub, fSub, new Rectangle(cardRect.X + 58, cardRect.Y + 26, cardRect.Width - 150, 18), isConn ? AccentGreen : TextMuted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }

            // Right-Side Ping / ON Pill
            string pillText = isConn ? "ON" : (isTrying ? "..." : ((sum != null && sum.BestPingMs > 0) ? (sum.BestPingMs + "ms") : (_scanningPings ? "..." : "--")));
            Color pillTextColor = isConn ? AccentGreen : (isTrying ? AccentAmber : (sum != null && sum.BestPingMs > 0 ? (sum.BestPingMs <= 120 ? AccentGreen : (sum.BestPingMs <= 260 ? AccentAmber : AccentRed)) : TextMuted));
            Color pillBg = Color.FromArgb(24, pillTextColor);
            Rectangle pillRect = new Rectangle(cardRect.Right - 72, cardRect.Y + 12, 60, 26);

            using (var path = RoundedRect(pillRect, 12))
            using (var b = new SolidBrush(pillBg))
            {
                g.FillPath(b, path);
            }
            using (var fPill = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, pillText, fPill, pillRect, pillTextColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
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

        private static Button MakeSmallButton(string text, int width, Color fore)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = 28,
                FlatStyle = FlatStyle.Flat,
                BackColor = BgCard,
                ForeColor = fore,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 6, 0)
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            return btn;
        }

        private static void CenterControl(Control child, Control parent, int top)
        {
            child.Location = new Point((parent.ClientSize.Width - child.Width) / 2, top);
        }

        private static void DrawBorder(Graphics g, Rectangle rect, Color color)
        {
            using (var pen = new Pen(color, 1f))
            {
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            }
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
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

        private static Icon CreateShieldIcon(bool connected)
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                Color accent = connected ? AccentGreen : AccentSky;
                using (var bg = new SolidBrush(Color.FromArgb(13, 25, 48))) g.FillEllipse(bg, 2, 2, 28, 28);
                using (var pen = new Pen(accent, 2.8f)) g.DrawEllipse(pen, 2, 2, 28, 28);
                using (var pen = new Pen(accent, 2.6f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLine(pen, 16, 9, 16, 16);
                    g.DrawArc(pen, 10, 11, 12, 12, -45, 270);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        private void SafeUi(Action action)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(action); } catch { }
            }
            else
            {
                action();
            }
        }
    }

    internal sealed class CountryListBox : ListBox
    {
        public CountryListBox()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }
    }
}
