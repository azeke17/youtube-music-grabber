using System.Diagnostics;

namespace YouTubeMusicGrabber;

public sealed class MainForm : Form
{
    private readonly Engine engine = new(Path.Combine(AppContext.BaseDirectory, "tools"));
    private readonly TextBox link = new()
        { PlaceholderText = "https://www.youtube.com/watch?v=…", Anchor = AnchorStyles.Left | AnchorStyles.Right };
    private readonly Button action = new() { Text = "Télécharger", AutoSize = true };
    private readonly ProgressBar bar = new() { Dock = DockStyle.Fill, Maximum = 1000, Height = 16 };
    private readonly Label status = new()
        { Text = "Collez le lien d'une vidéo YouTube.", AutoSize = true, MaximumSize = new Size(320, 0) };
    private readonly Button show = new()
        { Text = "Afficher dans l'Explorateur", AutoSize = true, Visible = false, Anchor = AnchorStyles.Right };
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

        var grid = new TableLayoutPanel
            { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(16), ColumnCount = 2 };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        grid.Controls.Add(link, 0, 0);
        grid.Controls.Add(action, 1, 0);
        formats.Controls.AddRange([m4a, mp3, mp4]);
        grid.Controls.Add(formats, 0, 1);
        grid.SetColumnSpan(formats, 2);
        grid.Controls.Add(bar, 0, 2);
        grid.SetColumnSpan(bar, 2);
        grid.Controls.Add(status, 0, 3);
        grid.Controls.Add(show, 1, 3);

        // Deux onglets : le lecteur de musique, et le téléchargement d'origine.
        var onglets = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
        var pageLecteur = new TabPage("Lecteur");
        pageLecteur.Controls.Add(lecteur);
        var pageTelecharger = new TabPage("Télécharger");
        pageTelecharger.Controls.Add(grid);
        onglets.TabPages.AddRange([pageLecteur, pageTelecharger]);
        Controls.Add(onglets);
        AcceptButton = action;

        action.Click += async (_, _) => await ToggleAsync();
        show.Click += (_, _) => Process.Start("explorer.exe", $"/select,\"{file}\"");
        FormClosing += (_, _) => running?.Cancel();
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
