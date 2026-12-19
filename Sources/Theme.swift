import AppKit
import SwiftUI

/// Le thème « néon » de l'appli : une nuit violette, un dégradé rose et bleu,
/// façon coucher de soleil rétro des années 80. Mêmes couleurs que la version Windows.
enum Theme {
    static let fond = Color(red: 18 / 255, green: 10 / 255, blue: 31 / 255)
    static let fondCarte = Color(red: 30 / 255, green: 17 / 255, blue: 50 / 255)
    static let ligne = Color(red: 24 / 255, green: 14 / 255, blue: 41 / 255)
    static let piste = Color(red: 52 / 255, green: 36 / 255, blue: 82 / 255)
    static let rose = Color(red: 1, green: 46 / 255, blue: 151 / 255)
    static let violet = Color(red: 138 / 255, green: 43 / 255, blue: 226 / 255)
    static let cyan = Color(red: 0, green: 212 / 255, blue: 1)
    static let texte = Color(red: 245 / 255, green: 240 / 255, blue: 1)
    static let texteDoux = Color(red: 185 / 255, green: 168 / 255, blue: 217 / 255)
    static let tubeNeon = Color(red: 1, green: 214 / 255, blue: 236 / 255)
    static let noirPalmier = Color(red: 8 / 255, green: 4 / 255, blue: 16 / 255)

    /// Le dégradé rose → violet → bleu, de gauche à droite.
    static let degrade = LinearGradient(colors: [rose, violet, cyan], startPoint: .leading, endPoint: .trailing)

    /// Le logo de l'appli (chat au casque), rangé dans les ressources de l'appli.
    static let logo: NSImage? = Bundle.main.url(forResource: "logo", withExtension: "png")
        .flatMap { NSImage(contentsOf: $0) }
}

// MARK: - Bandeau du haut

/// Le bandeau : coucher de soleil néon, palmiers, logo, titre, et ce qu'on met à droite (les onglets).
struct Banniere<Droite: View>: View {
    let titre: String
    @ViewBuilder var droite: Droite

    var body: some View {
        ZStack {
            Canvas { contexte, taille in Self.dessinerCiel(contexte, taille) }
            HStack(spacing: 14) {
                if let logo = Theme.logo {
                    Image(nsImage: logo).resizable().interpolation(.high).frame(width: 72, height: 72)
                }
                TexteNeon(texte: titre, taille: 27)
                Spacer(minLength: 12)
                droite
            }
            .padding(.horizontal, 16)
        }
        .frame(height: 92)
    }

    static func dessinerCiel(_ ctx: GraphicsContext, _ taille: CGSize) {
        let zone = CGRect(origin: .zero, size: taille)
        let (l, h) = (taille.width, taille.height)

        // 1. Le grand dégradé rose → violet → bleu.
        ctx.fill(Path(zone), with: .linearGradient(
            Gradient(colors: [Theme.rose, Theme.violet, Theme.cyan]),
            startPoint: .zero, endPoint: CGPoint(x: l, y: 0)))

        // 2. On assombrit vers le bas, comme le ciel à la tombée de la nuit.
        ctx.fill(Path(zone), with: .linearGradient(
            Gradient(colors: [Theme.fond.opacity(0.04), Theme.fond.opacity(0.82)]),
            startPoint: .zero, endPoint: CGPoint(x: 0, y: h)))

        // 3. Les bandes horizontales des soleils rétro, de plus en plus épaisses vers le bas.
        var y = h / 2
        var i: CGFloat = 0
        while y < h {
            let epaisseur = 1 + i
            ctx.fill(Path(CGRect(x: 0, y: y, width: l, height: epaisseur)), with: .color(Theme.fond.opacity(0.27)))
            y += epaisseur + max(3, 9 - i)
            i += 1
        }

        // 4. Les silhouettes de palmiers noirs.
        palmier(ctx, pied: l * 0.52, sol: h + 4, hauteur: h * 0.87, penche: 14, echelle: 1.0)
        palmier(ctx, pied: l * 0.59, sol: h + 4, hauteur: h * 0.67, penche: -10, echelle: 0.8)
        palmier(ctx, pied: l * 0.985, sol: h + 4, hauteur: h * 0.98, penche: -12, echelle: 1.1)

        // 5. Un trait néon tout en bas.
        ctx.fill(Path(CGRect(x: 0, y: h - 2, width: l, height: 2)), with: .linearGradient(
            Gradient(colors: [Theme.rose, Theme.violet, Theme.cyan]),
            startPoint: .zero, endPoint: CGPoint(x: l, y: 0)))
    }

