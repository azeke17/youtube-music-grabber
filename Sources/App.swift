import SwiftUI

@MainActor
final class Model: ObservableObject {
    @Published var link = ""
    @Published var format = Format(rawValue: UserDefaults.standard.string(forKey: "format") ?? "") ?? .m4a {
        didSet { UserDefaults.standard.set(format.rawValue, forKey: "format") }
    }
    @Published var progress = 0.0
    @Published var busy = false
    @Published var status = "Collez le lien d'une vidéo YouTube."
    @Published var file: URL?

    private let engine = Engine(resources: Bundle.main.resourceURL!)
    private let music = FileManager.default.urls(for: .musicDirectory, in: .userDomainMask)[0]

    func start() {
        guard !busy else { return }
        guard let url = Engine.youTubeURL(link) else {
            status = "Ce n'est pas un lien YouTube valide."
            return
        }
        busy = true
        progress = 0
        file = nil
        status = "Téléchargement en cours…"
        let chosen = format
        Task {
            do {
                let result = try await engine.download(url, as: chosen, to: music) { value in
                    Task { @MainActor in
                        self.progress = value
                        if value >= 1, chosen != .m4a, self.busy, self.file == nil {
                            self.status = "Conversion en cours…"
                        }
                    }
                }
                file = result
                progress = 1
                status = "Enregistré dans Musique : \(result.lastPathComponent)"
            } catch is CancellationError {
                progress = 0
                status = "Téléchargement annulé."
            } catch {
                progress = 0
                status = error.localizedDescription
            }
            busy = false
        }
    }

    func cancel() { engine.cancel() }
}

/// Les deux pages de l'appli.
enum Page { case lecteur, telecharger }

struct ContentView: View {
    @StateObject private var model = Model()
    @StateObject private var lecteur = ModeleLecteur()
    @State private var page = Page.lecteur

    var body: some View {
        VStack(spacing: 0) {
            // Le bandeau néon du haut, avec les deux boutons d'onglet à droite.
            Banniere(titre: "YouTube Music Grabber") {
                HStack(spacing: 10) {
                    Button { page = .lecteur } label: { Label("Lecteur", systemImage: "music.note") }
                        .buttonStyle(StyleNeon(actif: page == .lecteur))
                    Button { page = .telecharger } label: { Label("Télécharger", systemImage: "arrow.down") }
                        .buttonStyle(StyleNeon(actif: page == .telecharger))
                }
            }
            switch page {
            case .lecteur: VueLecteur(modele: lecteur)
            case .telecharger: VueTelecharger(model: model)
            }
        }
        .frame(minWidth: 640, maxWidth: .infinity, minHeight: 420, maxHeight: .infinity)
        .background(Theme.fond)
        .preferredColorScheme(.dark)
        .task { await lecteur.charger() }
        // Un morceau téléchargé apparaît tout de suite dans le lecteur.
        .onChange(of: model.file) { Task { await lecteur.charger() } }
    }
}

/// La page Télécharger : le téléchargement YouTube d'origine, en style néon.
struct VueTelecharger: View {
    @ObservedObject var model: Model

    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            Text("Télécharger depuis YouTube")
                .font(.system(size: 22, weight: .bold).italic())
                .foregroundStyle(Theme.rose)
            HStack(spacing: 12) {
                TextField("https://www.youtube.com/watch?v=…", text: $model.link)
                    .textFieldStyle(.plain)
                    .font(.system(size: 14))
                    .foregroundStyle(Theme.texte)
                    .padding(.horizontal, 14)
                    .frame(height: 36)
                    .background(Capsule().fill(Theme.fondCarte))
                    .overlay(Capsule().strokeBorder(Theme.degrade, lineWidth: 1))
                    .onSubmit(model.start)
                    .disabled(model.busy)
                if model.busy {
                    Button("Annuler", action: model.cancel).buttonStyle(StyleNeon())
                } else {
                    Button("Télécharger", action: model.start)
                        .buttonStyle(StyleNeon(actif: true))
                        .keyboardShortcut(.defaultAction)
                        .disabled(model.link.isEmpty)
                }
            }
            // Le choix du format : une pilule néon par format, celle choisie est allumée.
            HStack(spacing: 8) {
                ForEach(Format.allCases) { choix in
                    Button(choix.label) { model.format = choix }
                        .buttonStyle(StyleNeon(actif: model.format == choix))
                }
            }
            .disabled(model.busy)
            BarreNeon(valeur: .constant(model.progress), lectureSeule: true)
            HStack(alignment: .top) {
                Text(model.status)
                    .font(.callout)
                    .foregroundStyle(Theme.texteDoux)
                    .lineLimit(3)
                    .textSelection(.enabled)
                Spacer()
                if let file = model.file {
                    Button("Afficher dans le Finder") {
                        NSWorkspace.shared.activateFileViewerSelecting([file])
                    }
                    .buttonStyle(StyleNeon())
                }
            }
            Spacer()
        }
        .padding(20)
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
        .background(Theme.fond)
    }
}

final class AppDelegate: NSObject, NSApplicationDelegate {
    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { true }
}

@main
struct YouTubeMusicGrabberApp: App {
    @NSApplicationDelegateAdaptor(AppDelegate.self) private var delegate

    var body: some Scene {
        Window("YouTube Music Grabber", id: "main") { ContentView() }
            .defaultSize(width: 820, height: 560)
            .windowResizability(.contentMinSize)
    }
}
