# Soulcalibur-Like — Prototype de jeu de combat 3D (Unity 6)

Prototype de jeu de combat 3D à l’arme blanche développé sous **Unity 6000.6.1f1** (Universal Render Pipeline & Input System), basé sur la **version Nintendo GameCube (PAL 50 Hz)** de **Soulcalibur II** : déplacement libre en 3D (*8-Way Run*), système à quatre boutons (`A / B / K / G`), gestion des hauteurs d’attaque, projections, sorties de ring (*Ring Out*) et simulation de combat calée à **50 Hz**.

---

## Prérequis et lancement

- **Moteur** : Unity **6000.6.1f1** (module Windows Build Support pour compiler l’exécutable).
- **Git LFS** : requis pour les textures (`.png`) et les fichiers audio (`.wav`).

```powershell
git clone https://github.com/Ark-Sena/Soulcalibur-Like.git
cd Soulcalibur-Like
git lfs pull
```

1. Ouvrir le projet dans Unity Hub avec **Unity 6000.6.1f1**.
2. Ouvrir la scène `Assets/_Game/Scenes/MainMenu.unity`.
3. Lancer le **Play Mode** pour accéder aux quatre modes de jeu.
4. Pour générer un exécutable Windows x64 autonome : **File > Build Profiles > Build**.

---

## Modes de jeu

| Mode | Description |
| :--- | :--- |
| **Arcade** | Enchaînement de **5 combats** à difficulté progressive : 4 arènes tirées aléatoirement sans doublon parmi 20 arènes, puis combat final obligatoire dans **Tartaros**. Le joueur choisit son armure et affronte 5 adversaires aux coloris tous distincts, avec gestion des **Continues** et bilan final. |
| **VS CPU** | Match libre en 2 manches gagnantes contre l’IA avec **3 difficultés fixes** (*Facile*, *Normal*, *Difficile*), choix libre des deux armures et de l’arène. |
| **Versus (2P)** | Match local à deux joueurs en 2 manches gagnantes (2 manettes Xbox, clavier + manette, ou clavier partagé avec touches dédiées pour PC portable sans pavé numérique). |
| **Entraînement** | Séance libre avec mannequin configurable (*Immobile*, *Garde haute*, *Garde basse*, *Attaque*), régénération automatique des PV, compteur de combos, historique des entrées, télémétrie du dernier coup et **liste interactive des 110 techniques**. |

---

## Commandes

Les entrées sont configurées via le nouvel Input System (`Assets/_Game/Settings/Input/InputSystem_Actions.inputactions`). Les manettes Xbox sont reconnues automatiquement, y compris en cas de branchement/débranchement en cours de match.

| Action | Manette Xbox | Clavier J1 (AZERTY / QWERTY) | Clavier J2 (Fixe / Portable) |
| :--- | :---: | :---: | :---: |
| **Déplacement (8-Way Run)** | Stick gauche / Croix | `Z Q S D` / `W A S D` | `↑ ← ↓ →` |
| **Horizontale (`A`)** | `B` | `W` / `Z` | `Pavé 1` ou `U` |
| **Verticale (`B`)** | `X` | `X` | `Pavé 2` ou `I` |
| **Pied (`K`)** | `Y` | `C` | `Pavé 3` ou `O` |
| **Garde (`G`)** | `A` ou `LT` / `RT` | `V` | `Pavé 0` ou `P` |
| **Garde basse** | `Bas + G` | `S + V` | `↓ + Pavé 0 / P` |
| **Projections** | `A + G` ou `B + G` | `W + V` ou `X + V` | `1/U + 0/P` ou `2/I + 0/P` |
| **Pause / Retour** | `Start` / `B` | `Échap` | `Échap` |

- **Menus** : navigation souris, clavier et manette (`A` / `Entrée` pour valider, `B` / `Échap` pour revenir).
- **Sélection des couleurs** : grille sur 2 pages (`3 × 4`), changement de joueur via les onglets ou `LB / RB` / `Tab`.

---

## Fonctionnalités principales

