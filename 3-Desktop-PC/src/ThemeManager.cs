using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace AeroGateDesktop
{
    public sealed class AccentPaletteInfo
    {
        public string Id;
        public string NameEn;
        public string NameVi;
        public string HintEn;
        public string HintVi;
        public Color AccentDark;
        public Color AccentLight;
        public Color AccentInkDark;
        public Color AccentInkLight;
        public Color SurfaceTintDark;
        public Color SurfaceTintLight;

        public AccentPaletteInfo(
            string id, string nameEn, string nameVi, string hintEn, string hintVi,
            Color accDark, Color accLight, Color inkDark, Color inkLight, Color tintDark, Color tintLight)
        {
            Id = id;
            NameEn = nameEn;
            NameVi = nameVi;
            HintEn = hintEn;
            HintVi = hintVi;
            AccentDark = accDark;
            AccentLight = accLight;
            AccentInkDark = inkDark;
            AccentInkLight = inkLight;
            SurfaceTintDark = tintDark;
            SurfaceTintLight = tintLight;
        }
    }

    public sealed class TextSwatchInfo
    {
        public string Id;
        public string NameEn;
        public string NameVi;
        public Color SwatchColor;

        public TextSwatchInfo(string id, string nameEn, string nameVi, Color color)
        {
            Id = id;
            NameEn = nameEn;
            NameVi = nameVi;
            SwatchColor = color;
        }
    }

    public sealed class ActiveTheme
    {
        public bool IsDark;
        public string PaletteId;
        public Color WindowBg;
        public Color HeaderBg;
        public Color CardBg;
        public Color CardHoverBg;
        public Color InputBg;
        public Color Border;
        public Color TextPrimary;
        public Color TextMuted;
        public Color Accent;
        public Color AccentInk;
        public Color Green;
        public Color Amber;
        public Color Red;
        public int CardAlpha; // < 255 when wallpaper is active
        public double ContrastRatio; // WCAG contrast ratio of TextPrimary vs effective CardBg
    }

    public static class ThemeManager
    {
        public static readonly AccentPaletteInfo[] Palettes = new AccentPaletteInfo[]
        {
            new AccentPaletteInfo(
                "ocean", "Ocean Sky", "Xanh Đại Dương", "Best for dark & cool wallpapers", "Hợp nền tối & tông lạnh",
                Color.FromArgb(56, 189, 248), Color.FromArgb(2, 132, 199),
                Color.FromArgb(6, 19, 31), Color.White,
                Color.FromArgb(14, 24, 44), Color.FromArgb(241, 247, 254)),
            new AccentPaletteInfo(
                "emerald", "Emerald Mint", "Xanh Ngọc Lục", "Crisp on nature & dark scenes", "Nổi bật trên nền thiên nhiên / tối",
                Color.FromArgb(34, 197, 94), Color.FromArgb(5, 150, 105),
                Color.FromArgb(5, 28, 16), Color.White,
                Color.FromArgb(12, 29, 26), Color.FromArgb(240, 253, 247)),
            new AccentPaletteInfo(
                "sunset", "Sunset Amber", "Vàng Hoàng Hôn", "High contrast on night/anime art", "Tương phản cao trên nền đêm / anime",
                Color.FromArgb(251, 191, 36), Color.FromArgb(217, 119, 6),
                Color.FromArgb(28, 18, 4), Color.White,
                Color.FromArgb(28, 22, 14), Color.FromArgb(255, 251, 238)),
            new AccentPaletteInfo(
                "sakura", "Sakura Rose", "Hồng Anh Đào", "Vivid on pastel, snow & light art", "Rực rỡ trên nền sáng / pastel",
                Color.FromArgb(251, 113, 133), Color.FromArgb(225, 29, 72),
                Color.FromArgb(34, 6, 14), Color.White,
                Color.FromArgb(30, 16, 26), Color.FromArgb(255, 243, 246)),
            new AccentPaletteInfo(
                "violet", "Cyber Violet", "Tím Cyberpunk", "Sleek on neon & purple themes", "Hợp nền neon / tím cyberpunk",
                Color.FromArgb(192, 132, 252), Color.FromArgb(124, 58, 237),
                Color.FromArgb(22, 8, 38), Color.White,
                Color.FromArgb(22, 16, 40), Color.FromArgb(247, 243, 255)),
            new AccentPaletteInfo(
                "frost", "High-Contrast Frost", "Tương Phản Cao", "Ultra-clear on colorful wallpapers", "Dễ đọc nhất trên nền nhiều màu",
                Color.FromArgb(226, 232, 240), Color.FromArgb(15, 23, 42),
                Color.FromArgb(15, 23, 42), Color.White,
                Color.FromArgb(16, 20, 30), Color.FromArgb(248, 250, 252))
        };

        public static AccentPaletteInfo GetPalette(string id)
        {
            foreach (var p in Palettes)
                if (p.Id.Equals(id ?? "", StringComparison.OrdinalIgnoreCase)) return p;
            return Palettes[0];
        }

        public static readonly TextSwatchInfo[] TextSwatches = new TextSwatchInfo[]
        {
            new TextSwatchInfo("auto", "Auto (WCAG)", "T\u1EF1 \u0111\u1ED9ng (WCAG)", Color.Empty),
            new TextSwatchInfo("white", "Pure White", "Tr\u1EAFng tinh", Color.FromArgb(255, 255, 255)),
            new TextSwatchInfo("ice", "Cool Ice", "Xanh b\u0103ng", Color.FromArgb(224, 242, 254)),
            new TextSwatchInfo("cream", "Warm Cream", "Kem \u1EA5m", Color.FromArgb(254, 243, 199)),
            new TextSwatchInfo("ink", "Deep Ink", "\u0110en m\u1EF1c", Color.FromArgb(15, 23, 42)),
            new TextSwatchInfo("cyan", "Neon Cyan", "Xanh Cyan", Color.FromArgb(56, 189, 248)),
            new TextSwatchInfo("gold", "Bright Gold", "V\u00E0ng s\u00E1ng", Color.FromArgb(251, 191, 36))
        };

        public static Color ParseHexColor(string hex, Color fallback)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(hex)) return fallback;
                return ColorTranslator.FromHtml(hex.Trim());
            }
            catch { return fallback; }
        }

        public static string ToHexColor(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static double RelativeLuminance(Color c)
        {
            double r = Linearize(c.R / 255.0);
            double g = Linearize(c.G / 255.0);
            double b = Linearize(c.B / 255.0);
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        private static double Linearize(double v)
        {
            return v <= 0.03928 ? (v / 12.92) : Math.Pow((v + 0.055) / 1.055, 2.4);
        }

        public static double WcagContrast(Color a, Color b)
        {
            double l1 = RelativeLuminance(a);
            double l2 = RelativeLuminance(b);
            double hi = Math.Max(l1, l2);
            double lo = Math.Min(l1, l2);
            return (hi + 0.05) / (lo + 0.05);
        }

        public static Color ComputeBestContrastText(Color surfaceBg)
        {
            Color pureWhite = Color.FromArgb(248, 250, 252);
            Color deepInk = Color.FromArgb(11, 18, 32);
            return WcagContrast(pureWhite, surfaceBg) >= WcagContrast(deepInk, surfaceBg) ? pureWhite : deepInk;
        }

        public static Color ComputeMutedText(Color primaryText, Color surfaceBg)
        {
            return Blend(primaryText, surfaceBg, 0.34f);
        }

        public static Color SampleAverageColor(Image img)
        {
            if (img == null) return Color.FromArgb(12, 20, 38);
            try
            {
                using (var small = new Bitmap(24, 24))
                using (var g = Graphics.FromImage(small))
                {
                    g.DrawImage(img, 0, 0, 24, 24);
                    long r = 0, gr = 0, b = 0, n = 0;
                    for (int y = 0; y < 24; y++)
                        for (int x = 0; x < 24; x++)
                        {
                            Color c = small.GetPixel(x, y);
                            r += c.R; gr += c.G; b += c.B; n++;
                        }
                    return Color.FromArgb((int)(r / n), (int)(gr / n), (int)(b / n));
                }
            }
            catch { return Color.FromArgb(12, 20, 38); }
        }

        public static ActiveTheme BuildTheme(bool isDark, string paletteId, bool hasWallpaper, AppSettings settings = null, Image wallpaperImg = null)
        {
            var p = GetPalette(paletteId);
            ActiveTheme t;
            if (isDark)
            {
                t = new ActiveTheme
                {
                    IsDark = true,
                    PaletteId = p.Id,
                    WindowBg = Color.FromArgb(9, 14, 26),
                    HeaderBg = Blend(p.SurfaceTintDark, Color.FromArgb(10, 16, 30), 0.55f),
                    CardBg = p.SurfaceTintDark,
                    CardHoverBg = Lighten(p.SurfaceTintDark, 14),
                    InputBg = Darken(p.SurfaceTintDark, 6),
                    Border = Color.FromArgb(44, 58, 82),
                    TextPrimary = Color.FromArgb(248, 250, 252),
                    TextMuted = Color.FromArgb(164, 178, 200),
                    Accent = p.AccentDark,
                    AccentInk = p.AccentInkDark,
                    Green = Color.FromArgb(34, 197, 94),
                    Amber = Color.FromArgb(245, 158, 11),
                    Red = Color.FromArgb(248, 113, 113),
                    CardAlpha = hasWallpaper ? 202 : 255
                };
            }
            else
            {
                t = new ActiveTheme
                {
                    IsDark = false,
                    PaletteId = p.Id,
                    WindowBg = Color.FromArgb(236, 241, 248),
                    HeaderBg = Color.FromArgb(250, 252, 255),
                    CardBg = p.SurfaceTintLight,
                    CardHoverBg = Darken(p.SurfaceTintLight, 9),
                    InputBg = Color.White,
                    Border = Color.FromArgb(203, 213, 225),
                    TextPrimary = Color.FromArgb(11, 18, 32),
                    TextMuted = Color.FromArgb(75, 91, 115),
                    Accent = p.AccentLight,
                    AccentInk = p.AccentInkLight,
                    Green = Color.FromArgb(22, 163, 74),
                    Amber = Color.FromArgb(217, 119, 6),
                    Red = Color.FromArgb(220, 38, 38),
                    CardAlpha = hasWallpaper ? 214 : 255
                };
            }

            // Compute effective card surface color when blended over the user's wallpaper!
            Color effectiveSurface = t.CardBg;
            if (hasWallpaper && wallpaperImg != null)
            {
                Color wpAvg = SampleAverageColor(wallpaperImg);
                float dim = (settings != null ? Math.Max(15, Math.Min(88, settings.WallpaperDimPercent)) : 52) / 100f;
                Color veil = isDark ? Color.FromArgb(7, 12, 24) : Color.FromArgb(240, 245, 252);
                Color afterVeil = Blend(wpAvg, veil, dim);
                effectiveSurface = Blend(afterVeil, t.CardBg, t.CardAlpha / 255f);
            }

            // Apply Custom Accent color if chosen
            if (settings != null && "custom".Equals(settings.AccentPalette, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(settings.CustomAccentHex))
            {
                t.PaletteId = "custom";
                t.Accent = ParseHexColor(settings.CustomAccentHex, t.Accent);
                t.AccentInk = ComputeBestContrastText(t.Accent);
            }

            // Apply Auto WCAG or User-Selected Text Color!
            string textMode = (settings != null && !string.IsNullOrWhiteSpace(settings.TextColorMode))
                ? settings.TextColorMode.ToLowerInvariant() : "auto";

            if (textMode == "auto")
            {
                t.TextPrimary = ComputeBestContrastText(effectiveSurface);
                t.TextMuted = ComputeMutedText(t.TextPrimary, effectiveSurface);
            }
            else if (textMode == "custom" && settings != null && !string.IsNullOrWhiteSpace(settings.CustomTextHex))
            {
                t.TextPrimary = ParseHexColor(settings.CustomTextHex, t.TextPrimary);
                t.TextMuted = ComputeMutedText(t.TextPrimary, effectiveSurface);
            }
            else
            {
                foreach (var sw in TextSwatches)
                {
                    if (sw.Id == textMode && !sw.SwatchColor.IsEmpty)
                    {
                        t.TextPrimary = sw.SwatchColor;
                        t.TextMuted = ComputeMutedText(t.TextPrimary, effectiveSurface);
                        break;
                    }
                }
            }

            t.ContrastRatio = WcagContrast(t.TextPrimary, effectiveSurface);
            return t;
        }

        // Analyze a wallpaper image to recommend Dark/Light mode and best-matching contrast palette
        public static Tuple<bool, string> AnalyzeWallpaperContrast(Image img)
        {
            if (img == null) return Tuple.Create(true, "ocean");
            try
            {
                using (var small = new Bitmap(24, 24))
                using (var g = Graphics.FromImage(small))
                {
                    g.DrawImage(img, 0, 0, 24, 24);
                    double lumSum = 0;
                    double rSum = 0, gSum = 0, bSum = 0;
                    double satSum = 0;
                    int count = 0;
                    for (int y = 0; y < 24; y++)
                    {
                        for (int x = 0; x < 24; x++)
                        {
                            Color c = small.GetPixel(x, y);
                            double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
                            lumSum += lum;
                            rSum += c.R; gSum += c.G; bSum += c.B;
                            int max = Math.Max(c.R, Math.Max(c.G, c.B));
                            int min = Math.Min(c.R, Math.Min(c.G, c.B));
                            satSum += (max > 0) ? ((double)(max - min) / max) : 0;
                            count++;
                        }
                    }
                    double avgLum = lumSum / count;
                    double avgSat = satSum / count;
                    // Recommend Light UI for very bright wallpapers (> 0.62 luminance), Dark UI otherwise
                    bool recommendDark = avgLum < 0.62;

                    // Pick dominant hue palette for crisp harmony + contrast
                    double ar = rSum / count, ag = gSum / count, ab = bSum / count;
                    string palette = "ocean";
                    if (avgSat < 0.14) palette = "frost";
                    else if (ar > ag + 22 && ar > ab + 22) palette = (ag > ab + 20) ? "sunset" : "sakura";
                    else if (ag > ar + 16 && ag > ab + 10) palette = "emerald";
                    else if (ab > ar + 12 && ar > ag + 12) palette = "violet";
                    else if (ab >= ag) palette = "ocean";
                    else palette = "frost";

                    return Tuple.Create(recommendDark, palette);
                }
            }
            catch
            {
                return Tuple.Create(true, "ocean");
            }
        }

        public static Image LoadWallpaperSafely(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using (var ms = new MemoryStream(bytes))
                using (var tmp = Image.FromStream(ms))
                {
                    return new Bitmap(tmp);
                }
            }
            catch { return null; }
        }

        public static GraphicsPath CreateRoundedPath(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            if (bounds.Width <= 0 || bounds.Height <= 0) return path;
            int r = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2);
            if (r <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            int d = r * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Color Blend(Color a, Color b, float t)
        {
            int r = (int)(a.R + (b.R - a.R) * t);
            int g = (int)(a.G + (b.G - a.G) * t);
            int bl = (int)(a.B + (b.B - a.B) * t);
            return Color.FromArgb(Clamp(r), Clamp(g), Clamp(bl));
        }

        public static Color Lighten(Color c, int delta)
        {
            return Color.FromArgb(c.A, Clamp(c.R + delta), Clamp(c.G + delta), Clamp(c.B + delta));
        }

        public static Color Darken(Color c, int delta)
        {
            return Color.FromArgb(c.A, Clamp(c.R - delta), Clamp(c.G - delta), Clamp(c.B - delta));
        }

        private static int Clamp(int v)
        {
            return v < 0 ? 0 : (v > 255 ? 255 : v);
        }
    }

    // Smooth Rounded Panel (anti-aliased rounded corners, supports translucent fill over wallpaper)
    public sealed class RoundedCard : Panel
    {
        public int CornerRadius = 14;
        public Color FillColor = Color.FromArgb(17, 26, 46);
        public Color BorderColor = Color.FromArgb(38, 52, 74);
        public float BorderWidth = 1f;

        public RoundedCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = ThemeManager.CreateRoundedPath(rect, CornerRadius))
            using (var br = new SolidBrush(FillColor))
            using (var pen = new Pen(BorderColor, BorderWidth))
            {
                g.FillPath(br, path);
                if (BorderWidth > 0) g.DrawPath(pen, path);
            }
        }
    }

    // Smooth Anti-Aliased Pill / Rounded Button (zero harsh WinForms button edges, zero flicker)
    public sealed class RoundedButton : Control
    {
        public int CornerRadius = 10;
        public Color FillColor = Color.FromArgb(20, 32, 56);
        public Color HoverColor = Color.FromArgb(30, 48, 80);
        public Color BorderColor = Color.FromArgb(51, 65, 85);
        public Color TextColor = Color.White;
        public float BorderWidth = 1f;
        private bool _hover;
        private bool _pressed;

        public RoundedButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg = !Enabled ? Color.FromArgb(140, FillColor)
                : (_pressed ? ThemeManager.Darken(FillColor, 14) : (_hover ? HoverColor : FillColor));
            Color fg = Enabled ? TextColor : Color.FromArgb(150, TextColor);

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = ThemeManager.CreateRoundedPath(rect, CornerRadius))
            using (var br = new SolidBrush(bg))
            using (var pen = new Pen(BorderColor, BorderWidth))
            {
                g.FillPath(br, path);
                if (BorderWidth > 0) g.DrawPath(pen, path);
            }

            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    // ZERO-FLICKER Custom-Painted Scrollable Country List (replaces flickering native WinForms ListBox!)
    public sealed class SmoothCountryList : Control
    {
        public int RowHeight = 56;
        private int _scrollOffset;
        private int _hoverIdx = -1;
        private bool _draggingThumb;
        private int _dragStartY;
        private int _dragStartOffset;

        public List<CountryInfo> Items = new List<CountryInfo>();
        public Dictionary<string, CountryPingSummary> Pings = new Dictionary<string, CountryPingSummary>();
        public ActiveTheme Theme = ThemeManager.BuildTheme(true, "ocean", false);
        public string Language = "en";
        public string ConnectedCountry = "";
        public string ConnectingCountry = "";
        public bool ScanningPings = false;
        public string EmptyText = "No matching countries found.";

        public event Action<CountryInfo> CountryClicked;

        public SmoothCountryList()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public void SetData(List<CountryInfo> items, Dictionary<string, CountryPingSummary> pings, bool resetScroll)
        {
            Items = items ?? new List<CountryInfo>();
            Pings = pings ?? new Dictionary<string, CountryPingSummary>();
            if (resetScroll) _scrollOffset = 0;
            ClampScroll();
            _hoverIdx = -1;
            Invalidate();
        }

        private int MaxScroll()
        {
            int contentH = Items.Count * RowHeight;
            return Math.Max(0, contentH - Height + 4);
        }

        private void ClampScroll()
        {
            int max = MaxScroll();
            if (_scrollOffset < 0) _scrollOffset = 0;
            if (_scrollOffset > max) _scrollOffset = max;
        }

        private int RowAtY(int y)
        {
            if (Items.Count == 0) return -1;
            int idx = (y + _scrollOffset) / RowHeight;
            return (idx >= 0 && idx < Items.Count) ? idx : -1;
        }

        private Rectangle RowRect(int idx)
        {
            return new Rectangle(0, idx * RowHeight - _scrollOffset, Width - 12, RowHeight);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int prev = _scrollOffset;
            _scrollOffset -= (e.Delta / 120) * (RowHeight + 12);
            ClampScroll();
            if (_scrollOffset != prev)
            {
                _hoverIdx = RowAtY(e.Y);
                Invalidate();
            }
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_draggingThumb)
            {
                int max = MaxScroll();
                if (max > 0 && Height > 40)
                {
                    int thumbH = Math.Max(28, (int)((double)Height * Height / Math.Max(Height, Items.Count * RowHeight)));
                    int track = Math.Max(1, Height - thumbH);
                    int dy = e.Y - _dragStartY;
                    _scrollOffset = _dragStartOffset + (int)((double)dy / track * max);
                    ClampScroll();
                    Invalidate();
                }
                return;
            }

            int idx = (e.X < Width - 12) ? RowAtY(e.Y) : -1;
            if (idx != _hoverIdx)
            {
                int old = _hoverIdx;
                _hoverIdx = idx;
                // Only invalidate the 2 affected rows — ZERO full-list flicker!
                if (old >= 0) Invalidate(RowRect(old));
                if (_hoverIdx >= 0) Invalidate(RowRect(_hoverIdx));
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoverIdx >= 0)
            {
                int old = _hoverIdx;
                _hoverIdx = -1;
                Invalidate(RowRect(old));
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button != MouseButtons.Left) return;
            if (e.X >= Width - 12 && MaxScroll() > 0)
            {
                _draggingThumb = true;
                _dragStartY = e.Y;
                _dragStartOffset = _scrollOffset;
                Capture = true;
                return;
            }
            int idx = RowAtY(e.Y);
            if (idx >= 0 && idx < Items.Count)
            {
                var cb = CountryClicked;
                if (cb != null) cb(Items[idx]);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_draggingThumb)
            {
                _draggingThumb = false;
                Capture = false;
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            if (Items.Count == 0)
            {
                TextRenderer.DrawText(g, EmptyText, Font, ClientRectangle, Theme.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }

            int first = Math.Max(0, _scrollOffset / RowHeight);
            int last = Math.Min(Items.Count - 1, (_scrollOffset + Height) / RowHeight + 1);
            var tr = I18n.Get(Language);

            for (int i = first; i <= last; i++)
            {
                var c = Items[i];
                int y = i * RowHeight - _scrollOffset;
                var card = new Rectangle(2, y + 3, Width - 16, RowHeight - 6);
                if (!card.IntersectsWith(e.ClipRectangle)) continue;

                bool isConn = c.Code == ConnectedCountry;
                bool isTry = c.Code == ConnectingCountry;
                bool hov = (i == _hoverIdx);

                Color fill = isConn ? Color.FromArgb(Theme.IsDark ? 210 : 235, Theme.IsDark ? Color.FromArgb(14, 52, 38) : Color.FromArgb(220, 252, 231))
                    : (isTry ? Color.FromArgb(Theme.IsDark ? 210 : 235, Theme.IsDark ? Color.FromArgb(54, 42, 16) : Color.FromArgb(254, 243, 199))
                    : (hov ? Color.FromArgb(Theme.CardAlpha, Theme.CardHoverBg) : Color.FromArgb(Theme.CardAlpha, Theme.CardBg)));

                Color border = isConn ? Theme.Green : (isTry ? Theme.Amber : (hov ? Theme.Accent : Theme.Border));

                using (var path = ThemeManager.CreateRoundedPath(card, 11))
                using (var br = new SolidBrush(fill))
                using (var pen = new Pen(border, (isConn || isTry || hov) ? 1.5f : 1f))
                {
                    g.FillPath(br, path);
                    g.DrawPath(pen, path);
                }

                // Full-color National Flag (crisp GDI+ vector bitmap — zero monochrome emoji!)
                var flagBmp = FlagRenderer.GetFlag(c.Code, 38, 26);
                g.DrawImage(flagBmp, card.X + 12, card.Y + 12, 38, 26);

                // Country Name + City/Nodes
                string cName = I18n.CountryName(Language, c.Code);
                CountryPingSummary sum;
                Pings.TryGetValue(c.Code, out sum);
                string sub = isConn ? tr.RowConnected
                    : (isTry ? tr.RowConnecting
                    : ((sum != null && sum.AliveCount > 0) ? (c.CityHint + " · " + string.Format(tr.NodesReadyFmt, sum.AliveCount)) : c.CityHint));

                using (var fName = new Font("Segoe UI", 10f, FontStyle.Bold))
                using (var fSub = new Font("Segoe UI", 8.2f))
                {
                    TextRenderer.DrawText(g, cName, fName, new Rectangle(card.X + 60, card.Y + 6, card.Width - 144, 20),
                        Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    TextRenderer.DrawText(g, sub, fSub, new Rectangle(card.X + 60, card.Y + 26, card.Width - 144, 18),
                        isConn ? Theme.Green : Theme.TextMuted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }

                // Right Ping / ON Pill
                string pillText = isConn ? "ON" : (isTry ? "..." : ((sum != null && sum.BestPingMs > 0) ? (sum.BestPingMs + "ms") : (ScanningPings ? "..." : "--")));
                Color pillFg = isConn ? Theme.Green : (isTry ? Theme.Amber : (sum != null && sum.BestPingMs > 0 ? (sum.BestPingMs <= 120 ? Theme.Green : (sum.BestPingMs <= 260 ? Theme.Amber : Theme.Red)) : Theme.TextMuted));
                var pillRect = new Rectangle(card.Right - 72, card.Y + 11, 60, 28);
                using (var pp = ThemeManager.CreateRoundedPath(pillRect, 13))
                using (var br = new SolidBrush(Color.FromArgb(28, pillFg)))
                    g.FillPath(br, pp);
                using (var fPill = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                    TextRenderer.DrawText(g, pillText, fPill, pillRect, pillFg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            // Slim modern scrollbar thumb
            int max = MaxScroll();
            if (max > 0)
            {
                int totalH = Items.Count * RowHeight;
                int thumbH = Math.Max(28, (int)((double)Height * Height / totalH));
                int thumbY = (int)((double)_scrollOffset / max * (Height - thumbH - 6)) + 3;
                var thumb = new Rectangle(Width - 8, thumbY, 5, thumbH);
                using (var tp = ThemeManager.CreateRoundedPath(thumb, 3))
                using (var br = new SolidBrush(Color.FromArgb(110, Theme.TextMuted)))
                    g.FillPath(br, tp);
            }
        }
    }
}
