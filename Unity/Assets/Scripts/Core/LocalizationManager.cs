using System.Collections.Generic;

namespace ArcticSledRush.Core
{
    public static class LocalizationManager
    {
        private static readonly Dictionary<string, (string fr, string en)> Table = new Dictionary<string, (string, string)>
        {
            ["play"] = ("JOUER", "PLAY"),
            ["endless"] = ("INFINI", "ENDLESS"),
            ["levels"] = ("NIVEAUX", "LEVELS"),
            ["shop"] = ("BOUTIQUE", "SHOP"),
            ["missions"] = ("MISSIONS", "MISSIONS"),
            ["leaderboard"] = ("CLASSEMENT", "LEADERBOARD"),
            ["settings"] = ("PARAMÈTRES", "SETTINGS"),
            ["daily_gift"] = ("CADEAU DU JOUR", "DAILY GIFT"),
            ["claimed"] = ("RÉCUPÉRÉ !", "CLAIMED!"),
            ["pause"] = ("PAUSE", "PAUSE"),
            ["resume"] = ("REPRENDRE", "RESUME"),
            ["restart"] = ("RECOMMENCER", "RESTART"),
            ["quit"] = ("MENU", "MENU"),
            ["gameover"] = ("FIN DE PARTIE", "GAME OVER"),
            ["victory"] = ("NIVEAU RÉUSSI !", "LEVEL COMPLETE!"),
            ["new_record"] = ("NOUVEAU RECORD !", "NEW RECORD!"),
            ["replay"] = ("REJOUER", "PLAY AGAIN"),
            ["revive"] = ("REVIVRE (100)", "REVIVE (100)"),
            ["score"] = ("SCORE", "SCORE"),
            ["distance"] = ("DISTANCE", "DISTANCE"),
            ["coins"] = ("PIÈCES", "COINS"),
            ["skins"] = ("SKINS", "SKINS"),
            ["sleds"] = ("LUGES", "SLEDS"),
            ["accessories"] = ("ACCESSOIRES", "ACCESSORIES"),
            ["upgrades"] = ("POUVOIRS", "POWER-UPS"),
            ["equip"] = ("ÉQUIPER", "EQUIP"),
            ["equipped"] = ("ÉQUIPÉ", "EQUIPPED"),
            ["buy"] = ("ACHETER", "BUY"),
            ["upgrade"] = ("AMÉLIORER", "UPGRADE"),
            ["today"] = ("AUJOURD'HUI", "TODAY"),
            ["week"] = ("SEMAINE", "THIS WEEK"),
            ["alltime"] = ("TOUS TEMPS", "ALL TIME"),
            ["music"] = ("Musique", "Music"),
            ["sfx"] = ("Effets", "SFX"),
            ["vibration"] = ("Vibrations", "Vibration"),
            ["quality"] = ("Qualité", "Quality"),
            ["sensitivity"] = ("Sensibilité", "Sensitivity"),
            ["language"] = ("Langue", "Language"),
            ["pseudo"] = ("Pseudo", "Nickname"),
            ["back"] = ("RETOUR", "BACK"),
            ["tut_swipe"] = ("GLISSE GAUCHE / DROITE POUR ESQUIVER !", "SWIPE LEFT / RIGHT TO DODGE!"),
            ["tut_jump"] = ("PRENDS LES RAMPES ET TAPE EN L'AIR POUR UNE FIGURE !", "HIT RAMPS & TAP IN MID-AIR FOR TRICKS!"),
            ["tut_go"] = ("RAMASSE LES PIÈCES ET LES POUVOIRS !", "COLLECT COINS & POWER-UPS!"),
            ["nearmiss"] = ("FRÔLEMENT !", "NEAR MISS!"),
            ["perfect_land"] = ("ATTERRISSAGE PARFAIT !", "PERFECT LANDING!"),
            ["level_n"] = ("NIVEAU", "LEVEL"),
        };

        public static string Get(string key)
        {
            bool isEn = SaveSystem.Load().language == "en";
            if (Table.TryGetValue(key, out var pair))
                return isEn ? pair.en : pair.fr;
            return key;
        }
    }
}
