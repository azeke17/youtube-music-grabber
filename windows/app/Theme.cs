using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;

namespace YouTubeMusicGrabber;

/// <summary>
/// Le thème « néon » de l'appli : une nuit violette, un dégradé rose et bleu,
/// façon coucher de soleil rétro des années 80. Toutes les couleurs sont ici,
/// pour pouvoir changer le style de toute l'appli en un seul endroit.
/// </summary>
public static class Theme
{
    public static readonly Color Fond = Color.FromArgb(18, 10, 31);        // nuit violette
    public static readonly Color FondCarte = Color.FromArgb(30, 17, 50);   // panneaux un peu plus clairs
    public static readonly Color Ligne = Color.FromArgb(24, 14, 41);       // une ligne sur deux dans la liste
    public static readonly Color Piste = Color.FromArgb(52, 36, 82);       // fond des barres
    public static readonly Color Rose = Color.FromArgb(255, 46, 151);
    public static readonly Color Violet = Color.FromArgb(138, 43, 226);
    public static readonly Color Cyan = Color.FromArgb(0, 212, 255);
    public static readonly Color Texte = Color.FromArgb(245, 240, 255);
    public static readonly Color TexteDoux = Color.FromArgb(185, 168, 217);

    public static Font Police(float taille, FontStyle style = FontStyle.Regular) => new("Segoe UI", taille, style);

    /// <summary>Le logo de l'appli (chat au casque), rangé à l'intérieur du programme.</summary>
    public static readonly Image? Logo = ChargerLogo();

    private static Image? ChargerLogo()
    {
        using var flux = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png");
        if (flux is null) return null;
        using var image = Image.FromStream(flux);
        return new Bitmap(image);
    }

    /// <summary>Un dégradé rose → violet → bleu sur le rectangle donné.</summary>
    public static LinearGradientBrush Degrade(Rectangle zone, int opacite = 255)
    {
        var pinceau = new LinearGradientBrush(zone, Rose, Cyan, LinearGradientMode.Horizontal);
        pinceau.InterpolationColors = new ColorBlend
        {
            Colors = [Color.FromArgb(opacite, Rose), Color.FromArgb(opacite, Violet), Color.FromArgb(opacite, Cyan)],
            Positions = [0f, 0.5f, 1f],
        };
        return pinceau;
    }

    /// <summary>Un rectangle aux coins arrondis.</summary>
    public static GraphicsPath Arrondi(RectangleF zone, float rayon)
    {
        var chemin = new GraphicsPath();
        var d = Math.Min(rayon * 2, Math.Min(zone.Width, zone.Height));
        if (d <= 0) { chemin.AddRectangle(zone); return chemin; }
        chemin.AddArc(zone.X, zone.Y, d, d, 180, 90);
        chemin.AddArc(zone.Right - d, zone.Y, d, d, 270, 90);
        chemin.AddArc(zone.Right - d, zone.Bottom - d, d, d, 0, 90);
        chemin.AddArc(zone.X, zone.Bottom - d, d, d, 90, 90);
        chemin.CloseFigure();
        return chemin;
    }

    /// <summary>Dessine le bandeau du haut : coucher de soleil néon, logo et titre.</summary>
    public static void DessinerBanniere(Graphics g, Rectangle zone, string titre)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        if (zone.Width <= 0 || zone.Height <= 0) return;

        // 1. Le grand dégradé rose → violet → bleu.
        using (var fond = Degrade(zone)) g.FillRectangle(fond, zone);

        // 2. On assombrit vers le bas, comme le ciel à la tombée de la nuit.
        using (var nuit = new LinearGradientBrush(zone, Color.FromArgb(10, Fond), Color.FromArgb(210, Fond),
                   LinearGradientMode.Vertical))
            g.FillRectangle(nuit, zone);

        // 3. Les bandes horizontales typiques des soleils rétro : de plus en plus épaisses vers le bas.
        using (var bande = new SolidBrush(Color.FromArgb(70, Fond)))
        {
            var y = zone.Top + zone.Height / 2;
            for (var i = 0; y < zone.Bottom; i++)
            {
                var epaisseur = 1 + i;
                g.FillRectangle(bande, zone.Left, y, zone.Width, epaisseur);
                y += epaisseur + Math.Max(3, 9 - i);
            }
        }

        // 4. Un trait néon tout en bas.
        using (var trait = Degrade(zone))
            g.FillRectangle(trait, zone.Left, zone.Bottom - 2, zone.Width, 2);

        // 5. Le logo, puis le titre avec un halo rose.
        var x = zone.Left + 16;
        if (Logo is not null)
        {
            var taille = zone.Height - 20;
            g.DrawImage(Logo, x, zone.Top + 10, taille, taille);
            x += taille + 14;
        }
        using var police = new Font("Segoe UI Black", 20, FontStyle.Italic);
        var mesure = g.MeasureString(titre, police);
        var haut = zone.Top + (zone.Height - mesure.Height) / 2;
        using (var halo = new SolidBrush(Color.FromArgb(70, Rose)))
            foreach (var (dx, dy) in new[] { (-2, 0), (2, 0), (0, -2), (0, 2), (2, 2) })
                g.DrawString(titre, police, halo, x + dx, haut + dy);
        using var blanc = new SolidBrush(Texte);
        g.DrawString(titre, police, blanc, x, haut);
    }

    /// <summary>Applique les couleurs du thème à un contrôle et à tout ce qu'il contient.</summary>
    public static void Appliquer(Control racine)
    {
        foreach (Control c in racine.Controls)
        {
            switch (c)
            {
                case NeonBouton or NeonBarre or Toile:
                    break; // ils se dessinent eux-mêmes
                case TextBox texte:
                    texte.BackColor = FondCarte;
                    texte.ForeColor = Texte;
                    texte.BorderStyle = BorderStyle.FixedSingle;
                    texte.Font = Police(11);
                    break;
                case RadioButton or CheckBox:
                    c.ForeColor = Texte;
                    c.Font = Police(10);
                    break;
                case Label etiquette:
                    if (etiquette.ForeColor == SystemColors.ControlText) etiquette.ForeColor = Texte;
                    break;
                case ListView:
                    break; // la liste a son propre dessin dans Lecteur.cs
                default:
                    if (c.BackColor == SystemColors.Control) c.BackColor = Fond;
                    break;
            }
            Appliquer(c);
        }
    }
}