    /// Un point d'une courbe de Bézier (une courbe douce définie par 3 points).
    private static func bezier(_ a: CGPoint, _ b: CGPoint, _ c: CGPoint, _ t: CGFloat) -> CGPoint {
        CGPoint(x: (1 - t) * (1 - t) * a.x + 2 * (1 - t) * t * b.x + t * t * c.x,
                y: (1 - t) * (1 - t) * a.y + 2 * (1 - t) * t * b.y + t * t * c.y)
    }

    /// La silhouette d'un palmier : tronc courbé qui s'affine, palmes qui retombent, noix de coco.
    /// (Même dessin que la version Windows.)
    private static func palmier(_ ctx: GraphicsContext, pied: CGFloat, sol: CGFloat,
                                hauteur: CGFloat, penche: CGFloat, echelle s: CGFloat) {
        let noir = GraphicsContext.Shading.color(Theme.noirPalmier)
        let basTronc = CGPoint(x: pied, y: sol)
        let sommet = CGPoint(x: pied + penche, y: sol - hauteur)
        let courbe = CGPoint(x: pied - penche * 0.35, y: sol - hauteur * 0.55)

        // Le tronc : des petits disques le long de la courbe, de plus en plus petits.
        for k in 0...40 {
            let t = CGFloat(k) / 40
            let p = bezier(basTronc, courbe, sommet, t)
            let r = (4.2 - 2 * t) * s
            ctx.fill(Path(ellipseIn: CGRect(x: p.x - r, y: p.y - r, width: r * 2, height: r * 2)), with: noir)
        }

        // Les palmes : une feuille en forme de croissant dans chaque direction.
        let palmes: [(CGFloat, CGFloat)] = [(-165, 1), (-130, 0.9), (-100, 0.75), (-70, 0.8), (-35, 0.95),
                                            (5, 1), (175, 0.95), (35, 0.7), (145, 0.7)]
        for (angle, longueur) in palmes {
            let a = angle * .pi / 180
            let lg = 46 * s * longueur
            let bout = CGPoint(x: sommet.x + cos(a) * lg,
                               y: sommet.y + sin(a) * lg * 0.55 + 16 * s * longueur * (1 - abs(sin(a)) * 0.6))
            let milieu = CGPoint(x: (sommet.x + bout.x) / 2, y: (sommet.y + bout.y) / 2)
            let (dx, dy) = (bout.x - sommet.x, bout.y - sommet.y)
            let n = max(1, (dx * dx + dy * dy).squareRoot())
            var (nx, ny) = (-dy / n, dx / n)
            if ny > 0 { (nx, ny) = (-nx, -ny) } // la feuille se bombe vers le haut
            let dessus = CGPoint(x: milieu.x + nx * 9 * s * longueur, y: milieu.y + ny * 9 * s * longueur)
            let dessous = CGPoint(x: milieu.x + nx * 2 * s * longueur, y: milieu.y + ny * 2 * s * longueur)
            var feuille = Path()
            feuille.move(to: sommet)
            for k in 1...20 { feuille.addLine(to: bezier(sommet, dessus, bout, CGFloat(k) / 20)) }
            for k in 1...20 { feuille.addLine(to: bezier(bout, dessous, sommet, CGFloat(k) / 20)) }
            feuille.closeSubpath()
            ctx.fill(feuille, with: noir)
        }

        // Trois noix de coco sous les palmes.
        for (ox, oy) in [(-3.0, 3.0), (2.0, 4.0), (0.0, 6.0)] as [(CGFloat, CGFloat)] {
            let r = 2.6 * s
            ctx.fill(Path(ellipseIn: CGRect(x: sommet.x + ox * s - r, y: sommet.y + oy * s - r,
                                            width: r * 2, height: r * 2)), with: noir)
        }
    }
}

