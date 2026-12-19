using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage;

namespace YouTubeMusicGrabber;

/// <summary>L'onglet Lecteur : la liste des morceaux et les commandes de lecture.</summary>
public sealed class Lecteur : UserControl
{
    private MediaPlayer? lecteurAudio; // créé au premier morceau joué
    private readonly System.Windows.Forms.Timer minuteur = new() { Interval = 250 };
    private readonly string dossier = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);

    private readonly ListView liste = new()
    {
        Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false,
        HideSelection = false, OwnerDraw = true, BorderStyle = BorderStyle.None,
        BackColor = Theme.Fond, ForeColor = Theme.Texte, Font = Theme.Police(10),
        HeaderStyle = ColumnHeaderStyle.Nonclickable,
        SmallImageList = new ImageList { ImageSize = new Size(1, 30) }, // hauteur des lignes
    };
    private readonly PictureBox pochette = new()
    {
        Size = new Size(96, 96), SizeMode = PictureBoxSizeMode.Zoom, Image = Theme.Logo,
        BackColor = Theme.FondCarte, Margin = new Padding(0, 0, 16, 0),
    };
    private readonly Label titre = new()
        { AutoSize = true, Font = Theme.Police(13, FontStyle.Bold), ForeColor = Theme.Texte, Text = "Aucun morceau" };
    private readonly Label artiste = new()
        { AutoSize = true, Font = Theme.Police(10), ForeColor = Theme.Cyan, Text = "Choisis un morceau dans la liste" };
    private readonly Label temps = new()
        { AutoSize = true, Text = "0:00 / 0:00", ForeColor = Theme.TexteDoux, Anchor = AnchorStyles.Left };
    private readonly NeonBarre progression = new() { Maximum = 1000, Dock = DockStyle.Fill };
    private readonly NeonBarre volume = new() { Maximum = 100, Value = 80, Width = 130, Margin = new Padding(0, 2, 0, 0) };
    private readonly NeonBouton precedent = Bouton("⏮", 48);
    private readonly NeonBouton lecture = Bouton("▶", 60);
    private readonly NeonBouton suivant = Bouton("⏭", 48);
    private readonly NeonBouton actualiser = new() { Text = "↻  Actualiser", Size = new Size(130, 34) };
    private readonly Label etat = new()
        { AutoSize = true, ForeColor = Theme.TexteDoux, Anchor = AnchorStyles.Left, Margin = new Padding(12, 9, 0, 0) };

    private List<Morceau> morceaux = [];
    private int actuel = -1;
    private Image? pochetteMorceau; // la pochette du morceau en cours (le logo n'est jamais libéré)

    public Lecteur()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.Fond;
        lecture.Actif = true; // le bouton principal est rempli du dégradé

        liste.Columns.Add("Titre", 260);
        liste.Columns.Add("Artiste", 170);
        liste.Columns.Add("Album", 170);
        liste.Columns.Add("Durée", 70, HorizontalAlignment.Right);
        liste.DrawColumnHeader += DessinerEntete;
        liste.DrawItem += (_, _) => { }; // tout se dessine colonne par colonne, juste en dessous
        liste.DrawSubItem += DessinerCase;
        liste.Resize += (_, _) => AjusterColonnes();

        // Ligne du haut : bouton Actualiser et nombre de morceaux.
        var haut = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(12, 10, 12, 6) };
        haut.Controls.AddRange([actualiser, etat]);

        // Bas : pochette | titre, artiste, progression | boutons et volume.
        var infos = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, BackColor = Theme.FondCarte };
        infos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        infos.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        infos.Controls.Add(titre, 0, 0);
        infos.SetColumnSpan(titre, 2);
        infos.Controls.Add(artiste, 0, 1);
        infos.SetColumnSpan(artiste, 2);
        infos.Controls.Add(progression, 0, 2);
        infos.Controls.Add(temps, 1, 2);

        // À droite : les 3 boutons ronds sur une ligne, et le volume en dessous.
        var boutons = new FlowLayoutPanel
            { AutoSize = true, WrapContents = false, BackColor = Theme.FondCarte, Anchor = AnchorStyles.None, Margin = Padding.Empty };
        boutons.Controls.AddRange([precedent, lecture, suivant]);
        var ligneVolume = new FlowLayoutPanel
            { AutoSize = true, WrapContents = false, BackColor = Theme.FondCarte, Anchor = AnchorStyles.None, Margin = Padding.Empty };
        ligneVolume.Controls.AddRange([new Label
        {
            Text = "🔊", AutoSize = true, ForeColor = Theme.Cyan,
            Font = new Font("Segoe UI Symbol", 11), Margin = new Padding(0, 2, 4, 0),
        }, volume]);
        var commandes = new TableLayoutPanel
            { AutoSize = true, ColumnCount = 1, RowCount = 2, Anchor = AnchorStyles.Right, BackColor = Theme.FondCarte, Margin = Padding.Empty };
        commandes.Controls.Add(boutons, 0, 0);
        commandes.Controls.Add(ligneVolume, 0, 1);

        var bas = new TableLayoutPanel
            { Dock = DockStyle.Bottom, Height = 132, ColumnCount = 3, Padding = new Padding(16, 16, 16, 12), BackColor = Theme.FondCarte };
        bas.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bas.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bas.Controls.Add(pochette, 0, 0);
        bas.Controls.Add(infos, 1, 0);
        bas.Controls.Add(commandes, 2, 0);
        // Un trait néon au-dessus du panneau de lecture.
        bas.Paint += (_, e) =>
        {
            using var trait = Theme.Degrade(new Rectangle(0, 0, Math.Max(1, bas.Width), 2));
            e.Graphics.FillRectangle(trait, 0, 0, bas.Width, 2);
        };

        // L'ordre compte : le contrôle qui remplit (Fill) s'ajoute en premier.
        Controls.Add(liste);
        Controls.Add(haut);
        Controls.Add(bas);

        // Ce que font les boutons et les barres.
        lecture.Click += async (_, _) => await LectureOuPauseAsync();
        suivant.Click += async (_, _) => await JouerAsync(actuel + 1);
        precedent.Click += async (_, _) => await PrecedentAsync();
        actualiser.Click += async (_, _) => await ChargerAsync();
        liste.ItemActivate += async (_, _) =>
        {
            if (liste.SelectedIndices.Count > 0) await JouerAsync(liste.SelectedIndices[0]);
        };
        volume.ValeurChangee += (_, _) => { if (lecteurAudio is not null) lecteurAudio.Volume = volume.Value / 100.0; };
        progression.GlisseFini += (_, _) => AllerA();

        minuteur.Tick += (_, _) => MettreAJour();
        minuteur.Start();
        Load += async (_, _) => await ChargerAsync();
    }

    // --- Dessin de la liste en thème néon ---

    private void DessinerEntete(object? sender, DrawListViewColumnHeaderEventArgs e)
    {
        using (var fond = new SolidBrush(Theme.FondCarte)) e.Graphics.FillRectangle(fond, e.Bounds);
        var zone = Rectangle.Inflate(e.Bounds, -8, 0);
        var alignement = e.ColumnIndex == 3 ? TextFormatFlags.Right : TextFormatFlags.Left;
        TextRenderer.DrawText(e.Graphics, e.Header?.Text.ToUpperInvariant(), Theme.Police(8.5f, FontStyle.Bold), zone,
            Theme.Rose, alignement | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private void DessinerCase(object? sender, DrawListViewSubItemEventArgs e)
    {
        if (e.Item is null) return;
        var g = e.Graphics;
        var zone = e.Bounds;
        // Particularité Windows : la 1re colonne reçoit la largeur de toute la ligne.
        if (e.ColumnIndex == 0) zone.Width = liste.Columns[0].Width;

        using (var fond = new SolidBrush(e.ItemIndex % 2 == 0 ? Theme.Fond : Theme.Ligne)) g.FillRectangle(fond, zone);
        if (e.Item.Selected)
            using (var degrade = Theme.Degrade(new Rectangle(0, e.Item.Bounds.Y, Math.Max(1, liste.ClientSize.Width), e.Item.Bounds.Height), 110))
                g.FillRectangle(degrade, zone);

        var joue = e.ItemIndex == actuel;
        var texte = e.SubItem?.Text ?? "";
        if (joue && e.ColumnIndex == 0) texte = "♪  " + texte;
        var couleur = joue ? Theme.Cyan : e.ColumnIndex == 0 ? Theme.Texte : Theme.TexteDoux;
        var police = joue && e.ColumnIndex == 0 ? Theme.Police(10, FontStyle.Bold) : liste.Font;
        var alignement = e.ColumnIndex == 3 ? TextFormatFlags.Right : TextFormatFlags.Left;
        TextRenderer.DrawText(g, texte, police, Rectangle.Inflate(zone, -8, 0), couleur,
            alignement | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    /// <summary>La colonne Titre prend toute la place libre, pour que la liste remplisse la largeur.</summary>
    private void AjusterColonnes()
    {
        if (liste.Columns.Count < 4) return;
        var autres = liste.Columns[1].Width + liste.Columns[2].Width + liste.Columns[3].Width;
        liste.Columns[0].Width = Math.Max(160, liste.ClientSize.Width - autres);
    }

    /// <summary>Le moteur audio de Windows, créé la première fois qu'on en a besoin.</summary>
    private MediaPlayer Media
    {
        get
        {
            if (lecteurAudio is not null) return lecteurAudio;
            lecteurAudio = new MediaPlayer { Volume = volume.Value / 100.0 };
            // Le moteur prévient depuis un autre fil d'exécution : on revient sur celui de la fenêtre.
            lecteurAudio.MediaEnded += (_, _) => SurLaFenetre(async () => await JouerAsync(actuel + 1));
            lecteurAudio.MediaFailed += (_, e) =>
                SurLaFenetre(() => artiste.Text = "Lecture impossible : " + e.ErrorMessage);
            return lecteurAudio;
        }
    }

    /// <summary>Relit le dossier Musique et remplit la liste.</summary>
    public async Task ChargerAsync()
    {
        actualiser.Enabled = false;
        etat.Text = "Chargement de la bibliothèque…";
        var enCours = actuel >= 0 && actuel < morceaux.Count ? morceaux[actuel].Chemin : null;
        var lus = new List<Morceau>();
        foreach (var chemin in Bibliotheque.Fichiers(dossier)) lus.Add(await Bibliotheque.LireAsync(chemin));
        morceaux = lus.OrderBy(m => m.Artiste).ThenBy(m => m.Album).ThenBy(m => m.Titre).ToList();

        liste.BeginUpdate();
        liste.Items.Clear();
        foreach (var m in morceaux)
            liste.Items.Add(new ListViewItem([m.Titre, m.Artiste, m.Album, Duree(m.Duree)]));
        liste.EndUpdate();

        // Garde la sélection sur le morceau en cours s'il existe toujours.
        actuel = enCours is null ? -1 : morceaux.FindIndex(m => m.Chemin == enCours);
        if (actuel >= 0) liste.Items[actuel].Selected = true;
        etat.Text = morceaux.Count switch
        {
            0 => "Aucune musique dans le dossier Musique pour l'instant.",
            1 => "1 morceau",
            var n => $"{n} morceaux",
        };
        actualiser.Enabled = true;
    }

    private async Task JouerAsync(int index)
    {
        if (morceaux.Count == 0) return;
        if (index >= morceaux.Count) index = 0;          // après le dernier, on revient au début
        if (index < 0) index = morceaux.Count - 1;
        actuel = index;
        var morceau = morceaux[index];
        titre.Text = morceau.Titre;
        artiste.Text = morceau.Album.Length > 0 ? $"{morceau.Artiste} — {morceau.Album}" : morceau.Artiste;
        liste.SelectedIndices.Clear();
        liste.Items[index].Selected = true;
        liste.EnsureVisible(index);
        try
        {
            var fichier = await StorageFile.GetFileFromPathAsync(morceau.Chemin);
            Media.Source = MediaSource.CreateFromStorageFile(fichier);
            Media.Play();
        }
        catch (Exception erreur)
        {
            artiste.Text = "Lecture impossible : " + erreur.Message;
            return;
        }
        liste.Invalidate(); // pour afficher le ♪ sur le morceau joué
        var image = await Bibliotheque.PochetteAsync(morceau.Chemin);
        if (actuel != index) { image?.Dispose(); return; } // un autre morceau a été lancé entre-temps
        pochette.Image = image ?? Theme.Logo; // pas de pochette ? on affiche le logo
        pochetteMorceau?.Dispose();
        pochetteMorceau = image;
    }

    private async Task LectureOuPauseAsync()
    {
        if (actuel < 0 || lecteurAudio is null)
        {
            await JouerAsync(liste.SelectedIndices.Count > 0 ? liste.SelectedIndices[0] : Math.Max(actuel, 0));
            return;
        }
        if (lecteurAudio.PlaybackSession.PlaybackState == MediaPlaybackState.Playing) lecteurAudio.Pause();
        else lecteurAudio.Play();
    }

    private async Task PrecedentAsync()
    {
        // Comme dans les lecteurs habituels : après 3 secondes, « précédent » revient au début du morceau.
        if (lecteurAudio is not null && actuel >= 0 && lecteurAudio.PlaybackSession.Position > TimeSpan.FromSeconds(3))
            lecteurAudio.PlaybackSession.Position = TimeSpan.Zero;
        else
            await JouerAsync(actuel - 1);
    }

    private void AllerA()
    {
        if (lecteurAudio is null) return;
        var duree = lecteurAudio.PlaybackSession.NaturalDuration;
        if (duree > TimeSpan.Zero) lecteurAudio.PlaybackSession.Position = duree * (progression.Value / 1000.0);
    }

    private void MettreAJour()
    {
        if (lecteurAudio is null) return;
        var session = lecteurAudio.PlaybackSession;
        var duree = session.NaturalDuration;
        if (!progression.Glisse && duree > TimeSpan.Zero)
            progression.Value = (int)Math.Clamp(session.Position / duree * 1000, 0, 1000);
        temps.Text = $"{Duree(session.Position)} / {Duree(duree)}";
        lecture.Text = session.PlaybackState == MediaPlaybackState.Playing ? "⏸" : "▶";
    }

    private void SurLaFenetre(Action action)
    {
        if (IsHandleCreated && !IsDisposed) BeginInvoke(action);
    }

    private static string Duree(TimeSpan t) =>
        t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");

    private static NeonBouton Bouton(string symbole, int taille) => new()
    {
        Text = symbole, Font = new Font("Segoe UI Symbol", taille > 50 ? 16 : 13),
        Size = new Size(taille, taille), Margin = new Padding(4, (60 - taille) / 2, 4, (60 - taille) / 2),
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            minuteur.Dispose();
            lecteurAudio?.Dispose();
            pochetteMorceau?.Dispose();
        }
        base.Dispose(disposing);
    }
}
