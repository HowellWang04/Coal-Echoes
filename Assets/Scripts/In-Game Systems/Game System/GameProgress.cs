using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Level progress the other saves do not cover: the level being played, the hint showing and its
// ticked tasks, the inner monologue lines already played, and the tool use points already used.
public static class GameProgress
{
    [Serializable]
    private class SaveData
    {
        public int level = 1;
        public int hintIndex = -1;
        public List<string> doneTasks = new();
        public List<string> playedMonologues = new();
        public List<string> usedPoints = new();
    }

    private static string FilePath => Path.Combine(Application.persistentDataPath, "Progress", "Progress.json");
    private static SaveData data;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetCache() => data = null;

    public static bool Exists => File.Exists(FilePath);

    // 1 until level 2 starts at the factory gate; finishing a level does not move it on by itself.
    public static int Level => Data.level;
    // -1 until the first hint of the level has shown.
    public static int HintIndex => Data.hintIndex;
    public static IReadOnlyList<string> DoneTasks => Data.doneTasks;
    public static IReadOnlyList<string> PlayedMonologues => Data.playedMonologues;
    public static bool IsUsed(string pointId) => Data.usedPoints.Contains(pointId);

    // The new level's hints start from the first one with nothing ticked.
    public static void StartLevel(int level)
    {
        Data.level = level;
        data.hintIndex = -1;
        data.doneTasks.Clear();
        Save();
    }

    public static void SetHint(int index)
    {
        if (Data.hintIndex == index) return;
        data.hintIndex = index;
        data.doneTasks.Clear();
        Save();
    }

    public static void CompleteTask(string taskId) => AddAndSave(Data.doneTasks, taskId);
    public static void MarkPlayed(string lineId) => AddAndSave(Data.playedMonologues, lineId);
    public static void MarkUsed(string pointId) => AddAndSave(Data.usedPoints, pointId);

    private static SaveData Data
    {
        get
        {
            data ??= File.Exists(FilePath)
                ? JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) : new SaveData();
            return data;
        }
    }

    private static void AddAndSave(List<string> list, string id)
    {
        if (list.Contains(id)) return;
        list.Add(id);
        Save();
    }

    private static void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
    }
}
