import AppKit
import AVFoundation

/// Un morceau de la bibliothèque : son fichier et ses informations.
struct Morceau: Identifiable, Hashable {
    var id: URL { fichier }
    let fichier: URL
    let titre: String
    let artiste: String
    let album: String
    let duree: Double // en secondes
}

/// Lit le dossier Musique : liste les fichiers audio et lit leurs informations.
enum Bibliotheque {
    /// Les formats que le lecteur sait lire.
    static let extensions: Set<String> = ["mp3", "m4a", "mp4", "aac", "wav", "aif", "aiff", "caf", "flac"]

    /// Tous les fichiers audio du dossier et de ses sous-dossiers.
    static func fichiers(dans dossier: URL) -> [URL] {
        guard let parcours = FileManager.default.enumerator(
            at: dossier, includingPropertiesForKeys: nil,
            options: [.skipsHiddenFiles, .skipsPackageDescendants]) else { return [] }
        var trouves: [URL] = []
        for case let fichier as URL in parcours where extensions.contains(fichier.pathExtension.lowercased()) {
            trouves.append(fichier)
        }
        return trouves
    }

    /// Lit le titre, l'artiste, l'album et la durée enregistrés dans le fichier.
    static func lire(_ fichier: URL) async -> Morceau {
        var titre = fichier.deletingPathExtension().lastPathComponent // à défaut : le nom du fichier
        var artiste = "Artiste inconnu"
        var album = ""
        var duree = 0.0
        let media = AVURLAsset(url: fichier)
        if let infos = try? await media.load(.commonMetadata, .duration) {
            duree = infos.1.seconds.isFinite ? infos.1.seconds : 0
            for element in infos.0 {
                guard let cle = element.commonKey,
                      let texte = try? await element.load(.stringValue), !texte.isEmpty else { continue }
                if cle == .commonKeyTitle { titre = texte }
                if cle == .commonKeyArtist { artiste = texte }
                if cle == .commonKeyAlbumName { album = texte }
            }
        }
        return Morceau(fichier: fichier, titre: titre, artiste: artiste, album: album, duree: duree)
    }

    /// La pochette du morceau, ou nil s'il n'en a pas.
    static func pochette(_ fichier: URL) async -> NSImage? {
        let media = AVURLAsset(url: fichier)
        guard let infos = try? await media.load(.commonMetadata) else { return nil }
        for element in AVMetadataItem.metadataItems(from: infos, filteredByIdentifier: .commonIdentifierArtwork) {
            if let donnees = try? await element.load(.dataValue), let image = NSImage(data: donnees) {
                return image
            }
        }
        return nil
    }

    /// Une durée affichée comme « 3:48 » ou « 1:08:12 ».
    static func texte(_ secondes: Double) -> String {
        guard secondes.isFinite, secondes > 0 else { return "0:00" }
        let total = Int(secondes)
        let (h, m, s) = (total / 3600, total / 60 % 60, total % 60)
        return h > 0 ? String(format: "%d:%02d:%02d", h, m, s) : String(format: "%d:%02d", m, s)
    }
}
