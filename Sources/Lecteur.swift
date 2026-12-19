import AppKit
import AVFoundation
import SwiftUI

/// Le cerveau du lecteur : la liste des morceaux, celui qui joue, la position, le volume.
@MainActor
final class ModeleLecteur: ObservableObject {
    @Published var morceaux: [Morceau] = []
    @Published var selection: URL?
    @Published var actuel: Int?
    @Published var position = 0.0
    @Published var duree = 0.0
    @Published var enLecture = false
    @Published var chargement = false
    @Published var pochette: NSImage?
    @Published var volume = 0.8 { didSet { lecteur.volume = Float(volume) } }

    /// Vrai pendant que l'utilisateur fait glisser la barre de progression.
    var glisse = false

    private let lecteur = AVPlayer()
    private let dossier = FileManager.default.urls(for: .musicDirectory, in: .userDomainMask)[0]
    private var observateur: Any?

    init() {
        lecteur.volume = Float(volume)
        // Toutes les 0,25 s, on met à jour la position et l'état lecture/pause.
        observateur = lecteur.addPeriodicTimeObserver(
            forInterval: CMTime(seconds: 0.25, preferredTimescale: 600), queue: .main
        ) { [weak self] temps in
            MainActor.assumeIsolated { self?.mettreAJour(temps) }
        }
        // Quand un morceau se termine, on passe au suivant.
        NotificationCenter.default.addObserver(
            forName: AVPlayerItem.didPlayToEndTimeNotification, object: nil, queue: .main
        ) { [weak self] _ in
            MainActor.assumeIsolated { self?.jouer(index: (self?.actuel ?? -1) + 1) }
        }
    }

    var morceauActuel: Morceau? { actuel.flatMap { morceaux.indices.contains($0) ? morceaux[$0] : nil } }

    var etat: String {
        if chargement { return "Chargement de la bibliothèque…" }
        switch morceaux.count {
        case 0: return "Aucune musique dans le dossier Musique pour l'instant."
        case 1: return "1 morceau"
        default: return "\(morceaux.count) morceaux"
        }
    }

    /// Relit le dossier Musique et remplit la liste.
    func charger() async {
        guard !chargement else { return }
        chargement = true
        let enCours = morceauActuel?.fichier
        var lus: [Morceau] = []
        for fichier in Bibliotheque.fichiers(dans: dossier) { lus.append(await Bibliotheque.lire(fichier)) }
        morceaux = lus.sorted { ($0.artiste, $0.album, $0.titre) < ($1.artiste, $1.album, $1.titre) }
        actuel = enCours.flatMap { fichier in morceaux.firstIndex { $0.fichier == fichier } }
        chargement = false
    }

    func jouer(index: Int) {
        guard !morceaux.isEmpty else { return }
        var i = index
        if i >= morceaux.count { i = 0 }              // après le dernier, on revient au début
        if i < 0 { i = morceaux.count - 1 }
        actuel = i
        let morceau = morceaux[i]
        selection = morceau.fichier
        position = 0
        lecteur.replaceCurrentItem(with: AVPlayerItem(url: morceau.fichier))
        lecteur.play()
        pochette = nil
        Task {
            let image = await Bibliotheque.pochette(morceau.fichier)
            if actuel == i { pochette = image } // sinon un autre morceau a été lancé entre-temps
        }
    }

    func lectureOuPause() {
        guard actuel != nil else {
            let choisi = selection.flatMap { s in morceaux.firstIndex { $0.fichier == s } }
            jouer(index: choisi ?? 0)
            return
        }
        if lecteur.timeControlStatus == .paused { lecteur.play() } else { lecteur.pause() }
    }

    func suivant() { jouer(index: (actuel ?? -1) + 1) }

    func precedent() {
        // Comme dans les lecteurs habituels : après 3 secondes, « précédent » revient au début du morceau.
        if actuel != nil, position > 3 {
            lecteur.seek(to: .zero)
        } else {
            jouer(index: (actuel ?? 0) - 1)
        }
    }

    /// Va à l'endroit choisi sur la barre de progression.
    func allerA() {
        glisse = false
        guard duree > 0 else { return }
        lecteur.seek(to: CMTime(seconds: position, preferredTimescale: 600))
    }

    private func mettreAJour(_ temps: CMTime) {
        if !glisse, temps.seconds.isFinite { position = temps.seconds }
        if let d = lecteur.currentItem?.duration.seconds, d.isFinite { duree = d }
        enLecture = lecteur.timeControlStatus != .paused
    }
}

// MARK: - L'écran du lecteur

struct VueLecteur: View {
    @ObservedObject var modele: ModeleLecteur

    var body: some View {
        VStack(spacing: 0) {
            // Ligne du haut : bouton Actualiser et nombre de morceaux.
            HStack(spacing: 12) {
                Button { Task { await modele.charger() } } label: {
                    Label("Actualiser", systemImage: "arrow.clockwise")
                }
                .buttonStyle(StyleNeon())
                .disabled(modele.chargement)
                Text(modele.etat).foregroundStyle(Theme.texteDoux)
                Spacer()
            }
            .padding(.horizontal, 12)
            .padding(.vertical, 10)

            enTete
            ScrollView {
                LazyVStack(spacing: 0) {
                    ForEach(Array(modele.morceaux.enumerated()), id: \.element.id) { index, morceau in
                        ligne(morceau, index: index)
                    }
                }
            }
            .background(Theme.fond)

            panneauLecture
        }
        .background(Theme.fond)
    }

