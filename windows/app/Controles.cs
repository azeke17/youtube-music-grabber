using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace YouTubeMusicGrabber;

/// <summary>
/// Un panneau qui se dessine sans clignoter (pour le bandeau du haut).
/// Son dessin est une fonction, pour que les boutons posés dessus puissent le redessiner derrière eux.
/// </summary>
public class Toile : Panel
{
    /// <summary>Ce qu'il faut dessiner : reçoit le « pinceau » (Graphics) et la taille du panneau.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Graphics, Rectangle>? Dessin { get; set; }

    public Toile()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Dessin is null) e.Graphics.Clear(BackColor);
        else Dessin(e.Graphics, ClientRectangle);
        base.OnPaint(e);
    }
}

/// <summary>
/// Un bouton néon tout rond (pilule ou cercle). « Actif » le remplit du dégradé rose et bleu
/// (bouton principal, ou onglet sélectionné) ; sinon il n'a qu'un contour lumineux.
/// Il part d'un contrôle vide (et non du bouton standard de Windows, qui repeignait
/// des morceaux carrés par-dessus) : chaque pixel est dessiné ici.
/// </summary>
public sealed class NeonBouton : Control, IButtonControl
{
    private bool survol;
    private bool actif;

    public NeonBouton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.Selectable | ControlStyles.StandardClick, true);
        ForeColor = Theme.Texte;
        Font = Theme.Police(10, FontStyle.Bold);
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Actif
    {
        get => actif;
        set { actif = value; Invalidate(); }
    }

    // --- Ce qu'il faut pour servir de bouton « Entrée » d'une fenêtre (AcceptButton) ---
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DialogResult DialogResult { get; set; }
    public void NotifyDefault(bool value) { }
    public void PerformClick() { if (Enabled) OnClick(EventArgs.Empty); }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode is Keys.Space or Keys.Enter) PerformClick();
    }

    protected override void OnMouseEnter(EventArgs e) { survol = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { survol = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

    // Quand le bouton bouge ou change de taille, le panneau dessous repeint l'endroit qu'il quitte.
    protected override void OnLocationChanged(EventArgs e) { Parent?.Invalidate(); base.OnLocationChanged(e); }
    protected override void OnSizeChanged(EventArgs e) { Parent?.Invalidate(); base.OnSizeChanged(e); }

    protected override void OnPaintBackground(PaintEventArgs e) { } // tout est fait dans OnPaint

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;

        // 1. Ce qu'il y a derrière le bouton.
        if (Parent is Toile { Dessin: not null } toile)
        {
            var etat = g.Save();
            g.TranslateTransform(-Left, -Top); // on décale le dessin du bandeau à la position du bouton
            toile.Dessin(g, toile.ClientRectangle);
            g.Restore(etat);
        }
        else
        {
            g.Clear(CouleurDuFond(Parent));
        }

        // 2. La forme ronde.
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var zone = new RectangleF(1.5f, 1.5f, Width - 3, Height - 3);
        if (zone.Width <= 0 || zone.Height <= 0) return;
        using var forme = Theme.Arrondi(zone, zone.Height / 2f);
        var rect = Rectangle.Round(zone);
        if (actif || survol)
        {
            using var fond = Theme.Degrade(rect, !Enabled ? 60 : actif ? 235 : 90);
            g.FillPath(fond, forme);
        }
        else
        {
            using var fond = new SolidBrush(Color.FromArgb(150, Theme.FondCarte));
            g.FillPath(fond, forme);
        }
        using (var degrade = Theme.Degrade(rect, Enabled ? 255 : 80))
        using (var contour = new Pen(degrade, 1.5f))
            g.DrawPath(contour, forme);

        // 3. Le texte, centré.
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? ForeColor : Theme.TexteDoux,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    /// <summary>La première vraie couleur de fond en remontant les parents (en sautant les transparents).</summary>
    private static Color CouleurDuFond(Control? controle)
    {
        for (var c = controle; c is not null; c = c.Parent)
            if (c.BackColor.A == 255) return c.BackColor;
        return Theme.Fond;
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
