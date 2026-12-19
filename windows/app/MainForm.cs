using System.Diagnostics;

namespace YouTubeMusicGrabber;

public sealed class MainForm : Form
{
    private readonly Engine engine = new(Path.Combine(AppContext.BaseDirectory, "tools"));
    private readonly TextBox link = new()
        { PlaceholderText = "https://www.youtube.com/watch?v=…", Anchor = AnchorStyles.Left | AnchorStyles.Right };
    private readonly NeonBouton action = new()
        { Text = "Télécharger", Size = new Size(140, 36), Actif = true, Margin = new Padding(12, 0, 0, 0) };
    private readonly NeonBarre bar = new() { Dock = DockStyle.Fill, Maximum = 1000, LectureSeule = true };
    private readonly Label status = new()
        { Text = "Collez le lien d'une vidéo YouTube.", AutoSize = true, MaximumSize = new Size(420, 0),
          ForeColor = Theme.TexteDoux, Margin = new Padding(3, 8, 3, 3) };
    private readonly NeonBouton show = new()
        { Text = "Afficher dans l'Explorateur", Size = new Size(220, 34), Visible = false, Anchor = AnchorStyles.Right };
    private readonly Toile banniere = new() { Dock = DockStyle.Top, Height = 92 };
    private readonly NeonBouton ongletLecteur = new() { Text = "♪  Lecteur", Size = new Size(140, 38) };
    private readonly NeonBouton ongletTelecharger = new() { Text = "⬇  Télécharger", Size = new Size(150, 38) };
    private readonly Panel pageLecteur = new() { Dock = DockStyle.Fill };
    private readonly Panel pageTelecharger = new() { Dock = DockStyle.Fill, Visible = false };
    private readonly RadioButton m4a = new() { Text = "M4A", AutoSize = true, Checked = true };
    private readonly RadioButton mp3 = new() { Text = "MP3", AutoSize = true };
    private readonly RadioButton mp4 = new() { Text = "MP4 (vidéo)", AutoSize = true };
    private readonly FlowLayoutPanel formats = new() { AutoSize = true, Margin = new Padding(0, 4, 0, 4) };
    private readonly Lecteur lecteur = new();
    private CancellationTokenSource? running;
    private string? file;

    public MainForm()
    {
        Text = "YouTube Music Grabber";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(820, 560);
        MinimumSize = new Size(640, 420);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Fond;
        ForeColor = Theme.Texte;
        Font = Theme.Police(10);

        var grid = new TableLayoutPanel
            { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(16), ColumnCount = 2 };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var titreTelechargement = new Label
        {
            Text = "Télécharger depuis YouTube", AutoSize = true, ForeColor = Theme.Rose,
            Font = Theme.Police(16, FontStyle.Bold | FontStyle.Italic), Margin = new Padding(3, 0, 3, 14),
        };
        grid.Controls.Add(titreTelechargement, 0, 0);
        grid.SetColumnSpan(titreTelechargement, 2);
        link.Margin = new Padding(3, 6, 3, 3);
        grid.Controls.Add(link, 0, 1);
        grid.Controls.Add(action, 1, 1);
        formats.Controls.AddRange([m4a, mp3, mp4]);
        grid.Controls.Add(formats, 0, 2);
        grid.SetColumnSpan(formats, 2);
        grid.Controls.Add(bar, 0, 3);
        grid.SetColumnSpan(bar, 2);
        grid.Controls.Add(status, 0, 4);
        grid.Controls.Add(show, 1, 4);

        // Deux pages : le lecteur de musique, et le téléchargement d'origine.
        pageLecteur.Controls.Add(lecteur);
        pageTelecharger.Controls.Add(grid);
        var contenu = new Panel { Dock = DockStyle.Fill };
        contenu.Controls.AddRange([pageLecteur, pageTelecharger]);

        // Le bandeau néon du haut, avec les deux boutons d'onglet à droite.
        banniere.Paint += (_, e) => Theme.DessinerBanniere(e.Graphics, banniere.ClientRectangle, "YouTube Music Grabber");
        banniere.Controls.AddRange([ongletLecteur, ongletTelecharger]);
        banniere.Resize += (_, _) => PlacerOnglets();
        ongletLecteur.Click += (_, _) => Montrer(pageLecteur);
        ongletTelecharger.Click += (_, _) => Montrer(pageTelecharger);

        Controls.Add(contenu); // celui qui remplit (Fill) s'ajoute avant le bandeau (Top)
        Controls.Add(banniere);
        Theme.Appliquer(this);
        Montrer(pageLecteur);

        action.Click += async (_, _) => await ToggleAsync();
        show.Click += (_, _) => Process.Start("explorer.exe", $"/select,\"{file}\"");
        FormClosing += (_, _) => running?.Cancel();
    }

    /// <summary>Affiche une page et allume le bouton d'onglet qui lui correspond.</summary>
    private void Montrer(Panel page)
    {
        pageLecteur.Visible = page == pageLecteur;
        pageTelecharger.Visible = page == pageTelecharger;
        ongletLecteur.Actif = page == pageLecteur;
        ongletTelecharger.Actif = page == pageTelecharger;
        AcceptButton = page == pageTelecharger ? action : null; // Entrée lance le téléchargement
    }

    private void PlacerOnglets()
    {
        var y = (banniere.Height - ongletLecteur.Height) / 2;
        ongletTelecharger.Location = new Point(banniere.Width - ongletTelecharger.Width - 16, y);
        ongletLecteur.Location = new Point(ongletTelecharger.Left - ongletLecteur.Width - 10, y);
    }

    private async Task ToggleAsync()
    {
        if (running is not null)
        {
            running.Cancel();
            return;
        }
        var url = Engine.YouTubeUrl(link.Text);
        if (url is null)
        {
            status.Text = "Ce n'est pas un lien YouTube valide.";
            return;
        }
        running = new CancellationTokenSource();
        action.Text = "Annuler";
        link.Enabled = false;
        formats.Enabled = false;
        show.Visible = false;
        bar.Value = 0;
        status.Text = "Téléchargement en cours…";
        try
        {
            var format = mp3.Checked ? Format.Mp3 : mp4.Checked ? Format.Mp4 : Format.M4a;
            CancellationTokenSource? current = running;
            var progress = new Progress<double>(v =>
            {
                if (running != current) return;
                bar.Value = Math.Clamp((int)(v * 1000), 0, 1000);
                if (v >= 1 && format != Format.M4a) status.Text = "Conversion en cours…";
            });
            var music = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
            file = await engine.DownloadAsync(url, format, music, progress, running.Token);
            running.Token.ThrowIfCancellationRequested();
            current = null;
            bar.Value = 1000;
            status.Text = "Enregistré dans Musique : " + Path.GetFileName(file);
            show.Visible = true;
            await lecteur.ChargerAsync(); // le nouveau morceau apparaît tout de suite dans le lecteur
        }
        catch (OperationCanceledException)
        {
            bar.Value = 0;
            status.Text = "Téléchargement annulé.";
        }
        catch (Exception error)
        {
            bar.Value = 0;
            status.Text = error.Message;
        }
        finally
        {
            running.Dispose();
            running = null;
            action.Text = "Télécharger";
            link.Enabled = true;
            formats.Enabled = true;
        }
    }
}
