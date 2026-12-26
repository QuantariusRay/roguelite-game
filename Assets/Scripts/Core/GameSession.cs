using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    public GameDatabase Database { get; private set; }
    public SaveData Save { get; private set; }
    public CharacterDefinition SelectedCharacter { get; private set; }
    public int LastRunPoints { get; private set; }
    public bool LastRunVictory { get; private set; }
    public string LastRunSummary { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void EnsureSession()
    {
        if (Instance != null)
            return;

        var go = new GameObject("GameSession");
        go.AddComponent<GameSession>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Database = GameDatabase.LoadOrCreate();
        Save = SaveSystem.Load();
        SelectedCharacter = Database.GetCharacter(Save.selectedCharacterId);
        if (!SaveSystem.IsUnlocked(Save, SelectedCharacter.id))
            SelectedCharacter = Database.GetCharacter("wanderer");
        GameSettings.Apply();
    }

    public void SelectCharacter(CharacterDefinition character)
    {
        if (character == null || !SaveSystem.IsUnlocked(Save, character.id))
            return;

        SelectedCharacter = character;
        Save.selectedCharacterId = character.id;
        SaveSystem.Save(Save);
    }

    public bool TryUnlock(CharacterDefinition character)
    {
        if (character == null)
            return false;
        if (SaveSystem.IsUnlocked(Save, character.id))
            return true;
        if (Save.totalPoints < character.unlockCost)
            return false;

        Save.totalPoints -= character.unlockCost;
        Save.unlockedCharacterIds.Add(character.id);
        SaveSystem.Save(Save);
        SelectCharacter(character);
        return true;
    }

    public void StartRun()
    {
        LastRunPoints = 0;
        LastRunVictory = false;
        LastRunSummary = string.Empty;
        SceneManager.LoadScene("Run");
    }

    public void CompleteRun(int runPoints, bool victory)
    {
        BankRun(runPoints, victory);
        SceneManager.LoadScene("MainMenu");
    }

    public void BankRun(int runPoints, bool victory)
    {
        int awarded = runPoints;
        if (victory && Database.scoring.doublePointsOnVictory)
            awarded += runPoints;

        LastRunPoints = awarded;
        LastRunVictory = victory;
        LastRunSummary = victory
            ? $"Victory! Run points {runPoints} doubled to {awarded}."
            : string.IsNullOrEmpty(LastRunSummary) ? $"You fell. Banked {awarded} points." : LastRunSummary;

        Save.totalPoints += awarded;
        SaveSystem.Save(Save);
    }

    public void AbandonRun(int runPoints)
    {
        LastRunVictory = false;
        LastRunSummary = $"You left the run. Banked {runPoints} points.";
        CompleteRun(runPoints, false);
    }

    public void ReturnToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
