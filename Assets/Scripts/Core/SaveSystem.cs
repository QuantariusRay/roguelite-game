using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int totalPoints;
    public string selectedCharacterId = "wanderer";
    public List<string> unlockedCharacterIds = new List<string> { "wanderer" };
}

public static class SaveSystem
{
    static string FilePath => Path.Combine(Application.persistentDataPath, "undead_roguelite_save.json");

    public static SaveData Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (data != null)
                {
                    if (data.unlockedCharacterIds == null || data.unlockedCharacterIds.Count == 0)
                        data.unlockedCharacterIds = new List<string> { "wanderer" };
                    if (!data.unlockedCharacterIds.Contains("wanderer"))
                        data.unlockedCharacterIds.Add("wanderer");
                    if (string.IsNullOrEmpty(data.selectedCharacterId))
                        data.selectedCharacterId = "wanderer";
                    return data;
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Failed to load save: " + exception.Message);
        }

        return new SaveData();
    }

    public static void Save(SaveData data)
    {
        try
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Failed to write save: " + exception.Message);
        }
    }

    public static bool IsUnlocked(SaveData data, string characterId)
    {
        return data.unlockedCharacterIds != null && data.unlockedCharacterIds.Contains(characterId);
    }

    public static bool HasSavedRun()
    {
        return false;
    }
}
