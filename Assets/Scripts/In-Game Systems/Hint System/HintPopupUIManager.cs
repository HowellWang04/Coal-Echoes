using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class HintSubtaskData
{
    public string taskId;
    public string text;
}

[Serializable]
public class HintTaskData
{
    public string taskId;
    public string text;
    public HintSubtaskData[] subtasks;
}

[Serializable]
public class HintData
{
    public string hintId;
    public string heading;
    public HintTaskData[] tasks;
}

[Serializable]
public class HintContent
{
    public HintData[] hints;
}

// Top-right hint popup. Shows the hints of the current level's JSON in order, starting when Begin is called;
// when every task of the current hint is done it waits a moment and moves on to the next one.
// A hint never appears while an inner monologue line is showing: the line comes first. Nor during a
// black-screen cutscene, so a line played as it ends, such as M2.3, still comes before the next hint.
// The current hint and its ticked tasks are saved in GameProgress and come back on Continue.
public sealed class HintPopupUIManager : MonoBehaviour
{
    [Header("Content")]
    // One list per level, level 1 first; GameProgress.Level picks the one Begin shows.
    [SerializeField] private TextAsset[] levelHintJsons;
    [SerializeField] private InnerMonologueUIManager monologue;
    [SerializeField] private CutsceneTextUI cutscene;

    [Header("UI Refs")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private TMP_Text headingText;
    [SerializeField] private RectTransform rowsRoot;
    [SerializeField] private HintTaskRow rowPrefab;

    [Header("Layout")]
    [SerializeField] private int subtaskIndent = 28;
    [SerializeField] private float nextHintDelay = 1.2f;

    private class TaskState
    {
        public HintTaskRow row;
        public bool done;
        public TaskState parent;
        public readonly List<TaskState> children = new();
    }

    private HintData[] hints = Array.Empty<HintData>();
    private int level;
    private int currentIndex = -1;
    private readonly List<TaskState> topTasks = new();
    private readonly Dictionary<string, TaskState> tasksById = new();
    private readonly Queue<HintTaskRow> fillQueue = new();
    private Coroutine advanceRoutine;
    private Coroutine fillRoutine;

    // Holds the next hint back while a level flow waits for something that has not started yet, such as the
    // cutscene into Room 207 that begins a moment after the entrance is opened.
    public bool Held { get; set; }

    public string CurrentHintId => currentIndex >= 0 && currentIndex < hints.Length ? hints[currentIndex].hintId : null;
    public bool Finished => currentIndex >= hints.Length;

    // True once the hint with this id has shown, and for every hint after it.
    public bool HasReached(string hintId)
    {
        int index = Array.FindIndex(hints, hint => hint.hintId == hintId);
        return index >= 0 && currentIndex >= index;
    }

    // Only knows the tasks of the hint currently showing.
    public bool IsTaskDone(string taskId) => tasksById.TryGetValue(taskId, out var task) && task.done;

    private void Awake()
    {
        popupRoot.SetActive(false);
    }

    // Shows the first hint of the current level, or the saved one. Called once the player has control
    // after the opening, and again when the next level starts, after the last level's hints have all shown.
    public void Begin()
    {
        Held = false; // a hold left over from a game abandoned mid-cutscene
        if (level == GameProgress.Level) return;
        level = GameProgress.Level;
        hints = JsonUtility.FromJson<HintContent>(levelHintJsons[level - 1].text).hints;
        currentIndex = -1;
        advanceRoutine = StartCoroutine(ShowWhenReady(Mathf.Max(GameProgress.HintIndex, 0), 0f, false));
    }

    // Ticks a task of the current hint. Ids from other hints are ignored, so callers can
    // report a condition every frame without caring which hint is showing.
    public void CompleteTask(string taskId) => Complete(taskId, true);

    private void Complete(string taskId, bool animate)
    {
        if (advanceRoutine != null) return;
        if (!tasksById.TryGetValue(taskId, out var task) || task.done) return;
        if (task.children.Count > 0) return; // A parent task only finishes through its subtasks.

        GameProgress.CompleteTask(taskId);
        MarkDone(task, animate);
        if (task.parent != null && task.parent.children.TrueForAll(child => child.done))
            MarkDone(task.parent, animate);

        if (topTasks.TrueForAll(top => top.done))
            advanceRoutine = StartCoroutine(ShowWhenReady(currentIndex + 1, nextHintDelay, animate));
    }

    private void MarkDone(TaskState task, bool animate)
    {
        task.done = true;
        if (!animate)
        {
            task.row.SetDone(false);
            return;
        }

        // Boxes fill one at a time in the order their tasks finish, so a parent fills after its last subtask.
        fillQueue.Enqueue(task.row);
        if (fillRoutine == null) fillRoutine = StartCoroutine(PlayFills());
    }

    private IEnumerator PlayFills()
    {
        while (fillQueue.Count > 0)
        {
            var row = fillQueue.Dequeue();
            row.SetDone(true);
            yield return new WaitForSeconds(row.FillDuration);
        }
        fillRoutine = null;
    }

    // The next hint waits for the last box to finish filling, then a moment more. A hint finished in play,
    // not restored from a save, gets a pencil tick once its last box is full.
    private IEnumerator ShowWhenReady(int index, float delay, bool tick)
    {
        yield return new WaitUntil(() => fillRoutine == null);
        if (tick) UISoundPlayer.Play(UISound.TaskDone);
        yield return new WaitForSeconds(delay);
        yield return new WaitUntil(() => !Held);
        if (cutscene != null) yield return new WaitUntil(() => !cutscene.IsPlaying);
        if (monologue != null) yield return new WaitUntil(() => !monologue.IsBusy);
        advanceRoutine = null;
        ShowHint(index);
    }

    private void ShowHint(int index)
    {
        ClearRows();
        currentIndex = index;
        var savedTasks = GameProgress.HintIndex == index ? new List<string>(GameProgress.DoneTasks) : null;
        GameProgress.SetHint(index);

        if (index >= hints.Length)
        {
            popupRoot.SetActive(false);
            return;
        }

        var hint = hints[index];
        bool hasHeading = !string.IsNullOrEmpty(hint.heading);
        headingText.gameObject.SetActive(hasHeading);
        headingText.text = hint.heading;

        foreach (var taskData in hint.tasks)
        {
            var task = AddRow(taskData.taskId, taskData.text, 0, null);
            topTasks.Add(task);
            if (taskData.subtasks == null) continue;

            foreach (var subtaskData in taskData.subtasks)
                task.children.Add(AddRow(subtaskData.taskId, subtaskData.text, subtaskIndent, task));
        }

        popupRoot.SetActive(true);

        // The layout hands every text its width first, then each one evens out its lines within it.
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)popupRoot.transform);
        if (hasHeading) BalancedTextWrap.Apply(headingText);
        foreach (var task in tasksById.Values) task.row.BalanceLabel();

        // Tasks ticked before the game was saved come back ticked; if that finishes the hint, it moves on.
        if (savedTasks == null)
        {
            UISoundPlayer.Play(UISound.PencilTap);
            return;
        }
        foreach (string taskId in savedTasks) Complete(taskId, false);
    }

    private TaskState AddRow(string taskId, string text, int indent, TaskState parent)
    {
        var row = Instantiate(rowPrefab, rowsRoot, false);
        row.Setup(text, indent);

        var task = new TaskState { row = row, parent = parent };
        tasksById[taskId] = task;
        return task;
    }

    private void ClearRows()
    {
        foreach (var task in tasksById.Values)
            Destroy(task.row.gameObject);
        tasksById.Clear();
        topTasks.Clear();
    }
}
