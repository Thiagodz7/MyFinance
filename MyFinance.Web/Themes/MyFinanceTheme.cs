using MudBlazor;

namespace MyFinance.Web.Themes
{
    /// <summary>
    /// Fundação visual do Pejota.io.
    /// Navy transmite confiança, emerald representa dinheiro/resultado positivo
    /// e blue fica como acento de informação e navegação.
    /// </summary>
    public static class MyFinanceTheme
    {
        public static MudTheme DefaultTheme = new MudTheme()
        {
            PaletteLight = new PaletteLight()
            {
                Primary = "#0F172A",
                PrimaryContrastText = "#FFFFFF",
                Secondary = "#059669",
                SecondaryContrastText = "#FFFFFF",
                Tertiary = "#2563EB",
                TertiaryContrastText = "#FFFFFF",

                Background = "#EEF2F7",
                BackgroundGray = "#E2E8F0",
                Surface = "#FFFFFF",

                DrawerBackground = "#0B1220",
                DrawerText = "#E2E8F0",
                DrawerIcon = "#94A3B8",

                AppbarBackground = "#FFFFFF",
                AppbarText = "#0F172A",

                Success = "#059669",
                Error = "#DC2626",
                Warning = "#D97706",
                Info = "#2563EB",

                TextPrimary = "#0F172A",
                TextSecondary = "#64748B",
                TextDisabled = "#94A3B8",

                ActionDefault = "#CBD5E1",
                ActionDisabled = "#CBD5E1",
                ActionDisabledBackground = "#F1F5F9",

                LinesDefault = "#E2E8F0",
                LinesInputs = "#CBD5E1",
                TableLines = "#E2E8F0",
                Divider = "#E2E8F0",
                DividerLight = "#F1F5F9"
            },

            Typography = new Typography()
            {
                Default = new Default()
                {
                    FontFamily = new[] { "Inter", "Helvetica Neue", "Helvetica", "Arial", "sans-serif" },
                    FontSize = ".875rem",
                    FontWeight = 400,
                    LineHeight = 1.5,
                    LetterSpacing = "0"
                },
                H1 = new H1 { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "2.25rem", FontWeight = 800, LineHeight = 1.15, LetterSpacing = "-.02em" },
                H2 = new H2 { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "1.875rem", FontWeight = 800, LineHeight = 1.2, LetterSpacing = "-.02em" },
                H3 = new H3 { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "1.5rem", FontWeight = 700, LineHeight = 1.25, LetterSpacing = "-.015em" },
                H4 = new H4 { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "1.375rem", FontWeight = 700, LineHeight = 1.3, LetterSpacing = "-.01em" },
                H5 = new H5 { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "1.125rem", FontWeight = 700, LineHeight = 1.35, LetterSpacing = "-.01em" },
                H6 = new H6 { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = "1rem", FontWeight = 700, LineHeight = 1.4, LetterSpacing = "-.005em" },
                Subtitle1 = new Subtitle1 { FontFamily = new[] { "Inter", "sans-serif" }, FontWeight = 600, LineHeight = 1.45 },
                Subtitle2 = new Subtitle2 { FontFamily = new[] { "Inter", "sans-serif" }, FontWeight = 600, LineHeight = 1.45 },
                Body1 = new Body1 { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = ".9375rem", LineHeight = 1.55 },
                Body2 = new Body2 { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = ".875rem", LineHeight = 1.5 },
                Button = new Button { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = ".875rem", FontWeight = 600, LineHeight = 1.4, LetterSpacing = "0", TextTransform = "none" },
                Caption = new Caption { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = ".75rem", LineHeight = 1.4 },
                Overline = new Overline { FontFamily = new[] { "Inter", "sans-serif" }, FontSize = ".6875rem", FontWeight = 700, LineHeight = 1.4, LetterSpacing = ".08em" }
            },

            LayoutProperties = new LayoutProperties()
            {
                DefaultBorderRadius = "12px",
                DrawerWidthLeft = "264px",
                DrawerMiniWidthLeft = "72px",
                AppbarHeight = "64px"
            }
        };
    }
}
