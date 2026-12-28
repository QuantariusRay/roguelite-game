public static class AbilityText
{
    public static string Describe(AbilityKind kind)
    {
        switch (kind)
        {
            case AbilityKind.CleavingArc:
                return "Cleave nearby enemies for heavy damage.";
            case AbilityKind.SecondWind:
                return "Heal half of your maximum health.";
            case AbilityKind.ShieldBash:
                return "Bash enemies in front, damaging and stunning them.";
            case AbilityKind.Bulwark:
                return "Take reduced damage for a short time.";
            case AbilityKind.Lunge:
                return "Dash forward and strike.";
            case AbilityKind.Riposte:
                return "Open a longer parry window.";
            default:
                return "";
        }
    }

    public static string Cooldown(CharacterDefinition character, bool qAbility)
    {
        if (character == null)
            return "";

        if (!qAbility && character.abilityE == AbilityKind.SecondWind)
            return "Once every 10 rooms";

        float seconds = qAbility ? character.abilityQCooldown : character.abilityECooldown;
        return seconds.ToString("0") + "s cooldown";
    }
}
