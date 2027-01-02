using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace AeroGateDesktop
{
    // Pure GDI+ vector national flag renderer: razor-sharp full-color rounded flags on Windows
    // (avoids Windows monochrome country-code emoji rendering)
    public static class FlagRenderer
    {
        private static readonly ConcurrentDictionary<string, Bitmap> Cache = new ConcurrentDictionary<string, Bitmap>();

        public static Bitmap GetFlag(string countryCode, int width = 38, int height = 26)
        {
            string code = (countryCode ?? "XX").ToUpperInvariant();
            string key = code + "_" + width + "x" + height;
            return Cache.GetOrAdd(key, _ => RenderFlagBitmap(code, width, height));
        }

        private static Bitmap RenderFlagBitmap(string code, int w, int h)
        {
            var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                var rect = new Rectangle(0, 0, w, h);
                using (var clipPath = ThemeManager.CreateRoundedPath(new Rectangle(0, 0, w - 1, h - 1), 5))
                {
                    g.SetClip(clipPath);
                    DrawFlagContent(g, code, w, h);
                    g.ResetClip();
                    using (var pen = new Pen(Color.FromArgb(95, 255, 255, 255), 1f))
                        g.DrawPath(pen, clipPath);
                }
            }
            return bmp;
        }

        private static void DrawFlagContent(Graphics g, string code, float w, float h)
        {
            switch (code)
            {
                // ---- ASIA ----
                case "VN":
                    Fill(g, 0, 0, w, h, 218, 37, 29);
                    DrawStar(g, w * 0.5f, h * 0.5f, h * 0.30f, Color.FromArgb(255, 255, 0));
                    break;
                case "JP":
                    Fill(g, 0, 0, w, h, 255, 255, 255);
                    FillCircle(g, w * 0.5f, h * 0.5f, h * 0.30f, Color.FromArgb(188, 0, 45));
                    break;
                case "SG":
                    HStripes(g, w, h, C(239, 51, 64), C(255, 255, 255));
                    FillCircle(g, w * 0.25f, h * 0.25f, h * 0.17f, Color.White);
                    FillCircle(g, w * 0.30f, h * 0.25f, h * 0.15f, C(239, 51, 64));
                    DrawStar(g, w * 0.34f, h * 0.20f, h * 0.055f, Color.White);
                    DrawStar(g, w * 0.38f, h * 0.27f, h * 0.055f, Color.White);
                    DrawStar(g, w * 0.31f, h * 0.31f, h * 0.055f, Color.White);
                    break;
                case "HK":
                    Fill(g, 0, 0, w, h, 222, 41, 16);
                    for (int i = 0; i < 5; i++)
                    {
                        double ang = i * 72.0 * Math.PI / 180.0 - Math.PI / 2;
                        FillCircle(g, w * 0.5f + (float)Math.Cos(ang) * h * 0.17f, h * 0.5f + (float)Math.Sin(ang) * h * 0.17f, h * 0.10f, Color.White);
                    }
                    FillCircle(g, w * 0.5f, h * 0.5f, h * 0.05f, C(222, 41, 16));
                    break;
                case "KR":
                    Fill(g, 0, 0, w, h, 255, 255, 255);
                    FillCircle(g, w * 0.5f, h * 0.5f, h * 0.24f, C(0, 71, 160));
                    using (var b = new SolidBrush(C(205, 46, 58)))
                        g.FillPie(b, w * 0.5f - h * 0.24f, h * 0.5f - h * 0.24f, h * 0.48f, h * 0.48f, 180, 180);
                    FillCircle(g, w * 0.5f - h * 0.12f, h * 0.5f, h * 0.12f, C(205, 46, 58));
                    FillCircle(g, w * 0.5f + h * 0.12f, h * 0.5f, h * 0.12f, C(0, 71, 160));
                    using (var pen = new Pen(C(20, 20, 20), 1.4f))
                    {
                        g.DrawLine(pen, w * 0.16f, h * 0.28f, w * 0.26f, h * 0.16f);
                        g.DrawLine(pen, w * 0.74f, h * 0.16f, w * 0.84f, h * 0.28f);
                        g.DrawLine(pen, w * 0.16f, h * 0.72f, w * 0.26f, h * 0.84f);
                        g.DrawLine(pen, w * 0.74f, h * 0.84f, w * 0.84f, h * 0.72f);
                    }
                    break;
                case "TW":
                    Fill(g, 0, 0, w, h, 254, 0, 0);
                    Fill(g, 0, 0, w * 0.5f, h * 0.52f, 0, 0, 149);
                    FillCircle(g, w * 0.25f, h * 0.26f, h * 0.14f, Color.White);
                    break;
                case "CN":
                    Fill(g, 0, 0, w, h, 222, 41, 16);
                    DrawStar(g, w * 0.22f, h * 0.30f, h * 0.16f, C(255, 222, 0));
                    DrawStar(g, w * 0.38f, h * 0.16f, h * 0.06f, C(255, 222, 0));
                    DrawStar(g, w * 0.43f, h * 0.28f, h * 0.06f, C(255, 222, 0));
                    DrawStar(g, w * 0.42f, h * 0.42f, h * 0.06f, C(255, 222, 0));
                    DrawStar(g, w * 0.36f, h * 0.52f, h * 0.06f, C(255, 222, 0));
                    break;
                case "IN":
                    HStripes(g, w, h, C(255, 153, 51), C(255, 255, 255), C(19, 136, 8));
                    using (var pen = new Pen(C(0, 0, 128), 1.3f))
                        g.DrawEllipse(pen, w * 0.5f - h * 0.12f, h * 0.5f - h * 0.12f, h * 0.24f, h * 0.24f);
                    break;
                case "TH":
                    Fill(g, 0, 0, w, h, 165, 25, 49);
                    Fill(g, 0, h * 0.17f, w, h * 0.66f, 244, 245, 248);
                    Fill(g, 0, h * 0.33f, w, h * 0.34f, 45, 42, 74);
                    break;
                case "AE":
                    HStripes(g, w, h, C(0, 115, 47), C(255, 255, 255), C(0, 0, 0));
                    Fill(g, 0, 0, w * 0.26f, h, 255, 0, 0);
                    break;
                case "ID":
                    HStripes(g, w, h, C(206, 17, 38), C(255, 255, 255));
                    break;
                case "MY":
                    for (int i = 0; i < 10; i++) Fill(g, 0, i * h / 10f, w, h / 10f + 0.5f, i % 2 == 0 ? C(204, 0, 0) : Color.White);
                    Fill(g, 0, 0, w * 0.5f, h * 0.55f, 1, 0, 102);
                    FillCircle(g, w * 0.21f, h * 0.27f, h * 0.15f, C(255, 204, 0));
                    FillCircle(g, w * 0.25f, h * 0.27f, h * 0.13f, C(1, 0, 102));
                    DrawStar(g, w * 0.34f, h * 0.27f, h * 0.09f, C(255, 204, 0));
                    break;
                case "PH":
                    HStripes(g, w, h, C(0, 56, 168), C(206, 17, 38));
                    FillTriangle(g, 0, 0, w * 0.44f, h * 0.5f, 0, h, Color.White);
                    FillCircle(g, w * 0.16f, h * 0.5f, h * 0.12f, C(252, 209, 22));
                    break;
                case "IL":
                    Fill(g, 0, 0, w, h, 255, 255, 255);
                    Fill(g, 0, h * 0.12f, w, h * 0.14f, 0, 56, 184);
                    Fill(g, 0, h * 0.74f, w, h * 0.14f, 0, 56, 184);
                    using (var pen = new Pen(C(0, 56, 184), 1.3f))
                    {
                        g.DrawPolygon(pen, new[] { new PointF(w * 0.5f, h * 0.31f), new PointF(w * 0.39f, h * 0.61f), new PointF(w * 0.61f, h * 0.61f) });
                        g.DrawPolygon(pen, new[] { new PointF(w * 0.5f, h * 0.69f), new PointF(w * 0.39f, h * 0.39f), new PointF(w * 0.61f, h * 0.39f) });
                    }
                    break;
                case "SA":
                    Fill(g, 0, 0, w, h, 0, 108, 53);
                    Fill(g, w * 0.22f, h * 0.36f, w * 0.56f, h * 0.14f, 255, 255, 255);
                    Fill(g, w * 0.26f, h * 0.60f, w * 0.48f, h * 0.08f, 255, 255, 255);
                    break;
                case "KZ":
                    Fill(g, 0, 0, w, h, 0, 175, 202);
                    Fill(g, w * 0.06f, 0, w * 0.08f, h, 254, 197, 12);
                    FillCircle(g, w * 0.54f, h * 0.46f, h * 0.18f, C(254, 197, 12));
                    break;
                case "KH":
                    Fill(g, 0, 0, w, h, 3, 46, 161);
                    Fill(g, 0, h * 0.25f, w, h * 0.5f, 224, 0, 37);
                    Fill(g, w * 0.34f, h * 0.40f, w * 0.32f, h * 0.24f, 255, 255, 255);
                    break;
                case "BD":
                    Fill(g, 0, 0, w, h, 0, 106, 78);
                    FillCircle(g, w * 0.45f, h * 0.5f, h * 0.27f, C(244, 42, 65));
                    break;
                case "NP":
                    Fill(g, 0, 0, w, h, 235, 240, 248);
                    FillTriangle(g, w * 0.14f, h * 0.08f, w * 0.80f, h * 0.48f, w * 0.14f, h * 0.52f, C(220, 20, 60));
                    FillTriangle(g, w * 0.14f, h * 0.45f, w * 0.84f, h * 0.92f, w * 0.14f, h * 0.92f, C(220, 20, 60));
                    break;
                case "LK":
                    Fill(g, 0, 0, w, h, 255, 190, 41);
                    Fill(g, w * 0.08f, h * 0.10f, w * 0.13f, h * 0.80f, 0, 83, 78);
                    Fill(g, w * 0.21f, h * 0.10f, w * 0.13f, h * 0.80f, 235, 116, 0);
                    Fill(g, w * 0.38f, h * 0.10f, w * 0.54f, h * 0.80f, 141, 21, 58);
                    break;
                case "AM": HStripes(g, w, h, C(217, 0, 18), C(0, 51, 160), C(242, 168, 0)); break;
                case "AZ":
                    HStripes(g, w, h, C(0, 152, 195), C(224, 0, 52), C(0, 174, 101));
                    FillCircle(g, w * 0.5f, h * 0.5f, h * 0.11f, Color.White);
                    break;

                // ---- EUROPE ----
                case "UA": HStripes(g, w, h, C(0, 87, 183), C(255, 215, 0)); break;
                case "DE": HStripes(g, w, h, C(15, 15, 15), C(221, 0, 0), C(255, 206, 0)); break;
                case "GB": DrawUnionJack(g, 0, 0, w, h); break;
                case "NL": HStripes(g, w, h, C(174, 28, 40), C(255, 255, 255), C(33, 70, 139)); break;
                case "FR": VStripes(g, w, h, C(0, 35, 149), C(255, 255, 255), C(237, 41, 57)); break;
                case "CH":
                    Fill(g, 0, 0, w, h, 213, 43, 30);
                    Fill(g, w * 0.42f, h * 0.22f, w * 0.16f, h * 0.56f, 255, 255, 255);
                    Fill(g, w * 0.30f, h * 0.40f, w * 0.40f, h * 0.20f, 255, 255, 255);
                    break;
                case "TR":
                    Fill(g, 0, 0, w, h, 227, 10, 23);
                    FillCircle(g, w * 0.40f, h * 0.5f, h * 0.26f, Color.White);
                    FillCircle(g, w * 0.46f, h * 0.5f, h * 0.21f, C(227, 10, 23));
                    DrawStar(g, w * 0.62f, h * 0.5f, h * 0.13f, Color.White);
                    break;
                case "PL": HStripes(g, w, h, C(255, 255, 255), C(220, 20, 60)); break;
                case "IT": VStripes(g, w, h, C(0, 146, 70), C(255, 255, 255), C(206, 43, 55)); break;
                case "ES":
                    Fill(g, 0, 0, w, h, 170, 21, 27);
                    Fill(g, 0, h * 0.25f, w, h * 0.50f, 241, 191, 0);
                    Fill(g, w * 0.24f, h * 0.36f, w * 0.12f, h * 0.28f, 170, 21, 27);
                    break;
                case "SE": NordicCross(g, w, h, C(0, 106, 167), C(254, 204, 2), Color.Empty); break;
                case "NO": NordicCross(g, w, h, C(186, 12, 47), C(0, 32, 91), Color.White); break;
                case "FI": NordicCross(g, w, h, C(255, 255, 255), C(0, 53, 128), Color.Empty); break;
                case "DK": NordicCross(g, w, h, C(200, 16, 46), C(255, 255, 255), Color.Empty); break;
                case "IS": NordicCross(g, w, h, C(2, 82, 156), C(220, 30, 53), Color.White); break;
                case "AT": HStripes(g, w, h, C(237, 41, 57), C(255, 255, 255), C(237, 41, 57)); break;
                case "BE": VStripes(g, w, h, C(18, 18, 18), C(253, 218, 36), C(239, 51, 64)); break;
                case "CZ":
                    HStripes(g, w, h, C(255, 255, 255), C(215, 20, 26));
                    FillTriangle(g, 0, 0, w * 0.46f, h * 0.5f, 0, h, C(17, 69, 126));
                    break;
                case "IE": VStripes(g, w, h, C(22, 155, 98), C(255, 255, 255), C(255, 136, 62)); break;
                case "PT":
                    Fill(g, 0, 0, w * 0.40f, h, 0, 102, 0);
                    Fill(g, w * 0.40f, 0, w * 0.60f, h, 255, 0, 0);
                    FillCircle(g, w * 0.40f, h * 0.5f, h * 0.18f, C(255, 204, 0));
                    break;
                case "RO": VStripes(g, w, h, C(0, 43, 127), C(252, 209, 22), C(206, 17, 38)); break;
                case "MD":
                    VStripes(g, w, h, C(0, 70, 174), C(255, 210, 0), C(204, 9, 47));
                    Fill(g, w * 0.44f, h * 0.36f, w * 0.12f, h * 0.28f, 150, 90, 30);
                    break;
                case "HU": HStripes(g, w, h, C(205, 42, 62), C(255, 255, 255), C(67, 111, 77)); break;
                case "BG": HStripes(g, w, h, C(255, 255, 255), C(0, 150, 110), C(214, 38, 18)); break;
                case "GR":
                    for (int i = 0; i < 9; i++) Fill(g, 0, i * h / 9f, w, h / 9f + 0.5f, i % 2 == 0 ? C(13, 94, 175) : Color.White);
                    Fill(g, 0, 0, w * 0.42f, h * 0.55f, 13, 94, 175);
                    Fill(g, w * 0.16f, 0, w * 0.10f, h * 0.55f, 255, 255, 255);
                    Fill(g, 0, h * 0.22f, w * 0.42f, h * 0.11f, 255, 255, 255);
                    break;
                case "LT": HStripes(g, w, h, C(253, 185, 19), C(0, 106, 68), C(193, 39, 45)); break;
                case "LV":
                    Fill(g, 0, 0, w, h, 158, 48, 57);
                    Fill(g, 0, h * 0.40f, w, h * 0.20f, 255, 255, 255);
                    break;
                case "EE": HStripes(g, w, h, C(0, 114, 206), C(15, 15, 15), C(255, 255, 255)); break;
                case "RS": HStripes(g, w, h, C(198, 54, 60), C(12, 64, 118), C(255, 255, 255)); break;
                case "HR":
                    HStripes(g, w, h, C(255, 0, 0), C(255, 255, 255), C(23, 23, 150));
                    Fill(g, w * 0.43f, h * 0.34f, w * 0.14f, h * 0.32f, 255, 0, 0);
                    break;
                case "SK":
                    HStripes(g, w, h, C(255, 255, 255), C(11, 78, 162), C(238, 28, 37));
                    Fill(g, w * 0.22f, h * 0.30f, w * 0.16f, h * 0.38f, 238, 28, 37);
                    break;
                case "SI":
                    HStripes(g, w, h, C(255, 255, 255), C(0, 92, 230), C(237, 28, 36));
                    Fill(g, w * 0.20f, h * 0.22f, w * 0.14f, h * 0.24f, 0, 92, 230);
                    break;
                case "LU": HStripes(g, w, h, C(239, 51, 64), C(255, 255, 255), C(0, 163, 224)); break;
                case "AL":
                    Fill(g, 0, 0, w, h, 228, 30, 32);
                    FillCircle(g, w * 0.5f, h * 0.5f, h * 0.22f, C(20, 20, 20));
                    break;
                case "CY":
                    Fill(g, 0, 0, w, h, 255, 255, 255);
                    FillCircle(g, w * 0.5f, h * 0.48f, h * 0.18f, C(213, 120, 0));
                    break;
                case "RU": HStripes(g, w, h, C(255, 255, 255), C(0, 57, 166), C(213, 43, 30)); break;
                case "BY":
                    Fill(g, 0, 0, w, h * 0.67f, 210, 39, 48);
                    Fill(g, 0, h * 0.67f, w, h * 0.33f, 0, 151, 57);
                    Fill(g, 0, 0, w * 0.14f, h, 255, 255, 255);
                    break;

                // ---- AMERICAS ----
                case "US":
                    for (int i = 0; i < 13; i++) Fill(g, 0, i * h / 13f, w, h / 13f + 0.5f, i % 2 == 0 ? C(178, 34, 52) : Color.White);
                    Fill(g, 0, 0, w * 0.45f, h * 0.54f, 60, 59, 110);
                    for (int r = 0; r < 3; r++)
                        for (int c = 0; c < 4; c++)
                            FillCircle(g, w * (0.07f + c * 0.10f), h * (0.11f + r * 0.16f), 1.1f, Color.White);
                    break;
                case "CA":
                    Fill(g, 0, 0, w * 0.25f, h, 216, 6, 33);
                    Fill(g, w * 0.25f, 0, w * 0.50f, h, 255, 255, 255);
                    Fill(g, w * 0.75f, 0, w * 0.25f, h, 216, 6, 33);
                    DrawStar(g, w * 0.5f, h * 0.5f, h * 0.24f, C(216, 6, 33));
                    break;
                case "MX":
                    VStripes(g, w, h, C(0, 104, 71), C(255, 255, 255), C(206, 17, 38));
                    FillCircle(g, w * 0.5f, h * 0.5f, h * 0.13f, C(139, 90, 43));
                    break;
                case "BR":
                    Fill(g, 0, 0, w, h, 0, 156, 59);
                    using (var b = new SolidBrush(C(255, 223, 0)))
                        g.FillPolygon(b, new[] { new PointF(w * 0.5f, h * 0.12f), new PointF(w * 0.88f, h * 0.5f), new PointF(w * 0.5f, h * 0.88f), new PointF(w * 0.12f, h * 0.5f) });
                    FillCircle(g, w * 0.5f, h * 0.5f, h * 0.20f, C(0, 39, 118));
                    break;
                case "AR":
                    HStripes(g, w, h, C(116, 172, 223), C(255, 255, 255), C(116, 172, 223));
                    FillCircle(g, w * 0.5f, h * 0.5f, h * 0.12f, C(246, 180, 14));
                    break;
                case "CO":
                    Fill(g, 0, 0, w, h * 0.50f, 252, 209, 22);
                    Fill(g, 0, h * 0.50f, w, h * 0.25f, 0, 56, 147);
                    Fill(g, 0, h * 0.75f, w, h * 0.25f, 206, 17, 38);
                    break;
                case "CL":
                    HStripes(g, w, h, C(255, 255, 255), C(213, 43, 30));
                    Fill(g, 0, 0, w * 0.36f, h * 0.5f, 0, 57, 166);
                    DrawStar(g, w * 0.18f, h * 0.25f, h * 0.14f, Color.White);
                    break;
                case "PE": VStripes(g, w, h, C(217, 16, 35), C(255, 255, 255), C(217, 16, 35)); break;

                // ---- AFRICA ----
                case "ZA":
                    HStripes(g, w, h, C(224, 60, 49), C(0, 20, 137));
                    using (var penW = new Pen(Color.White, h * 0.24f))
                    using (var penG = new Pen(C(0, 119, 73), h * 0.16f))
                    {
                        g.DrawLine(penW, 0, 0, w * 0.45f, h * 0.5f);
                        g.DrawLine(penW, 0, h, w * 0.45f, h * 0.5f);
                        g.DrawLine(penW, w * 0.45f, h * 0.5f, w, h * 0.5f);
                        g.DrawLine(penG, 0, 0, w * 0.45f, h * 0.5f);
                        g.DrawLine(penG, 0, h, w * 0.45f, h * 0.5f);
                        g.DrawLine(penG, w * 0.45f, h * 0.5f, w, h * 0.5f);
                    }
                    FillTriangle(g, 0, h * 0.14f, w * 0.30f, h * 0.5f, 0, h * 0.86f, C(255, 184, 28));
                    FillTriangle(g, 0, h * 0.22f, w * 0.23f, h * 0.5f, 0, h * 0.78f, C(15, 15, 15));
                    break;
                case "EG":
                    HStripes(g, w, h, C(206, 17, 38), C(255, 255, 255), C(15, 15, 15));
                    FillCircle(g, w * 0.5f, h * 0.5f, h * 0.11f, C(192, 147, 0));
                    break;
                case "NG": VStripes(g, w, h, C(0, 135, 81), C(255, 255, 255), C(0, 135, 81)); break;

                // ---- OCEANIA ----
                case "AU":
                    Fill(g, 0, 0, w, h, 0, 0, 139);
                    DrawUnionJack(g, 0, 0, w * 0.5f, h * 0.52f);
                    DrawStar(g, w * 0.25f, h * 0.76f, h * 0.11f, Color.White);
                    DrawStar(g, w * 0.74f, h * 0.24f, h * 0.08f, Color.White);
                    DrawStar(g, w * 0.84f, h * 0.44f, h * 0.08f, Color.White);
                    DrawStar(g, w * 0.66f, h * 0.48f, h * 0.08f, Color.White);
                    DrawStar(g, w * 0.75f, h * 0.74f, h * 0.08f, Color.White);
                    break;
                case "NZ":
                    Fill(g, 0, 0, w, h, 0, 36, 125);
                    DrawUnionJack(g, 0, 0, w * 0.5f, h * 0.52f);
                    DrawStar(g, w * 0.74f, h * 0.24f, h * 0.08f, C(204, 20, 43));
                    DrawStar(g, w * 0.85f, h * 0.44f, h * 0.08f, C(204, 20, 43));
                    DrawStar(g, w * 0.66f, h * 0.48f, h * 0.08f, C(204, 20, 43));
                    DrawStar(g, w * 0.75f, h * 0.76f, h * 0.09f, C(204, 20, 43));
                    break;

                default:
                    Fill(g, 0, 0, w, h, 30, 58, 100);
                    break;
            }
        }

        private static void DrawUnionJack(Graphics g, float x, float y, float w, float h)
        {
            Fill(g, x, y, w, h, 1, 33, 105);
            using (var pw = new Pen(Color.White, Math.Max(2f, h * 0.16f)))
            using (var pr = new Pen(C(200, 16, 46), Math.Max(1.1f, h * 0.08f)))
            {
                g.DrawLine(pw, x, y, x + w, y + h);
                g.DrawLine(pw, x + w, y, x, y + h);
                g.DrawLine(pr, x, y, x + w, y + h);
                g.DrawLine(pr, x + w, y, x, y + h);
            }
            Fill(g, x + w * 0.39f, y, w * 0.22f, h, 255, 255, 255);
            Fill(g, x, y + h * 0.36f, w, h * 0.28f, 255, 255, 255);
            Fill(g, x + w * 0.43f, y, w * 0.14f, h, 200, 16, 46);
            Fill(g, x, y + h * 0.41f, w, h * 0.18f, 200, 16, 46);
        }

        private static void NordicCross(Graphics g, float w, float h, Color bg, Color cross, Color rim)
        {
            Fill(g, 0, 0, w, h, bg);
            if (!rim.IsEmpty)
            {
                Fill(g, w * 0.26f, 0, w * 0.22f, h, rim);
                Fill(g, 0, h * 0.35f, w, h * 0.30f, rim);
            }
            Fill(g, w * 0.30f, 0, w * 0.14f, h, cross);
            Fill(g, 0, h * 0.41f, w, h * 0.18f, cross);
        }

        private static void HStripes(Graphics g, float w, float h, params Color[] colors)
        {
            float sh = h / colors.Length;
            for (int i = 0; i < colors.Length; i++) Fill(g, 0, i * sh, w, sh + 0.6f, colors[i]);
        }

        private static void VStripes(Graphics g, float w, float h, params Color[] colors)
        {
            float sw = w / colors.Length;
            for (int i = 0; i < colors.Length; i++) Fill(g, i * sw, 0, sw + 0.6f, h, colors[i]);
        }

        private static void Fill(Graphics g, float x, float y, float w, float h, int r, int gr, int b)
        {
            using (var br = new SolidBrush(Color.FromArgb(r, gr, b))) g.FillRectangle(br, x, y, w, h);
        }

        private static void Fill(Graphics g, float x, float y, float w, float h, Color c)
        {
            using (var br = new SolidBrush(c)) g.FillRectangle(br, x, y, w, h);
        }

        private static void FillCircle(Graphics g, float cx, float cy, float r, Color c)
        {
            using (var br = new SolidBrush(c)) g.FillEllipse(br, cx - r, cy - r, r * 2, r * 2);
        }

        private static void FillTriangle(Graphics g, float x1, float y1, float x2, float y2, float x3, float y3, Color c)
        {
            using (var br = new SolidBrush(c))
                g.FillPolygon(br, new[] { new PointF(x1, y1), new PointF(x2, y2), new PointF(x3, y3) });
        }

        private static void DrawStar(Graphics g, float cx, float cy, float rOuter, Color c)
        {
            float rInner = rOuter * 0.40f;
            var pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double ang = (i * 36.0 - 90.0) * Math.PI / 180.0;
                float r = (i % 2 == 0) ? rOuter : rInner;
                pts[i] = new PointF(cx + (float)(Math.Cos(ang) * r), cy + (float)(Math.Sin(ang) * r));
            }
            using (var br = new SolidBrush(c)) g.FillPolygon(br, pts);
        }

        private static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
    }
}
