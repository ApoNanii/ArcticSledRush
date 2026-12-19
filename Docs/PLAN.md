# PLAN DE PRODUCTION — ARCTIC SLED RUSH

## 1. Vue d'ensemble
- **Titre :** Arctic Sled Rush
- **Genre :** Endless Runner / Descente arcade 3D en luge (type Sled Surfers)
- **Moteur :** Unity 6000.7.1f1 (URP 17.x, C#, Input System, TextMeshPro, Cinemachine)
- **Pipeline 3D :** Blender 5.3.1 headless (`blender -b -P script.py`) -> FBX vers `Unity/Assets/Models/`
- **Pipeline 2D :** Nano Banana (`image-generator`) -> PNG HD vers `Unity/Assets/Art2D/`
- **Audio :** Synthèse procédurale Python (WAV/OGG CC0) + AudioMixer Unity avec ducking
- **Backend & Hébergement :** Cloudflare Pages (`/Deploy`) + Cloudflare Pages Functions (`/functions/api/*`) + Cloudflare KV
- **Plateformes cibles :** WebGL (PC, mobile, tablette responsive) + configurations Android (APK/AAB) et iOS (Xcode) prêtes à compiler.

## 2. Architecture du projet (`/ArcticSledRush`)
```
/ArcticSledRush
├── Docs/
│   ├── PLAN.md
│   ├── ART_BIBLE.md
│   ├── DECISIONS.md
│   ├── PROMPTS_NANOBANANA.md
│   ├── CREDITS.md
│   └── QA_REPORT.md
├── Tools/
│   ├── Blender/              # Scripts Python bpy par famille + rendus de contrôle
│   ├── Audio/                # Générateur procédural de musiques et SFX (CC0)
│   └── QA/                   # Scripts de validation et tests multi-résolutions
├── Assets2D/                 # Originaux HD générés par Nano Banana
├── Unity/
│   └── Assets/
│       ├── Art2D/            # Sprites, textures, skyboxes, icônes importés
│       ├── Audio/            # Musiques et SFX
│       ├── Data/             # ScriptableObjects (Skins, Luges, Pouvoirs, Biomes, Niveaux, Motifs)
│       ├── Editor/           # BuildScript.cs, ProjectSetup.cs, WebOptimizer.cs
│       ├── Materials/        # Matériaux URP + atlas
│       ├── Models/           # FBX exportés par Blender
│       ├── Prefabs/          # Joueur, obstacles, segments, collectibles, VFX
│       ├── Scenes/           # Main.unity (Bootstrap + Menu 3D + Jeu sans rechargement lourd)
│       ├── Scripts/
│       │   ├── Core/         # GameManager, PoolManager, ResolutionManager, SaveSystem, Localization
│       │   ├── Gameplay/     # SledController, TrackGenerator, ObstaclePattern, PowerUpSystem, TrickSystem
│       │   ├── UI/           # UIManager, AdaptiveLayout, HUDController, ShopUI, LeaderboardUI, TutorialUI
│       │   ├── Audio/        # AudioManager, DynamicSledAudio
│       │   ├── Services/     # LeaderboardService (Cloudflare API + file hors-ligne)
│       │   └── Data/         # Définitions ScriptableObjects
│       └── WebGLTemplates/
│           └── ArcticResponsive/
├── Deploy/                   # Build WebGL prêt à glisser-déposer + _headers + manifest.json
├── functions/
│   └── api/
│       ├── score.js          # POST /api/score
│       └── leaderboard.js    # GET /api/leaderboard
├── wrangler.toml
└── LISEZMOI.md
```

## 3. Plan détaillé par phase

### Phase 1 : Plan, bible artistique, structure et décisions
- Créer l'arborescence `/ArcticSledRush`.
- Rédiger `PLAN.md`, `ART_BIBLE.md`, `DECISIONS.md`, `CREDITS.md`, `PROMPTS_NANOBANANA.md`.
- Initialiser le projet Unity 6000.7.1f1 URP dans `/ArcticSledRush/Unity`.

### Phase 2 : Assets 3D Blender et rendus de contrôle
- Créer une bibliothèque commune `/Tools/Blender/common_utils.py` (palette atlas, normalisation origine au sol, axes Unity, tri-count check, export FBX, rendu de contrôle EEVEE/Workbench).
- Scripts par famille :
  1. `gen_characters_sleds.py` : Pingouin mascotte riggé + 8 animations (glisse, virage G/D, saut, figure, atterrissage, chute, victoire, idle), 8 luges/bouées, 6 accessoires, 8 variantes de skins.
  2. `gen_vehicles_obstacles.py` : 4 voitures, bus, camion, ambulance, camionnette, taxi, chasse-neige, moto-neige, arbres, rochers, bonhomme de neige, barrières, panneaux, abribus, lampadaire, cabane, rampes, tremplins, rails, glaçons, pics de glace.
  3. `gen_biomes_decor.py` : Décors des 5 biomes (Ville, Forêt, Montagne, Village de Noël, Glace).
  4. `gen_collectibles_track.py` : Pièce, grosse pièce, cadeau mystère, étoile, gemme, icônes de pouvoirs + 8 modules de piste assemblables sans couture (droit, virage G/D, bosse, creux, demi-tube, entrée/sortie tunnel).
- Exécuter chaque script en headless, vérifier les budgets polygones et les rendus de contrôle.

### Phase 3 : Images Nano Banana et import Unity
- Générer les visuels HD cohérents avec `ART_BIBLE.md` : icône 1024x1024, logo glacé, 5 skyboxes panoramiques, textures de piste/matériaux, icônes UI, boutons/cadres 9-slice, fonds de menu, sprites de particules, cartes boutique, visuels store.
- Documenter tous les prompts dans `/Docs/PROMPTS_NANOBANANA.md`.
- Importer dans `Unity/Assets/Art2D/` avec `AssetPostprocessor` (Sprite, 9-slice, mipmaps, anisotropie, compression WebGL/mobile).

### Phase 4 : Prototype jouable gris + résolution adaptative
- Implémenter `ResolutionManager`, `SafeAreaFitter`, `AdaptiveCameraFramer`, `AdaptiveCanvasController` (portrait/paysage, DPR plafonné, résolution dynamique 50-58 FPS, zéro déformation).
- Implémenter `SledController` (20 -> 55 m/s, tactile normalisé en % de largeur, clavier/souris, drift, inclinaison, sauts).
- Implémenter `PoolManager` (zéro allocation GC dans `Update`) et `TrackGenerator` (piste infinie + 40 motifs d'obstacles validés avec chemin franchissable garanti).
- Tester et compiler sans erreur via Unity batchmode.

### Phase 5 : Intégration des vrais assets, biomes, pouvoirs, figures et collectibles
- Relier tous les modèles FBX Blender, matériaux atlas URP, skyboxes et particules.
- Implémenter les 5 biomes enchaînés avec transitions douces (ciel, fog, lumière, obstacles, événement Noël).
- Implémenter les 20 niveaux (objectifs variés + barre verticale %) + mode Infini.
- Implémenter les 7 pouvoirs (8s, améliorables), figures en l'air (flip, backflip, vrille, grab), rails de glisse, frôlements, combos, difficulté adaptative.

### Phase 6 : UI adaptative, boutique, missions, sauvegarde, tutoriel et audio
- Construire tous les écrans (Chargement, Menu 3D, Niveaux, HUD minimaliste, Pause, Fin de partie + Revivre en pièces, Boutique avec preview 3D tournante, Missions quotidiennes/hebdo + cadeau quotidien + série de connexion, Classement, Paramètres FR/EN, Tutoriel 20s, Écran debug caché).
- Sauvegarde locale JSON chiffrée (`SaveSystem`) + localisation FR/EN complète.
- Générer toutes les boucles musicales (menu + 5 biomes) et tous les SFX procéduraux CC0, configurer `AudioManager` avec mixeur, ducking et déblocage au premier tap.

### Phase 7 : Classement Cloudflare, build WebGL, optimisation et QA
- Implémenter `/functions/api/score.js` et `/functions/api/leaderboard.js` (Cloudflare Pages Functions + KV, onglets Aujourd'hui / Cette semaine / Tous les temps, validation de format).
- Créer le template WebGL `ArcticResponsive` (`viewport-fit=cover`, `100dvh`, manifest PWA, plein écran, détection WebGL, fond bleu ciel).
- Implémenter `/Unity/Assets/Editor/BuildScript.cs` et `WebOptimizer.cs` (Brotli, stripping, fichiers < 25 Mo, configs Android/iOS).
- Compiler le build WebGL dans `/Deploy`, vérifier les tailles (< 25 Mo), exécuter les tests QA multi-résolutions (les 11 résolutions demandées + redimensionnement/rotation) via serveur local + navigateur, rédiger `/Docs/QA_REPORT.md`.

### Phase 8 : Déploiement, LISEZMOI et résumé final
- Configurer `wrangler.toml`, `_headers`, `LISEZMOI.md` complet en français.
- Vérification finale de tous les livrables et rédaction du résumé final.