### Système de combat (simulation fixe à 50 Hz)
- **Horloge de simulation fixe (`0,02 s`)** découplée de l’affichage : garantit des fenêtres d’impact, de garde et d’enchaînement identiques à 60, 120 ou 144 FPS, avec interpolation visuelle de la caméra et du squelette.
- **Hauteurs & défense** : attaques `High`, `Mid`, `Low` et `Special` ; garde haute (bloque `High`/`Mid`) et garde basse (bloque `Low` et esquive `High`).
- **États de combat** : `Hitstun` (interrompt l’attaque en cours et vide le buffer), `Blockstun` (maintient la garde active), *Counter Hit*, enchaînements/postures (*Mist*, *Relic*, *Half Moon Death*, *Full Moon Death*), coups multi-frappes, projections directionnelles (face, côtés, dos) avec fenêtre légale de **déchoppe** (`A` ou `B`), chutes, rebonds aériens (*juggles*), relevées au sol et **ukemi**.
- **Frappes simultanées** : résolution équitable sur le même tick permettant les **Double K.O.**
- **Zones d’impact sur squelette** : `FighterAttackZone` échantillonne les os et la lame du katana après la pose de l’Animator à 50 Hz et teste les volumes balayés contre les sphères corporelles adverses.
- **Ring Out** : franchissement automatique des bords ouverts (`LimitesArene`) sur tout coup non bloqué qui fait chuter, touche en l’air ou inflige un fort recul (`>= 0,92 m`, réglable dans l’Inspector), animation de chute dédiée (`Mitsurugi_SortieRing`) et caméra dédiée (`RingOutCamera`), tout en bloquant les déplacements normaux, les coups bloqués, les murs et les 3 arènes fermées (*Lakeside Cage*, *Money Pit Cage*, *Tartaros*).

### Intelligence Artificielle (`FighterAI`)
- Pilotée **exclusivement via les commandes logiques** de `FighterInput` (aucun accès privilégié aux hitboxes ni aux entrées avant le startup).
- **Machine à états tactiques** (`Neutre`, `Defense`, `Punition`, `Attaque`, `Repli`) avec délai de réaction humain réglable, reconnaissance High/Mid/Low progressive, gestion des enchaînements, projections, déchoppes, ukemi, pas latéraux et détection des bords ouverts.
- **8 profils `ScriptableObject`** (`ProfilIA`) réglables dans `Assets/_Game/Settings/IA/` (3 pour VS CPU + 5 progressifs pour Arcade) et parcours aléatoire géré par `ParcoursArcade.asset`.

### Arènes, audio et personnalisation
- **21 arènes jouables** regroupées en 16 lieux avec sélecteur de variantes (*Jour/Nuit*, *Ouverte/Cage*, *Glace/Lave/Sable*), décors animés (ondulations d’eau d’Ayutthaya, livres réactifs de la Bibliothèque, masquage dynamique des piliers/barreaux devant la caméra), 16 thèmes musicaux bouclés sans coupure (`LecteurMusiqueBoucle`) et 60 effets d’ambiance et de surfaces de pas.
- **24 coloris bicolores pour Mitsurugi** centralisés dans `CatalogueArmures.asset` (`ScriptableObject` extensible sans modifier le code) : teinte indépendante des plaques d’armure et du tissu/laçages, plus rendu métallique ciblé sur les plaques d’armure (`Gris acier`, `Bronze`, `Or impérial`, `Cuivre`) préservant les dorures natives et laissant le tissu mat.
- **Options persistantes** : VSync, limite FPS (automatiquement grisée quand la VSync est active), vibrations manette, interface responsive vérifiée du `1280×720` au `2560×1080` (ultralarge).

---

## Architecture du code (SRP)

Le projet contient **105 scripts C#** organisés par responsabilité sous `Assets/_Game/Scripts/` et **29 fichiers shaders/HLSL** sous `Assets/_Game/Shaders/` :

