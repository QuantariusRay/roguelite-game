using UnityEngine;

[CreateAssetMenu(menuName = "Roguelite/Scoring")]
public class ScoringConfig : ScriptableObject
{
    public int pointsPerRoom = 10;
    public bool doublePointsOnVictory = true;
    public int guardianUnlockCost = 150;
    public int duelistUnlockCost = 250;
}
