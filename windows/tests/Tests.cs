using System.Drawing.Imaging;
using YouTubeMusicGrabber;

// Tests check <image.png>                 vérifications locales et image de la fenêtre
// Tests download <tools> <sortie> <lien> <M4a|Mp3|Mp4>  téléchargement réel
static void Check(bool ok, string what)
{
    if (!ok) throw new Exception("Échec : " + what);
}

if (args[0] == "download")
{
    var file = await new Engine(args[1]).DownloadAsync(
        Engine.YouTubeUrl(args[3])!, Enum.Parse<Format>(args[4]), args[2],
        new Progress<double>(), CancellationToken.None);
    Console.WriteLine(file);
    return;
}

Check(Engine.YouTubeUrl("https://youtu.be/abc") is not null, "youtu.be");
Check(Engine.YouTubeUrl("https://music.youtube.com/watch?v=abc") is not null, "music.youtube.com");
Check(Engine.YouTubeUrl("https://notyoutube.com/watch?v=abc") is null, "autre domaine");
Check(Engine.YouTubeUrl("--exec=calc") is null, "option déguisée");

var folder = Directory.CreateTempSubdirectory().FullName;
Check(Path.GetFileName(Engine.FreeName("a/b:c?", folder, "m4a")) == "a-b-c-.m4a", "caractères interdits");
Check(Path.GetFileName(Engine.FreeName("CON", folder, "m4a")) == "_CON.m4a", "nom réservé");
Check(Path.GetFileName(Engine.FreeName("..", folder, "m4a")) == "audio.m4a", "nom vide");
File.WriteAllText(Path.Combine(folder, "x.m4a"), "");
Check(Path.GetFileName(Engine.FreeName("x", folder, "m4a")) == "x (2).m4a", "pas d'écrasement");

File.WriteAllText(Path.Combine(folder, "chanson.MP3"), "");
File.WriteAllText(Path.Combine(folder, "notes.txt"), "");
Check(Bibliotheque.Fichiers(folder).Select(Path.GetFileName).Order().SequenceEqual(["chanson.MP3", "x.m4a"]),
    "bibliothèque : seuls les fichiers audio");
Check(Bibliotheque.Fichiers(Path.Combine(folder, "absent")).Count == 0, "bibliothèque : dossier absent");
var inconnu = await Bibliotheque.LireAsync(Path.Combine(folder, "chanson.MP3"));
Check(inconnu.Titre == "chanson", "bibliothèque : titre par défaut");

var thread = new Thread(() =>
{
    Application.EnableVisualStyles();
    using var form = new MainForm();
    form.Show();
    Application.DoEvents();
    using var image = new Bitmap(form.Width, form.Height);
    form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
    image.Save(args[1], ImageFormat.Png);
});
thread.SetApartmentState(ApartmentState.STA);
thread.Start();
thread.Join();
Console.WriteLine("Vérifications réussies");
