# BIBLE ARTISTIQUE — ARCTIC SLED RUSH

## 1. Identité visuelle
- **Style :** 3D low-poly cartoon premium, ambiance « jouet de Noël » lumineux, joyeux et lisible à haute vitesse.
- **Formes :** Silhouettes arrondies, chanfreinées (bevel doux), proportions légèrement exagérées (tête du pingouin ~38% de sa taille totale, luges trapues, sapins coniques rebondis).
- **Interdictions :** Aucune texture photoréaliste, aucun bruit haute fréquence sale, aucune couleur terne ou boueuse, aucun angle tranchant agressif sur le personnage.
- **Lisibilité à 55 m/s :** Contraste fort entre la piste (blanc neige `#F4FAFF` / bleu glacier `#8EC9FF`) et les obstacles (couleurs chaudes ou saturées : rouge `#E5383B`, rose `#FF4FA3`, vert `#2FA85A`, jaune `#FFD23F`, orange `#FF7A2F`).

## 2. Palette officielle

| Rôle | Nom | Hex | Usage |
|---|---|---|---|
| Primaire ciel / glace | Bleu glacier | `#8EC9FF` | Ciel, glace, gratte-ciel, UI secondaire |
| Primaire sol | Blanc neige | `#F4FAFF` | Piste enneigée, nuages, ventre pingouin |
| Accent fun | Rose vif | `#FF4FA3` | Luge rose, bonbons, effets, badges rares |
| Nature / Noël | Vert sapin | `#2FA85A` | Sapins, luge fusées, bouton Jouer |
| Danger / Cadeau | Rouge cadeau | `#E5383B` | Écharpe, bonnet, cadeaux, obstacles danger |
| Récompense | Jaune pièce | `#FFD23F` | Pièces, étoiles, couronne, or |
| Pingouin corps | Bleu nuit doux | `#1E2B45` | Dos/tête pingouin (jamais noir pur `#000000`) |
| Pingouin bec/pattes | Orange mandarine | `#FF8C24` | Bec, pattes, détails chaleureux |
| Ombres | Bleu lavande doux | `#5B7DB1` | Teinte d'ombre directionnelle et ambiante |
| Glace profonde | Cyan arctique | `#38B6FF` | Cristaux, rails, rampes de glace |

## 3. Éclairage et atmosphère
- **Lumière directionnelle :** Soleil doux blanc-chaud `#FFF8EB`, intensité `1.2`, ombres douces (Soft Shadows, résolution adaptée au palier qualité).
- **Lumière ambiante :** Trilight — Ciel `#A8D8FF`, Équateur `#D9EEFF`, Sol `#7FA5D6`.
- **Brume (Fog) :** Exponentielle douce assortie à l'horizon de chaque biome, début à `75 m`, densité masquant proprement le recyclage de piste à `160 m`.
- **Post-traitement (URP) :** Bloom léger (seuil `1.1`, intensité `0.25`) + Tonemapping ACES doux (activé en Moyenne/Haute, désactivé en Basse).

## 4. Proportions, échelle et budgets 3D (Blender -> Unity)
- **Unité :** `1 unité Blender = 1 mètre Unity`.
- **Orientation :** Avant = `+Y` dans Blender (export FBX `-Z Forward / Y Up` -> `+Z Forward` dans Unity). Origine au sol `(0, 0, 0)` au centre de l'empreinte.
- **Largeur de piste standard :** `12 m` (3 voies principales de `3.2 m` + bordures de sécurité `1.2 m` de chaque côté).
- **Budgets polygones (triangles max) :**
  - Héros (Pingouin) : `<= 3 000 tris`
  - Luges / bouées : `800 – 1 500 tris`
  - Véhicules : `800 – 1 500 tris`
  - Bâtiments : `300 – 800 tris`
  - Arbres & nature : `150 – 400 tris`
  - Collectibles (pièces, cadeaux, étoiles) : `<= 120 tris`
  - Modules de piste : `400 – 1 200 tris` par segment de `30 m`
- **Matériaux :** Palette atlas unique par famille (1 draw call par famille via vertex colors ou UV sur texture palette `256x256` point-filtered / smooth toon shading URP Lit).

## 5. Direction UI et typographie
- **Formes :** Coins très arrondis (`24–36 px` en référence 1080p), effet bouton 3D brillant (reflet haut blanc semi-transparent + ombre portée basse teintée).
- **Contours :** Épaisseur cohérente `4–6 px` sur icônes et cadres (bleu marine `#1B2A4A` ou blanc pur `#FFFFFF`).
- **Typographie :** Police arrondie géométrique libre (style Fredoka / Baloo — SDF TextMeshPro haute netteté avec léger outline sombre).
- **Animations UI :** Apparitions élastiques (scale `0 -> 1.08 -> 1.0` en `0.28s`), press bouton (`scale 0.92`), rebond des compteurs à chaque pièce.

## 6. Ambiance des 5 Biomes
1. **Ville enneigée (Jour clair) :** Ciel `#8EC9FF`, gratte-ciel verre cyan, routes enneigées, taxis et bus.
2. **Forêt de Noël (Aube rose) :** Ciel rose-doré `#FFA6C9`, sapins décorés, guirlandes, cadeaux géants.
3. **Montagne alpine (Coucher de soleil) :** Ciel pêche-violet `#FF9966`, chalets bois, falaises, arches de glace, télésiège.
4. **Village de Noël (Aurore boréale nocturne) :** Ciel indigo `#1A2B5C` + aurore verte/rose, maisons colorées, sucres d'orge géants, sapin géant illuminé.
5. **Toundra de Glace (Tempête lumineuse) :** Ciel bleu polaire `#63B4FF`, cristaux translucides, geysers, tunnels de glace.
