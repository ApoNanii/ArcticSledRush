# ARCTIC SLED RUSH — GUIDE COMPLET DE DÉPLOIEMENT (LISEZMOI)

Bienvenue dans **Arctic Sled Rush**, jeu 3D d'arcade en descente infinie (Unity 6000.7.1f1 URP + Blender + Nano Banana + Cloudflare Pages).

---

## 1. Déployer le jeu sur Cloudflare Pages (Glisser-Déposer ou Git)

### Option A — Glisser-Déposer (le plus rapide, 2 minutes)
1. Connectez-vous sur [dash.cloudflare.com](https://dash.cloudflare.com) (compte gratuit).
2. Dans le menu de gauche, cliquez sur **Workers & Pages** -> **Créer** -> onglet **Pages** -> **Importer des ressources** (*Upload assets*).
3. Nommez le projet **`arctic-sled-rush`** et cliquez sur **Créer le projet**.
4. Glissez-déposez l'intégralité du dossier **`/ArcticSledRush/Deploy`** dans la zone prévue.
   - Vérifiez que le fichier **`_headers`** est bien inclus (il active automatiquement `Content-Encoding: br` et `Content-Type: application/wasm`).
5. Cliquez sur **Déployer le site**. Votre jeu est en ligne sur `https://arctic-sled-rush.pages.dev` !

### Option B — Avec le classement mondial (`/functions` + KV)
Les **Cloudflare Pages Functions** (`/functions/api/score.js` et `/functions/api/leaderboard.js`) s'activent automatiquement via Git ou via Wrangler CLI :

#### Étape 1 : Créer la base KV pour le classement
1. Dans Cloudflare Dashboard -> **Workers & Pages** -> **KV**.
2. Cliquez sur **Créer un espace de noms** (*Create a namespace*) nommé **`LEADERBOARD_KV`**.
3. Copiez son **ID**.

#### Étape 2 : Lier le KV au projet Pages
1. Ouvrez votre projet Pages **`arctic-sled-rush`** -> **Paramètres** (*Settings*) -> **Fonctions** (*Functions*) -> **Liaisons d'espaces de noms KV** (*KV namespace bindings*).
2. Cliquez sur **Ajouter une liaison** :
   - Nom de variable : **`LEADERBOARD_KV`**
   - Espace de noms KV : sélectionnez **`LEADERBOARD_KV`**
3. Enregistrez et redéployez.

#### Étape 3 : Déployer avec les Functions (via Git ou Wrangler)
- **Via Git (recommandé) :** poussez le dossier `/ArcticSledRush` sur un dépôt GitHub/GitLab, connectez-le à Cloudflare Pages avec **Répertoire de sortie de compilation** = `Deploy` (Cloudflare détecte automatiquement `/functions`).
- **Via Wrangler CLI :**
  ```bash
  # Renseignez votre KV ID dans wrangler.toml puis :
  npx wrangler pages deploy Deploy --project-name arctic-sled-rush
  ```

---

## 2. Tester le classement et le jeu en local

Un serveur de test local (compatible Brotli + API classement simulée) est fourni :
```powershell
& "C:\Program Files\Blender Foundation\Blender 5.3\5.3\python\bin\python.exe" Tools\QA\serve_local.py
```
Ouvrez ensuite `http://localhost:8080` dans votre navigateur.

### Tester l'API classement en ligne
- Envoyer un score :
  ```bash
  curl -X POST https://votre-site.pages.dev/api/score \
    -H "Content-Type: application/json" \
    -d '{"pseudo":"PingouinPro","score":4200,"distance":850}'
  ```
- Consulter le top 50 (`all`, `week`, ou `day`) :
  ```bash
  curl "https://votre-site.pages.dev/api/leaderboard?period=all&pseudo=PingouinPro"
  ```

---

## 3. Recompiler & Mettre à jour le jeu

### Build WebGL (mode batch Unity)
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\Users\Metin\.gemini\antigravity\scratch\ArcticSledRush\Unity" `
  -buildTarget WebGL `
  -executeMethod ArcticSledRush.Editor.BuildScript.BuildWebGL
```
Le nouveau build est généré directement dans `/Deploy`.

### Limite de 25 Mo par fichier (Cloudflare Pages)
Chaque fichier dans `/Deploy` est automatiquement vérifié par `BuildScript.cs` pour rester sous **25 Mo** grâce à :
- Compression **Brotli** (`_headers` inclus),
- **Strip Engine Code** + **Managed Stripping Medium/High**,
- Audio Mono Vorbis 22 kHz et textures compressées.
Si une future mise à jour ajoutait beaucoup de contenu et dépassait 25 Mo sur `.data.br` :
1. Passez `Managed Stripping Level` à **High** dans `Player Settings`.
2. Réduisez `Max Size` des Skyboxes de `2048` à `1024` dans `ArcticAssetImporter.cs`.
3. Ou activez le package **Addressables** pour découper les biomes en bundles distants `< 10 Mo`.

---

## 4. Builds mobiles Android (APK/AAB) & iOS (Xcode)

La configuration mobile est déjà appliquée (`com.arcticsledrush.game`, icône 1024x1024, orientation Portrait/Paysage automatique, IL2CPP ARM64, Android API 24+, iOS 14+) :
- **Android :** Ouvrez `/ArcticSledRush/Unity` dans Unity 6 -> `File > Build Profiles > Android` -> cochez *Build App Bundle (Google Play)* pour AAB ou laissez décoché pour APK -> **Build**.
- **iOS :** Sur macOS avec Xcode -> `File > Build Profiles > iOS` -> **Build** pour générer le projet Xcode prêt à archiver et publier sur l'App Store.

---

## 5. Écran de debug caché
- **PC :** appuyez sur la touche **`F3`** pour afficher/masquer FPS, résolution, échelle de rendu dynamique, palier qualité et mémoire GC.
- **Mobile :** tapez 5 fois sur **`v1.0`** en bas à gauche du menu principal.
