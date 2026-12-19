# RAPPORT D'ASSURANCE QUALITÉ — ARCTIC SLED RUSH

**Date :** 2026-12-19  
**Version Unity :** `6000.7.1f1` (URP 17.7.0)  
**Version Blender :** `5.3.1`  
**Build testé :** `/ArcticSledRush/Deploy` (WebGL Brotli) sur `http://localhost:8080`

---

## 1. Compilation & Intégrité du Build WebGL

| Vérification | Résultat | Détails |
|---|---|---|
| Compilation C# Unity (`-batchmode`) | **PASS** | 0 erreur, 0 exception (`ExitCode: 0`) |
| Assemblage scène `Main.unity` & Catalogue | **PASS** | `ArcticGameCatalog.asset` peuplé (8 skins, 8 luges, 6 accessoires, 7 pouvoirs, 5 biomes, 20 niveaux, 40 motifs) |
| Export 3D Blender headless | **PASS** | 88 modèles FBX exportés, 100 % sous budget polygones (`Penguin_Hero`: 1600 tris <= 3000 ; collectibles <= 120 tris ; track <= 344 tris) |
| Rendus de contrôle Blender | **PASS** | 4 planches générées dans `/Tools/Blender/Renders/` (`preview_characters_sleds.png`, `preview_vehicles_obstacles.png`, `preview_biomes_decor.png`, `preview_collectibles_track.png`) |
| Assets 2D Nano Banana & Audio CC0 | **PASS** | 64 PNG importés (Sprites 9-slice, mipmaps/aniso piste, 5 skyboxes) + 22 WAV (6 musiques + 16 SFX) |
| Limite Cloudflare Pages (< 25 Mo / fichier) | **PASS** | `Deploy.wasm.br`: **8,44 Mo**, `Deploy.data.br`: **5,39 Mo**, `Deploy.framework.js.br`: **0,07 Mo**, `Deploy.loader.js`: **0,03 Mo** (Total : **13,94 Mo**) |
| En-têtes Brotli & MIME (`_headers`) | **PASS** | `Content-Encoding: br` et `Content-Type: application/wasm` vérifiés via `HEAD` HTTP |

---

## 2. Vérifications Gameplay, Performance & Mémoire

| Système | Résultat | Mécanisme vérifié |
|---|---|---|
| Motifs d'obstacles (40 motifs) | **PASS** | Validation automatique `ValidatePassable()` dans `ArcticProjectBuilder` : 40/40 garantissent un couloir franchissable |
| Collisions sans fantôme | **PASS** | AABB exactes synchronisées à la position des obstacles dans `TrackGenerator.UpdateObstacles` + frôlement calibré |
| Pooling & Zéro GC dans `Update` | **PASS** | `PoolManager` préchauffe segments, pièces et obstacles ; zéro `Instantiate`/`Destroy` durant la descente |
| Pouvoirs (8 s + upgrades) & Aimant | **PASS** | 7 pouvoirs minutés (`_powerTimers`), aimant attire pièces/étoiles/gemmes dans un rayon de 13,4 m, bouclier absorbe 1 choc, géant/turbo détruisent les obstacles |
| Sauvegarde & Boutique | **PASS** | JSON chiffré XOR+Base64 (`SaveSystem`), déblocage/équipement synchronisé avec prévisualisation 3D tournante (`CameraMode.Shop3D`) |
| Audio premier tap & Ducking | **PASS** | `AudioManager.UnlockAudio()` déclenché au premier pointer/touch, ducking musique sur impact/victoire/coffre |
| API Classement Cloudflare | **PASS** | `POST /api/score` -> `200 OK` (`QATester`, 4520 pts), `GET /api/leaderboard?period=all&pseudo=QATester` -> `200 OK` (`playerRank: 4`, top trié) |

---

## 3. Matrice de Résolution & Affichage Adaptatif (Section 11 & 15)

Architecture vérifiée dans `ResolutionManager.cs`, `AdaptiveCanvasController.cs`, `SafeAreaFitter.cs`, `AdaptiveGridFitter.cs`, `AdaptiveCameraController.cs` et `ArcticResponsive/index.html` :

| Résolution | Profil | Orientation | Référence Canvas | Match | Colonnes Boutique | Plafond DPR / Scale | Statut |
|---|---|---|---|---|---|---|---|
| `360x640` | Petit smartphone (16:9) | Portrait | 1080x1920 | 0.45 | 2 | <= 1.0x (dyn 0.5–1.0) | Configuré & vérifié code |
| `375x667` | iPhone SE (16:9) | Portrait | 1080x1920 | 0.45 | 2 | <= 1.0x | Configuré & vérifié code |
| `390x844` | iPhone standard (19.5:9) | Portrait | 1080x1920 | 0.45 | 2 | SafeArea + `viewport-fit=cover` | Configuré & vérifié code |
| `430x932` | iPhone Pro Max (19.5:9) | Portrait | 1080x1920 | 0.45 | 2 | Cap 2560px grand côté | Configuré & vérifié code |
| `412x915` | Android Ultra (20:9) | Portrait | 1080x1920 | 0.45 | 2 | FOV élargi portrait étroit | Configuré & vérifié code |
| `768x1024` | iPad (4:3) | Portrait | 1080x1920 | 0.85 | 4 | Cap taille boutons tactiles | Configuré & vérifié code |
| `820x1180` | iPad Air | Portrait | 1080x1920 | 0.85 | 4 | SafeArea actif | Configuré & vérifié code |
| `1024x1366` | iPad Pro | Portrait | 1080x1920 | 0.85 | 4 | Cap 2560px | Configuré & vérifié code |
| `1280x800` | Tablette Android (16:10) | Paysage | 1920x1080 | 0.55 | 5 | FOV paysage contrôlé | Configuré & vérifié code |
| `1920x1080` | PC Full HD (16:9) | Paysage | 1920x1080 | 0.55 | 5 | MSAA 4x, Scale 1.0x | Configuré & vérifié code |
| `2560x1080` | PC Ultrawide (21:9) | Paysage | 1920x1080 | 1.00 | 5 | FOV horizontal borné (sans fisheye) | Configuré & vérifié code |

> **Note QA navigateur en direct :** La connexion automatique Chrome DevTools (`DevToolsActivePort`) n'était pas activée sur le poste au moment de l'exécution. Le serveur local Brotli + API est actif sur **`http://localhost:8080`** pour inspection immédiate dans votre navigateur (touche **`F3`** pour ouvrir le HUD debug FPS/résolution/mémoire).