```text
Assets/_Game/
├── Art/             # Modèles, animations (409 clips), textures (1 658), matériaux, polices UI
├── Audio/           # Annonceur, voix, impacts, menus, 16 musiques et 60 ambiances/surfaces
├── Prefabs/         # Combattant, 21 arènes, panneaux UI (Options, Commandes, VS, CaseArmure)
├── Scenes/          # MainMenu, ModeSelection, CharacterSelection, ArenaSelection, Battle
├── Settings/        # Profils Combat, IA (8 ProfilIA + ParcoursArcade), Audio, Input, Rendering
├── Shaders/         # Shaders URP custom (armure Mitsurugi, traînée, VFX additifs, décors d'arènes, UI)
└── Scripts/
    ├── Arenas/      # Arena, BattleArenaLoader, Animations/ (23 scripts de décors animés), Kaminoi/
    ├── Audio/       # BattleAudio, FighterAudio, MenuAudio, AmbianceArene, SonsSurface, LecteurMusiqueBoucle
    ├── Battle/      # BattleManager, GameMode, ScenesJeu, EffetFinManche, FinManchePresentation
    ├── Camera/      # BattleCamera, BattleCameraState, ProtectionCamera, RingOutCamera, ParoisCamera
    ├── Characters/  # MitsurugiNativeRig (synchronisation Animator 50 Hz & interpolation de pose)
    ├── Fighters/
    │   ├── Combat/  # FighterInput, FighterCombat, FighterImpactResolver, FighterReaction,
    │   │            # FighterGuard, FighterMovement, FighterMotor, FighterProjection,
    │   │            # FighterGroundRecovery, FighterAttackZone, FighterHealth, FighterRingOut...
    │   ├── IA/      # FighterAI, ProfilIA, ParcoursArcade
    │   ├── Profils/ # FighterAttackProfile, FighterTechniqueProfile, FighterThrowProfile,
    │   │            # FighterUkemiProfile, RepertoireCoups, CatalogueArmures
    │   ├── Training/# TrainingDummy, TrainingHealthRegeneration
    │   └── Visuels/ # FighterPaletteVisual, FighterWeaponTrail, FighterImpactVfx, FighterGuardVisual,
    │                # FighterImpactVisual, FighterRecoveryVisual, FighterHaptics, FighterCombatDebug
    ├── Settings/    # ParametresJeu (PlayerPrefs : FPS, VSync, vibrations)
    └── UI/
        ├── Combat/  # InterfaceCombat, FighterHealthBar, CompteurComboUI, BattlePauseMenu,
        │            # ListeCoups, TelemetriePracticeUI, PanneauResultat
        └── Navigation/ # AccueilMenuPrincipal, TrainingSelectionMenu, CharacterSelectionMenu,
                        # GrilleArmures, CaseArmure, ArenaSelectionMenu, VueVersus,
                        # PanneauOptions, PanneauCommandes, TransitionScene, SceneNavigation...
```

---

## Limites connues et évolutions possibles

- **Personnage unique** : seul Mitsurugi est jouable (avec 24 coloris bicolores et 110 techniques).
- **Mécaniques non intégrées dans ce prototype** : *Guard Impact* générique (`6G`/`3G`), *Soul Charge*, mort subite en cas de double élimination sur manche décisive (actuellement gérée en égalité), mode *Extra* des Cryptes.
- **Améliorations envisagées** : ajout d’un second combattant, système complet de *Guard Impact*, séquences d’introduction caméra par arène (Timeline / Cinemachine).

---

## Crédits et cadre pédagogique

Projet étudiant réalisé dans un cadre **strictement universitaire, pédagogique et non commercial**.

### Œuvre et ressources de référence
Ce prototype s’appuie sur la **version Nintendo GameCube (édition européenne PAL 50 Hz, 2003)** de ***Soulcalibur II***, développé par **Project Soul** et édité par **Namco** (**Bandai Namco Entertainment**).

Les éléments visuels et sonores de référence utilisés à des fins d’étude et d’intégration moteur (modèle, textures et animations de Mitsurugi, décors d’arènes, thèmes musicaux, voix d’annonceur, bruitages et éléments d’interface) restent la propriété exclusive de **Bandai Namco Entertainment / Project Soul** et de leurs ayants droit respectifs. Ce choix technique permet d’étudier et de reproduire fidèlement le rythme, les timings à 50 Hz et la lisibilité d’un jeu de combat 3D de référence.

### Travail réalisé dans Unity
L’ensemble du jeu côté moteur a été conçu et développé sous **Unity 6000.6.1f1 (URP)** pour ce projet :
- **Architecture C# (105 scripts, principe SRP)** : moteur de combat à horloge fixe 50 Hz, hitboxes suivies sur squelette, gardes `High/Mid/Low/Special`, projections/déchoppes, chutes/ukemi, frappes simultanées (*Double K.O.*) et gestion unifiée des *Ring Outs*.
- **Intelligence Artificielle & Modes de jeu** : IA tactique sans triche (`FighterAI` + 8 profils `ScriptableObject`), mode **Arcade** progressif (5 combats, tirage aléatoire + finale sur *Tartaros*), **VS CPU**, **Versus 2P** et **Entraînement** instrumenté.
- **Caméra, Shaders & Présentation** : caméra de combat 50 Hz (`BattleCamera`, protection en cage, `RingOutCamera`), **29 shaders/HLSL URP** (dont recoloration bicolore des 24 armures et rendu métallique sélectif des plaques), lecture audio synchronisée DSP avec boucles sans coupure et interfaces responsives multi-périphériques (manette Xbox, clavier fixe/portable et souris).
