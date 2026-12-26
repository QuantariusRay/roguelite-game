using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ProjectSetupAutoRun
{
    static ProjectSetupAutoRun()
    {
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists("Assets/Scenes/MainMenu.unity") || !File.Exists("Assets/Resources/GameDatabase.asset") || !File.Exists("Assets/Data/Weapons/rusty_sword.asset"))
                ProjectSetup.Run();
        };
    }
}

public static class ProjectSetup
{
    [MenuItem("Roguelite/Setup Project")]
    public static void Run()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Resources");
        Directory.CreateDirectory("Assets/Data/Characters");
        Directory.CreateDirectory("Assets/Data/Weapons");
        Directory.CreateDirectory("Assets/Data/Items");
        Directory.CreateDirectory("Assets/Data/Modifiers");
        Directory.CreateDirectory("Assets/Data/Enemies");
        Directory.CreateDirectory("Assets/Data/Bosses");
        Directory.CreateDirectory("Assets/Data/Worlds");

        EnsureTag("Player");
        DeleteBrokenGeneratedAssets();
        CreateDatabaseAssets();
        CreateScene("Assets/Scenes/MainMenu.unity", typeof(MainMenuBootstrap));
        CreateScene("Assets/Scenes/Run.unity", typeof(RunBootstrap));
        UpdateBuildSettings();

        PlayerSettings.productName = "Untitled Roguelite";
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Roguelite project setup complete.");
    }

    static void CreateDatabaseAssets()
    {
        var runtime = GameDatabase.CreateRuntimeDefaults();
        var scoring = SaveAsset(runtime.scoring, "Assets/Data/ScoringConfig.asset");

        var characters = new CharacterDefinition[runtime.characters.Length];
        for (int i = 0; i < runtime.characters.Length; i++)
            characters[i] = SaveAsset(runtime.characters[i], "Assets/Data/Characters/" + runtime.characters[i].id + ".asset");

        var weapons = new WeaponDefinition[runtime.weapons.Length];
        for (int i = 0; i < runtime.weapons.Length; i++)
            weapons[i] = SaveAsset(runtime.weapons[i], "Assets/Data/Weapons/" + runtime.weapons[i].id + ".asset");

        var items = new ItemDefinition[runtime.items.Length];
        for (int i = 0; i < runtime.items.Length; i++)
            items[i] = SaveAsset(runtime.items[i], "Assets/Data/Items/" + runtime.items[i].id + ".asset");

        var modifiers = new ModifierDefinition[runtime.modifiers.Length];
        for (int i = 0; i < runtime.modifiers.Length; i++)
            modifiers[i] = SaveAsset(runtime.modifiers[i], "Assets/Data/Modifiers/" + runtime.modifiers[i].id + ".asset");

        var enemies = new EnemyDefinition[runtime.enemies.Length];
        for (int i = 0; i < runtime.enemies.Length; i++)
            enemies[i] = SaveAsset(runtime.enemies[i], "Assets/Data/Enemies/" + runtime.enemies[i].id + ".asset");

        var bosses = new BossDefinition[runtime.bosses.Length];
        for (int i = 0; i < runtime.bosses.Length; i++)
        {
            var boss = runtime.bosses[i];
            boss.baseEnemy = FindEnemy(enemies, runtime.bosses[i].baseEnemy.id);
            bosses[i] = SaveAsset(boss, "Assets/Data/Bosses/" + boss.id + ".asset");
        }

        var worlds = new WorldDefinition[runtime.worlds.Length];
        for (int i = 0; i < runtime.worlds.Length; i++)
        {
            var world = runtime.worlds[i];
            var pool = new EnemyDefinition[world.enemyPool.Length];
            for (int p = 0; p < world.enemyPool.Length; p++)
                pool[p] = FindEnemy(enemies, world.enemyPool[p].id);
            world.enemyPool = pool;
            worlds[i] = SaveAsset(world, "Assets/Data/Worlds/" + world.id + ".asset");
        }

        var database = ScriptableObject.CreateInstance<GameDatabase>();
        database.scoring = scoring;
        database.characters = characters;
        database.weapons = weapons;
        database.items = items;
        database.modifiers = modifiers;
        database.enemies = enemies;
        database.bosses = bosses;
        database.worlds = worlds;
        database.modifierChance = 0.05f;
        database.startingWeaponId = "rusty_sword";
        SaveAsset(database, "Assets/Resources/GameDatabase.asset");
    }

    static EnemyDefinition FindEnemy(EnemyDefinition[] enemies, string id)
    {
        foreach (var enemy in enemies)
        {
            if (enemy.id == id)
                return enemy;
        }

        return enemies[0];
    }

    static void DeleteBrokenGeneratedAssets()
    {
        if (AssetDatabase.IsValidFolder("Assets/Data"))
            AssetDatabase.DeleteAsset("Assets/Data");
        if (File.Exists("Assets/Resources/GameDatabase.asset"))
            AssetDatabase.DeleteAsset("Assets/Resources/GameDatabase.asset");

        Directory.CreateDirectory("Assets/Data/Characters");
        Directory.CreateDirectory("Assets/Data/Weapons");
        Directory.CreateDirectory("Assets/Data/Items");
        Directory.CreateDirectory("Assets/Data/Modifiers");
        Directory.CreateDirectory("Assets/Data/Enemies");
        Directory.CreateDirectory("Assets/Data/Bosses");
        Directory.CreateDirectory("Assets/Data/Worlds");
        Directory.CreateDirectory("Assets/Resources");
        AssetDatabase.Refresh();
    }

    static T SaveAsset<T>(T asset, string path) where T : ScriptableObject
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(asset, existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        if (File.Exists(path))
            AssetDatabase.DeleteAsset(path);

        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static void CreateScene(string path, System.Type bootstrapType)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var bootstrap = new GameObject("Bootstrap");
        bootstrap.AddComponent(bootstrapType);
        EditorSceneManager.SaveScene(scene, path);
    }

    static void UpdateBuildSettings()
    {
        var scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Run.unity", true)
        };
        EditorBuildSettings.scenes = scenes;
    }

    static void EnsureTag(string tag)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = tagManager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag)
                return;
        }

        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedProperties();
    }
}
