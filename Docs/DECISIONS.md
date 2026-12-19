# JOURNAL DES DÉCISIONS — ARCTIC SLED RUSH

Ce document consigne tous les choix techniques, artistiques et d'architecture pris de manière autonome durant la production.

## 1. Environnement et moteur
- **Dossier racine :** `C:\Users\Metin\.gemini\antigravity\scratch\ArcticSledRush` (répertoire par défaut des projets scratch, autonome et propre).
- **Version Unity :** Unity `6000.7.1f1` (seule version LTS installée localement, avec modules `WebGLSupport`, `AndroidPlayer` et `windowsstandalonesupport` déjà présents).
- **Template Unity :** `com.unity.template.urp-blank-17.3.2.tgz` (URP natif Unity 6, léger et propre).
- **Version Blender :** Blender `5.3.1` installé localement, piloté exclusivement en mode headless (`blender -b -P script.py`).
- **Python :** Utilisation du Python intégré de Blender (`C:\Program Files\Blender Foundation\Blender 5.3\5.3\python\bin\python.exe`) pour tous les scripts utilitaires (génération audio procédurale WAV/OGG, outils QA) afin de ne dépendre d'aucune installation externe.

## 2. Architecture Unity et scène
- **Scène unique (`Main.unity`) :** Le chargement initial, le menu 3D (pingouin animé sur sa luge), la boutique 3D, le jeu et les écrans de fin vivent dans une scène unique avec caméra Cinemachine qui transitionne instantanément entre la pose menu et la caméra de poursuite. Avantages : zéro temps de chargement entre parties (« encore une partie » en < 0,1 s), zéro pic mémoire en WebGL, préchargement complet au démarrage.
- **Système de données :** `ScriptableObject` pour toutes les configurations (skins, luges, accessoires, pouvoirs, biomes, 20 niveaux, courbe de vitesse, 40 motifs d'obstacles). Création automatisée par script Editor (`ArcticProjectBuilder.cs`) pour reproductibilité totale.
- **UI :** uGUI (`Canvas` + `CanvasScaler` + `TextMeshPro` SDF) avec composants personnalisés `AdaptiveCanvasController`, `SafeAreaFitter` et `AdaptiveGridController` pour garantir un support parfait du portrait, du paysage, des encoches mobiles et des tablettes/ultrawide.

## 3. Pipeline 3D Blender
- **Atlas matériaux :** Une texture palette couleur unifiée (`palette_arctic.png`, 256x256, couleurs de la bible artistique) partagée par tous les modèles via UV-mapping par face. Résultat : 1 seul matériau principal URP pour presque toute la scène -> draw calls minimes et GPU instancing maximal.
- **Animations du pingouin :** Exportées en FBX avec armature légère (7 os : Root, Torso, Head, WingL, WingR, FootL, FootR) et 9 clips d'animation (Glide, TurnLeft, TurnRight, Jump, TrickFlip, Land, Crash, Victory, MenuIdle), doublées d'une inclinaison/squash-and-stretch procédurale fluide dans Unity pour un ressenti ultra-réactif.
- **LOD :** Niveaux de détail simples générés automatiquement dans les scripts Blender (`_LOD0`, `_LOD1`) pour les objets répétés (arbres, bâtiments, véhicules).

## 4. Pipeline 2D Nano Banana
- **Génération ciblée haute qualité :** Utilisation du sous-agent `image-generator` (Nano Banana) pour produire l'ensemble des visuels clés (icône 1024x1024, logo, 5 skyboxes, textures PBR/toon, planches d'icônes UI, boutons/cadres 9-slice, fond de menu, sprites de particules, illustrations boutique, captures/bannière store).
- **Découpage propre :** Lorsque plusieurs petites icônes ou cartes sont générées en planche cohérente, un script Python PIL/Blender découpe proprement chaque sprite individuel à >= 256x256 px avec canal alpha propre, pour garantir une cohérence absolue de style et de trait.

## 5. Audio (100 % gratuit / CC0)
- **Génération procédurale :** Tous les morceaux de musique (Menu + 5 Biomes, boucles sans couture) et les 16 effets sonores sont synthétisés localement par un script Python dédié (`/Tools/Audio/generate_audio.py`) en PCM 16-bit 44.1 kHz (WAV importé puis compressé Vorbis/AAC dans Unity). Avantage : 100 % libre de droits (CC0), zéro dépendance réseau, cohérence musicale festive (cloches, marimba, basse rebondissante, synthé hivernal).

## 6. Sauvegarde et Classement Cloudflare
- **Sauvegarde locale :** JSON sérialisé + chiffrement XOR/Base64 + checksum SHA-256 léger stocké dans `PlayerPrefs` (compatible WebGL IndexedDB, Android et iOS).
- **Backend Cloudflare :** Pages Functions (`/functions/api/score.js` et `/functions/api/leaderboard.js`) adossées à un namespace KV nommé `LEADERBOARD_KV` (binding dans `wrangler.toml`). Clés partitionnées par période (`alltime`, `week:YYYY-Www`, `day:YYYY-MM-DD`) pour servir les onglets Aujourd'hui / Cette semaine / Tous les temps en O(1) lecture KV.
- **Mode hors-ligne :** Les scores sont mis en file d'attente locale si l'API est injoignable et synchronisés automatiquement dès le retour de la connexion.

## 7. Build WebGL & Plateformes mobiles
- **Compression WebGL :** Brotli avec `Decompression Fallback` désactivé et en-têtes `_headers` configurés pour Cloudflare Pages (`Content-Encoding: br`, `Content-Type: application/wasm`), avec vérification stricte que chaque fichier de `/Deploy` reste sous la limite de 25 Mo.
- **Configurations Android & iOS :** Paramétrées directement dans `BuildScript.cs` (identifiant `com.arcticsledrush.game`, orientation auto portrait/paysage, icônes, splash screen, IL2CPP ARM64, API minimale Android 24 / iOS 14).
