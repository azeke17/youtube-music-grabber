using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace YouTubeMusicGrabber;

/// <summary>Un panneau qui se dessine sans clignoter (pour le bandeau du haut).</summary>
public class Toile : Panel
{
    public Toile()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }
}

/// <summary>
/// Un bouton néon aux coins arrondis. « Actif » le remplit du dégradé rose et bleu
/// (bouton principal, ou onglet sélectionné) ; sinon il n'a qu'un contour lumineux.
/// </summary>
public sealed class NeonBouton : Button
{
    private bool survol;
    private bool actif;

    public NeonBouton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.Transparent;
        ForeColor = Theme.Texte;
        Font = Theme.Police(10, FontStyle.Bold);
        Cursor = Cursors.Hand;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Actif
    {
        get => actif;
        set { actif = value; Invalidate(); }
    }

    /// <summary>
    /// Vraie transparence : on redessine, derrière le bouton, exactement ce que dessine son parent
    /// (le dégradé du bandeau, ou la couleur du panneau). Sans ça, Windows laisse un carré autour
    /// de la forme ronde.
    /// </summary>
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Parent is null) return;
        var etat = e.Graphics.Save();
        e.Graphics.TranslateTransform(-Left, -Top);
        var zone = new Rectangle(Location, Size);
        using (var fond = new PaintEventArgs(e.Graphics, zone))
        {
            InvokePaintBackground(Parent, fond);
            InvokePaint(Parent, fond);
        }
        e.Graphics.Restore(etat);
    }

        protected override void OnMouseEnter(EventArgs e) { survol = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { survol = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        var zone = new RectangleF(1.5f, 1.5f, Width - 3, Height - 3);
        if (zone.Width <= 0 || zone.Height <= 0) return;
        using var forme = Theme.Arrondi(zone, Height / 2f);
        var rect = Rectangle.Round(zone);

        if (actif || survol)
            using (var fond = Theme.Degrade(rect, !Enabled ? 60 : actif ? 235 : 90))
                g.FillPath(fond, forme);
        else
            using (var fond = new SolidBrush(Color.FromArgb(120, Theme.FondCarte)))
                g.FillPath(fond, forme);

        using (var degrade = Theme.Degrade(rect, Enabled ? 255 : 80))
        using (var contour = new Pen(degrade, 1.5f))
            g.DrawPath(contour, forme);

        var couleur = Enabled ? ForeColor : Theme.TexteDoux;
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, couleur,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

/// <summary>
/// Une barre néon : sert de barre de progression du morceau, de volume,
/// et de barre de téléchargement (en lecture seule).
/// </summary>
public sealed class NeonBarre : Control
{
    private const int Marge = 10;
    private int valeur;
    private int maximum = 1000;

    public NeonBarre()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Height = 24;
        Cursor = Cursors.Hand;
    }

    /// <summary>Vrai si l'utilisateur ne peut pas la déplacer (barre de téléchargement).</summary>
    private bool lectureSeule;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool LectureSeule
    {
        get => lectureSeule;
        set { lectureSeule = value; Cursor = value ? Cursors.Default : Cursors.Hand; Invalidate(); }
    }

    /// <summary>Vrai pendant que l'utilisateur fait glisser le curseur.</summary>
    public bool Glisse { get; private set; }

    /// <summary>Quand l'utilisateur change la valeur (pendant qu'il glisse).</summary>
    public event EventHandler? ValeurChangee;

    /// <summary>Quand l'utilisateur relâche le curseur.</summary>
    public event EventHandler? GlisseFini;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Maximum
    {
        get => maximum;
        set { maximum = Math.Max(1, value); Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => valeur;
        set
        {
            var nouvelle = Math.Clamp(value, 0, maximum);
            if (nouvelle == valeur) return;
            valeur = nouvelle;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (lectureSeule || e.Button != MouseButtons.Left) return;
        Glisse = true;
        Placer(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Glisse) Placer(e.X);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!Glisse) return;
        Placer(e.X);
        Glisse = false;
        GlisseFini?.Invoke(this, EventArgs.Empty);
    }

    private void Placer(int x)
    {
        var largeur = Math.Max(1, Width - 2 * Marge);
        Value = (int)Math.Round((x - Marge) * (double)maximum / largeur);
        ValeurChangee?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Fond);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var largeur = Width - 2 * Marge;
        if (largeur <= 0) return;
        var milieu = Height / 2f;
        var piste = new RectangleF(Marge, milieu - 3, largeur, 6);

        using (var fond = new SolidBrush(Theme.Piste))
        using (var forme = Theme.Arrondi(piste, 3))
            g.FillPath(fond, forme);

        var rempli = largeur * (float)valeur / maximum;
        if (rempli > 1)
        {
            var zone = new RectangleF(Marge, milieu - 3, rempli, 6);
            using var degrade = Theme.Degrade(new Rectangle(Marge, 0, largeur, Height));
            using var forme = Theme.Arrondi(zone, 3);
            g.FillPath(degrade, forme);
        }

        if (lectureSeule) return;
        // Le bouton rond, avec un halo qui grossit pendant qu'on le fait glisser.
        var cx = Marge + rempli;
        var halo = Glisse ? 11f : 9f;
        using (var lueur = new SolidBrush(Color.FromArgb(80, Theme.Rose)))
            g.FillEllipse(lueur, cx - halo, milieu - halo, halo * 2, halo * 2);
        using (var bouton = new SolidBrush(Theme.Texte))
            g.FillEllipse(bouton, cx - 6, milieu - 6, 12, 12);
    }
}