    // Les titres des colonnes, en rose.
    private var enTete: some View {
        HStack(spacing: 0) {
            colonne("TITRE").frame(maxWidth: .infinity, alignment: .leading)
            colonne("ARTISTE").frame(width: 170, alignment: .leading)
            colonne("ALBUM").frame(width: 170, alignment: .leading)
            colonne("DURÉE").frame(width: 70, alignment: .trailing)
        }
        .padding(.horizontal, 8)
        .frame(height: 28)
        .background(Theme.fondCarte)
    }

    private func colonne(_ titre: String) -> some View {
        Text(titre).font(.system(size: 11, weight: .bold)).foregroundStyle(Theme.rose).padding(.horizontal, 8)
    }

    /// Une ligne de la liste. Sélectionnée : dégradé. En cours de lecture : cyan avec un ♪.
    private func ligne(_ m: Morceau, index: Int) -> some View {
        let joue = index == modele.actuel
        let choisie = m.fichier == modele.selection
        return HStack(spacing: 0) {
            Text(joue ? "♪  \(m.titre)" : m.titre)
                .fontWeight(joue ? .bold : .regular)
                .foregroundStyle(joue ? Theme.cyan : Theme.texte)
                .frame(maxWidth: .infinity, alignment: .leading)
            Text(m.artiste).foregroundStyle(joue ? Theme.cyan : Theme.texteDoux).frame(width: 170, alignment: .leading)
            Text(m.album).foregroundStyle(joue ? Theme.cyan : Theme.texteDoux).frame(width: 170, alignment: .leading)
            Text(Bibliotheque.texte(m.duree)).foregroundStyle(joue ? Theme.cyan : Theme.texteDoux)
                .frame(width: 70, alignment: .trailing)
        }
        .font(.system(size: 13))
        .lineLimit(1)
        .padding(.horizontal, 16)
        .frame(height: 30)
        .background {
            ZStack {
                (index % 2 == 0 ? Theme.fond : Theme.ligne)
                if choisie { Theme.degrade.opacity(0.43) }
            }
        }
        .contentShape(Rectangle())
        .onTapGesture(count: 2) { modele.jouer(index: index) }  // double-clic : on joue
        .onTapGesture { modele.selection = m.fichier }           // simple clic : on sélectionne
    }

    // Le panneau du bas : pochette | titre, artiste, progression | boutons et volume.
    private var panneauLecture: some View {
        HStack(spacing: 16) {
            Group {
                if let image = modele.pochette ?? Theme.logo {
                    Image(nsImage: image).resizable().aspectRatio(contentMode: .fit)
                } else {
                    Theme.fondCarte
                }
            }
            .frame(width: 96, height: 96)

            VStack(alignment: .leading, spacing: 6) {
                Text(modele.morceauActuel?.titre ?? "Aucun morceau")
                    .font(.system(size: 16, weight: .bold)).foregroundStyle(Theme.texte).lineLimit(1)
                Text(sousTitre).font(.system(size: 13)).foregroundStyle(Theme.cyan).lineLimit(1)
                HStack(spacing: 8) {
                    BarreNeon(valeur: progression, quandRelache: modele.allerA)
                    Text("\(Bibliotheque.texte(modele.position)) / \(Bibliotheque.texte(modele.duree))")
                        .font(.system(size: 12).monospacedDigit()).foregroundStyle(Theme.texteDoux)
                }
            }

            // À droite : les 3 boutons ronds sur une ligne, et le volume en dessous.
            VStack(spacing: 8) {
                HStack(spacing: 8) {
                    Button(action: modele.precedent) { Image(systemName: "backward.end.fill") }
                        .buttonStyle(StyleNeon(diametre: 48))
                    Button(action: modele.lectureOuPause) {
                        Image(systemName: modele.enLecture ? "pause.fill" : "play.fill")
                    }
                    .buttonStyle(StyleNeon(actif: true, diametre: 60))
                    Button(action: modele.suivant) { Image(systemName: "forward.end.fill") }
                        .buttonStyle(StyleNeon(diametre: 48))
                }
                HStack(spacing: 4) {
                    Image(systemName: "speaker.wave.2.fill").foregroundStyle(Theme.cyan)
                    BarreNeon(valeur: $modele.volume).frame(width: 130)
                }
            }
        }
        .padding(16)
        .frame(height: 132)
        .background(Theme.fondCarte)
        .overlay(alignment: .top) { Rectangle().fill(Theme.degrade).frame(height: 2) }
    }

    private var sousTitre: String {
        guard let m = modele.morceauActuel else { return "Choisis un morceau dans la liste" }
        return m.album.isEmpty ? m.artiste : "\(m.artiste) — \(m.album)"
    }

    /// La position du morceau, de 0 à 1, pour la barre de progression.
    private var progression: Binding<Double> {
        Binding(
            get: { modele.duree > 0 ? modele.position / modele.duree : 0 },
            set: { valeur in
                modele.glisse = true
                modele.position = valeur * modele.duree
            })
    }
}
