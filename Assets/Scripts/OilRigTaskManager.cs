using System.Collections.Generic;
using System.Text;
using UnityEngine;
using TMPro;

public class OilRigTaskManager : MonoBehaviour
{
    public static OilRigTaskManager Instance { get; private set; }

    public enum PuzzleType
    {
        ElectricalRepair,
        ValveTurning
    }

    [System.Serializable]
    public struct TaskRequirement
    {
        public PuzzleType puzzleType;
        public string displayName;
        public int totalRequired;
    }

    [Header("Task Configuration")]
    [SerializeField] private List<TaskRequirement> rigTasks;

    [Header("Clipboard UI")]
    [SerializeField] private TextMeshProUGUI clipboardText;

    private Dictionary<PuzzleType, int> completedCounts = new Dictionary<PuzzleType, int>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Initialize counters to 0
        foreach (var task in rigTasks)
        {
            completedCounts[task.puzzleType] = 0;
        }
    }

    private void Start()
    {
        UpdateClipboardUI();
    }

    // Call this from your puzzle scripts when a puzzle finishes
    public void CompleteTask(PuzzleType type)
    {
        if (!completedCounts.ContainsKey(type)) return;

        TaskRequirement req = rigTasks.Find(t => t.puzzleType == type);
        
        if (completedCounts[type] < req.totalRequired)
        {
            completedCounts[type]++;
            UpdateClipboardUI();
            CheckAllTasksComplete();
        }
    }

    private void UpdateClipboardUI()
    {
        if (clipboardText == null) return;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("<b>RIG MAINTENANCE LOG</b>\n");

        foreach (var task in rigTasks)
        {
            int current = completedCounts[task.puzzleType];
            bool isDone = current >= task.totalRequired;

            string line = $"{task.displayName}: {current}/{task.totalRequired}";
            
            // Strike through completed categories
            if (isDone)
                sb.AppendLine($"<s>{line}</s> [OK]");
            else
                sb.AppendLine($"[ ] {line}");
        }

        clipboardText.text = sb.ToString();
    }

    private void CheckAllTasksComplete()
    {
        foreach (var task in rigTasks)
        {
            if (completedCounts[task.puzzleType] < task.totalRequired)
                return;
        }

        Debug.Log("All oil rig shift tasks completed!");
        // Trigger end-of-shift event, helicopter extraction, etc.
    }
}
