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
        Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true,
        MultiSelect = false, HideSelection = false,
    };
    private readonly PictureBox pochette = new()
    {
        Size = new Size(96, 96), SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = Color.FromArgb(30, 30, 46), Margin = new Padding(0, 0, 12, 0),
    };
    private readonly Label titre = new()
        { AutoSize = true, Font = new Font("Segoe UI", 12, FontStyle.Bold), Text = "Aucun morceau" };
    private readonly Label artiste = new() { AutoSize = true, ForeColor = Color.DimGray };
    private readonly Label temps = new() { AutoSize = true, Text = "0:00 / 0:00", Anchor = AnchorStyles.Left };
    private readonly TrackBar progression = new()
        { Maximum = 1000, TickStyle = TickStyle.None, Dock = DockStyle.Fill };
    private readonly TrackBar volume = new()
        { Maximum = 100, Value = 80, TickStyle = TickStyle.None, Width = 110 };
    private readonly Button precedent = Bouton("⏮");
    private readonly Button lecture = Bouton("▶");
    private readonly Button suivant = Bouton("⏭");
    private readonly Button actualiser = new() { Text = "Actualiser", AutoSize = true };
    private readonly Label etat = new() { AutoSize = true, ForeColor = Color.DimGray, Anchor = AnchorStyles.Left };

    private List<Morceau> morceaux = [];
    private int actuel = -1;
    private bool glisse; // vrai pendant que l'utilisateur fait glisser la barre de progression

    public Lecteur()
    {
        Dock = DockStyle.Fill;

        liste.Columns.Add("Titre", 260);
        liste.Columns.Add("Artiste", 170);
        liste.Columns.Add("Album", 170);
        liste.Columns.Add("Durée", 70, HorizontalAlignment.Right);

        // Ligne du haut : bouton Actualiser et nombre de morceaux.
        var haut = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 8, 8, 4) };
        haut.Controls.AddRange([actualiser, etat]);

        // Bas : pochette | titre, artiste, progression | boutons et volume.
        var infos = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        infos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        infos.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        infos.Controls.Add(titre, 0, 0);
        infos.SetColumnSpan(titre, 2);
        infos.Controls.Add(artiste, 0, 1);
        infos.SetColumnSpan(artiste, 2);
        infos.Controls.Add(progression, 0, 2);
        infos.Controls.Add(temps, 1, 2);

        var commandes = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right };
        commandes.Controls.AddRange([precedent, lecture, suivant, new Label
            { Text = "🔊", AutoSize = true, Font = new Font("Segoe UI Symbol", 12), Margin = new Padding(12, 10, 0, 0) }, volume]);

        var bas = new TableLayoutPanel
            { Dock = DockStyle.Bottom, Height = 120, ColumnCount = 3, Padding = new Padding(12) };
        bas.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bas.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bas.Controls.Add(pochette, 0, 0);
        bas.Controls.Add(infos, 1, 0);
        bas.Controls.Add(commandes, 2, 0);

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
        volume.ValueChanged += (_, _) => { if (lecteurAudio is not null) lecteurAudio.Volume = volume.Value / 100.0; };
        progression.MouseDown += (_, _) => glisse = true;
        progression.MouseUp += (_, _) => { AllerA(); glisse = false; };
        progression.KeyUp += (_, _) => AllerA();

        minuteur.Tick += (_, _) => MettreAJour();
        minuteur.Start();
        Load += async (_, _) => await ChargerAsync();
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
        var image = await Bibliotheque.PochetteAsync(morceau.Chemin);
        if (actuel != index) { image?.Dispose(); return; } // un autre morceau a été lancé entre-temps
        var ancienne = pochette.Image;
        pochette.Image = image;
        ancienne?.Dispose();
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
        if (!glisse && duree > TimeSpan.Zero)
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

    private static Button Bouton(string symbole) => new()
    {
        Text = symbole, Font = new Font("Segoe UI Symbol", 14), Size = new Size(48, 40),
        Margin = new Padding(2, 4, 2, 4),
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            minuteur.Dispose();
            lecteurAudio?.Dispose();
            pochette.Image?.Dispose();
        }
        base.Dispose(disposing);
    }
}