/// Un texte écrit comme un tube néon : police ronde Pacifico, rose très clair, avec un halo rose.
struct TexteNeon: View {
    let texte: String
    let taille: CGFloat

    var body: some View {
        Text(texte)
            .font(.custom("Pacifico", size: taille))
            .foregroundStyle(Theme.tubeNeon)
            .shadow(color: Theme.rose, radius: 1)
            .shadow(color: Theme.rose.opacity(0.9), radius: 4)
            .shadow(color: Theme.rose.opacity(0.6), radius: 10)
            .lineLimit(1)
            .fixedSize()
    }
}

// MARK: - Boutons néon

/// Le style des boutons néon : une pilule (ou un cercle si `diametre` est donné).
/// Tout est dessiné ici : la forme ronde, le dégradé, le contour et le texte.
/// Rien de carré n'est ajouté par le système.
struct StyleNeon: ButtonStyle {
    var actif = false          // rempli du dégradé (bouton principal, ou onglet sélectionné)
    var diametre: CGFloat?     // si donné : bouton tout rond de cette taille

    func makeBody(configuration: Configuration) -> some View {
        Contenu(configuration: configuration, actif: actif, diametre: diametre)
    }

    private struct Contenu: View {
        let configuration: ButtonStyleConfiguration
        let actif: Bool
        let diametre: CGFloat?
        @Environment(\.isEnabled) private var disponible
        @State private var survol = false

        var body: some View {
            configuration.label
                .font(.system(size: diametre.map { $0 > 50 ? 20 : 15 } ?? 13, weight: .bold))
                .foregroundStyle(disponible ? Theme.texte : Theme.texteDoux)
                .padding(.horizontal, diametre == nil ? 18 : 0)
                .frame(width: diametre, height: diametre ?? 36)
                .background {
                    if actif || survol {
                        Capsule().fill(Theme.degrade).opacity(actif ? 0.92 : 0.35)
                    } else {
                        Capsule().fill(Theme.fondCarte.opacity(0.6))
                    }
                }
                .overlay { Capsule().strokeBorder(Theme.degrade, lineWidth: 1.5) }
                .contentShape(Capsule())
                .opacity(disponible ? 1 : 0.5)
                .scaleEffect(configuration.isPressed ? 0.95 : 1)
                .animation(.easeOut(duration: 0.12), value: survol)
                .onHover { survol = $0 }
        }
    }
}

// MARK: - Barre néon

/// Une barre néon : progression du morceau, volume, ou téléchargement (en lecture seule).
/// `valeur` va de 0 à 1.
struct BarreNeon: View {
    @Binding var valeur: Double
    var lectureSeule = false
    var quandRelache: (() -> Void)?
    @State private var glisse = false

    private let marge: CGFloat = 10

    var body: some View {
        GeometryReader { geo in
            let largeur = max(1, geo.size.width - 2 * marge)
            let v = min(max(valeur, 0), 1)
            let milieu = geo.size.height / 2
            ZStack(alignment: .leading) {
                Capsule().fill(Theme.piste)
                    .frame(width: largeur, height: 6)
                Capsule().fill(Theme.degrade)
                    .frame(width: largeur * v, height: 6)
            }
            .padding(.leading, marge)
            .frame(width: geo.size.width, height: geo.size.height, alignment: .leading)
            .overlay {
                if !lectureSeule {
                    // Le bouton rond, avec un halo qui grossit pendant qu'on le fait glisser.
                    Circle().fill(Theme.rose.opacity(0.32))
                        .frame(width: glisse ? 22 : 18, height: glisse ? 22 : 18)
                        .position(x: marge + largeur * v, y: milieu)
                    Circle().fill(Theme.texte)
                        .frame(width: 12, height: 12)
                        .position(x: marge + largeur * v, y: milieu)
                }
            }
            .contentShape(Rectangle())
            .gesture(
                DragGesture(minimumDistance: 0)
                    .onChanged { geste in
                        glisse = true
                        valeur = min(max((geste.location.x - marge) / largeur, 0), 1)
                    }
                    .onEnded { _ in
                        glisse = false
                        quandRelache?()
                    }
            )
            .allowsHitTesting(!lectureSeule)
        }
        .frame(height: 24)
    }
}
