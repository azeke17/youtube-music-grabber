using Windows.Storage;
using Windows.Storage.FileProperties;

namespace YouTubeMusicGrabber;

/// <summary>Un morceau de la bibliothèque : son fichier et ses informations.</summary>
public sealed record Morceau(string Chemin, string Titre, string Artiste, string Album, TimeSpan Duree);

/// <summary>Lit le dossier Musique : liste les fichiers audio et lit leurs informations.</summary>
public static class Bibliotheque
{
    /// <summary>Les formats que le lecteur sait lire.</summary>
    public static readonly string[] Extensions = [".mp3", ".m4a", ".mp4", ".aac", ".wav", ".flac", ".wma"];

    /// <summary>Tous les fichiers audio du dossier et de ses sous-dossiers.</summary>
    public static List<string> Fichiers(string dossier)
    {
        if (!Directory.Exists(dossier)) return [];
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        return Directory.EnumerateFiles(dossier, "*", options)
            .Where(f => Extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .ToList();
    }

    /// <summary>Lit le titre, l'artiste, l'album et la durée enregistrés dans le fichier.</summary>
    public static async Task<Morceau> LireAsync(string chemin)
    {
        var nom = Path.GetFileNameWithoutExtension(chemin);
        try
        {
            var fichier = await StorageFile.GetFileFromPathAsync(chemin);
            var infos = await fichier.Properties.GetMusicPropertiesAsync();
            return new Morceau(
                chemin,
                string.IsNullOrWhiteSpace(infos.Title) ? nom : infos.Title,
                string.IsNullOrWhiteSpace(infos.Artist) ? "Artiste inconnu" : infos.Artist,
                infos.Album ?? "",
                infos.Duration);
        }
        catch
        {
            // Fichier illisible : on garde au moins son nom.
            return new Morceau(chemin, nom, "Artiste inconnu", "", TimeSpan.Zero);
        }
    }

    /// <summary>La pochette du morceau, ou null s'il n'en a pas.</summary>
    public static async Task<Image?> PochetteAsync(string chemin)
    {
        try
        {
            var fichier = await StorageFile.GetFileFromPathAsync(chemin);
            using var vignette = await fichier.GetThumbnailAsync(ThumbnailMode.MusicView, 256);
            if (vignette is null || vignette.Type != ThumbnailType.Image) return null;
            using var flux = vignette.AsStreamForRead();
            using var image = Image.FromStream(flux);
            return new Bitmap(image);
        }
        catch
        {
            return null;
        }
    }
}
