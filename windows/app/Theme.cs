using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;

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

    /// <summary>La police ronde « Pacifico », façon enseigne néon (rangée dans le programme).</summary>
    // Attention à l'ordre : les champs « static » se remplissent de haut en bas,
    // donc la collection de polices doit être créée avant de charger la police dedans.
    private static readonly PrivateFontCollection polices = new();
    public static readonly FontFamily PoliceNeon = ChargerPoliceNeon();

    private static FontFamily ChargerPoliceNeon()
    {
        try
        {
            using var flux = Assembly.GetExecutingAssembly().GetManifestResourceStream("Pacifico.ttf");
            if (flux is null) return new FontFamily("Segoe UI");
            var octets = new byte[flux.Length];
            flux.ReadExactly(octets);
            // Windows lit la police directement en mémoire : cette mémoire doit rester réservée
            // tant que l'appli tourne, donc on ne la libère jamais.
            var memoire = Marshal.AllocCoTaskMem(octets.Length);
            Marshal.Copy(octets, 0, memoire, octets.Length);
            polices.AddMemoryFont(memoire, octets.Length);
            return polices.Families[0];
        }
        catch
        {
            return new FontFamily("Segoe UI");
        }
    }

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

        // 4. Des silhouettes de palmiers noirs devant le coucher de soleil.
        var bas = zone.Bottom + 4;
        DessinerPalmier(g, zone.Left + zone.Width * 0.52f, bas, zone.Height * 0.87f, 14, 1.0f);
        DessinerPalmier(g, zone.Left + zone.Width * 0.59f, bas, zone.Height * 0.67f, -10, 0.8f);
        DessinerPalmier(g, zone.Left + zone.Width * 0.985f, bas, zone.Height * 0.98f, -12, 1.1f);

        // 5. Un trait néon tout en bas.
        using (var trait = Degrade(zone))
            g.FillRectangle(trait, zone.Left, zone.Bottom - 2, zone.Width, 2);

        // 6. Le logo, puis le titre écrit en néon.
        var x = zone.Left + 16f;
        if (Logo is not null)
        {
            var taille = zone.Height - 20;
            g.DrawImage(Logo, x, zone.Top + 10, taille, taille);
            x += taille + 14;
        }
        DessinerTexteNeon(g, titre, x, zone.Top + zone.Height / 2f, 27);
    }

    /// <summary>
    /// Écrit un texte comme un tube néon : plusieurs contours roses de plus en plus fins et opaques
    /// (le halo), puis le tube lui-même, rose très clair.
    /// </summary>
    public static void DessinerTexteNeon(Graphics g, string texte, float x, float milieuY, float taille)
    {
        using var chemin = new GraphicsPath();
        var format = StringFormat.GenericTypographic;
        chemin.AddString(texte, PoliceNeon, (int)FontStyle.Regular, taille * g.DpiY / 96f, PointF.Empty, format);
        var limites = chemin.GetBounds();
        using (var placement = new Matrix())
        {
            placement.Translate(x - limites.Left, milieuY - limites.Top - limites.Height / 2);
            chemin.Transform(placement);
        }
        foreach (var (largeur, opacite) in new[] { (16f, 18), (11f, 30), (7f, 55), (4f, 110) })
        {
            using var halo = new Pen(Color.FromArgb(opacite, Rose), largeur) { LineJoin = LineJoin.Round };
            g.DrawPath(halo, chemin);
        }
        using (var tube = new SolidBrush(Color.FromArgb(255, 214, 236))) g.FillPath(tube, chemin);
        using (var bord = new Pen(Rose, 1.2f) { LineJoin = LineJoin.Round }) g.DrawPath(bord, chemin);
    }

    /// <summary>Un point d'une courbe de Bézier (une courbe douce définie par 3 points).</summary>
    private static PointF Bezier(PointF a, PointF b, PointF c, float t) => new(
        (1 - t) * (1 - t) * a.X + 2 * (1 - t) * t * b.X + t * t * c.X,
        (1 - t) * (1 - t) * a.Y + 2 * (1 - t) * t * b.Y + t * t * c.Y);

    /// <summary>
    /// Dessine la silhouette noire d'un palmier : un tronc courbé qui s'affine vers le haut,
    /// des palmes qui retombent, et quelques noix de coco.
    /// </summary>
    private static void DessinerPalmier(Graphics g, float pied, float sol, float hauteur, float penche, float echelle)
    {
        using var noir = new SolidBrush(Color.FromArgb(8, 4, 16));
        var basTronc = new PointF(pied, sol);
        var sommet = new PointF(pied + penche, sol - hauteur);
        var courbe = new PointF(pied - penche * 0.35f, sol - hauteur * 0.55f);

        // Le tronc : des petits disques le long de la courbe, de plus en plus petits.
        for (var k = 0; k <= 40; k++)
        {
            var t = k / 40f;
            var p = Bezier(basTronc, courbe, sommet, t);
            var r = (4.2f - 2f * t) * echelle;
            g.FillEllipse(noir, p.X - r, p.Y - r, r * 2, r * 2);
        }

        // Les palmes : une feuille en forme de croissant dans chaque direction.
        (float angle, float longueur)[] palmes =
            [(-165, 1f), (-130, .9f), (-100, .75f), (-70, .8f), (-35, .95f), (5, 1f), (175, .95f), (35, .7f), (145, .7f)];
        foreach (var (angle, longueur) in palmes)
        {
            var a = angle * MathF.PI / 180;
            var l = 46 * echelle * longueur;
            var bout = new PointF(
                sommet.X + MathF.Cos(a) * l,
                sommet.Y + MathF.Sin(a) * l * 0.55f + 16 * echelle * longueur * (1 - MathF.Abs(MathF.Sin(a)) * 0.6f));
            var milieu = new PointF((sommet.X + bout.X) / 2, (sommet.Y + bout.Y) / 2);
            float dx = bout.X - sommet.X, dy = bout.Y - sommet.Y;
            var n = MathF.Max(1, MathF.Sqrt(dx * dx + dy * dy));
            float nx = -dy / n, ny = dx / n;
            if (ny > 0) { nx = -nx; ny = -ny; } // la feuille se bombe vers le haut
            var dessus = new PointF(milieu.X + nx * 9 * echelle * longueur, milieu.Y + ny * 9 * echelle * longueur);
            var dessous = new PointF(milieu.X + nx * 2 * echelle * longueur, milieu.Y + ny * 2 * echelle * longueur);
            var points = new List<PointF>();
            for (var k = 0; k <= 20; k++) points.Add(Bezier(sommet, dessus, bout, k / 20f));
            for (var k = 1; k <= 20; k++) points.Add(Bezier(bout, dessous, sommet, k / 20f));
            g.FillPolygon(noir, points.ToArray());
        }

        // Trois noix de coco sous les palmes.
        foreach (var (ox, oy) in new[] { (-3f, 3f), (2f, 4f), (0f, 6f) })
        {
            var r = 2.6f * echelle;
            g.FillEllipse(noir, sommet.X + ox * echelle - r, sommet.Y + oy * echelle - r, r * 2, r * 2);
        }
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
