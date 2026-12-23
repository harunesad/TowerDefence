using TMPro;
using UnityEngine;
using TowerDefence.Localization;

namespace TowerDefence.UI
{
    public static class StatIcons
    {
        public static string Health => Icon("health");
        public static string Gold => Icon("gold");
        public static string Slow => Icon("slow");
        public static string Damage => Icon("damage");
        public static string Range => Icon("range");
        public static string Attack => Icon("attack");
        public static string Move => Icon("move");
        public static string Soldiers => Icon("soldiers");
        public static string Area => Icon("area");
        public static string Aura => Icon("aura");
        public static string Soul => Icon("soul");
        public static string Karma => Icon("karma");
        public static string Crystal => Icon("crystal");
        public static string Time => Icon("time");

        public static string SpellStrike(TowerDefence.Data.SpellData spell)
        {
            if (spell == null) return "";
            string range = $"{Range} {spell.radius:0}";
            if (spell.spellType != TowerDefence.Data.SpellType.Thunderstrike)
                return range;
            return $"{Damage} {spell.power:0}  |  {range}";
        }

        public static string AuraBonus(float damageBonus, float fireRateBonus)
        {
            return $"{Damage} +{damageBonus * 100f:0}%\n{Attack} +{fireRateBonus * 100f:0}%";
        }

        public static string Price(TowerDefence.Core.Side side)
        {
            if (side == TowerDefence.Core.Side.Dark) return Soul;
            if (side == TowerDefence.Core.Side.Light) return Gold;
            if (TowerDefence.Core.SideController.Instance != null &&
                TowerDefence.Core.SideController.Instance.GetPlayerSide() == TowerDefence.Core.Side.Dark)
                return Soul;
            return Gold;
        }

        public static string NotEnough(TowerDefence.Core.Side side)
        {
            return GameLoc.T("Not enough") + " " + Price(side);
        }

        static TMP_SpriteAsset asset;

        static string Icon(string name)
        {
            return "<color=#FFFFFF><sprite name=\"" + name + "\"></color>";
        }

        public static void Set(TMP_Text text, string body)
        {
            if (text == null) return;
            if (asset == null)
                asset = Resources.Load<TMP_SpriteAsset>("UI/StatIcons");
            text.richText = true;
            if (asset != null)
                text.spriteAsset = asset;
            text.text = body;
        }
    }
}
