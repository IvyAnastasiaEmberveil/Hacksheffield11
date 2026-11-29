using System.Collections.Generic;
using UnityEngine;

public class WireBoxManager : MonoBehaviour
{
    [System.Serializable]

    public struct WireTheme
    {
        public WireColor color;
        public Material material;
    }

    [Header("Box Components")]
    public WirePlug[] leftPlugs;       // Assign all 4 left plugs
    public WireSocket[] rightSockets;  // Assign all 4 right sockets
    public WireTheme[] colorThemes;    // Assign Red, Blue, Yellow, Green + Materials

    [Header("Completion Events")]
    public UnityEngine.Events.UnityEvent onPuzzleSolved;

    private bool isSolved;

    [Header("Beacon Object")]
    public GameObject beacon;

    void Start()
    {
        RandomizeWires();
    }

    public void RandomizeWires()
    {
        // Create two independent lists of themes to shuffle
        List<WireTheme> leftPool = new List<WireTheme>(colorThemes);
        List<WireTheme> rightPool = new List<WireTheme>(colorThemes);

        Shuffle(leftPool);
        Shuffle(rightPool);

        // Apply shuffled colors to the left plugs
        for (int i = 0; i < leftPlugs.Length; i++)
        {
            leftPlugs[i].Initialize(leftPool[i].color, leftPool[i].material, this);
        }

        // Apply shuffled colors to the right sockets
        for (int i = 0; i < rightSockets.Length; i++)
        {
            rightSockets[i].Initialize(rightPool[i].color, rightPool[i].material);
        }
    }

    // Standard Fisher-Yates shuffle
    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[randomIndex];
            list[randomIndex] = temp;
        }
    }

    public void CheckAllWires()
    {
        if (isSolved) return;

        foreach (WirePlug plug in leftPlugs)
        {
            if (!plug.isConnected) return;
        }

        // Hide Beacon when complete
        beacon.SetActive(false);

        isSolved = true;
        OilRigTaskManager.Instance.CompleteTask(OilRigTaskManager.PuzzleType.ElectricalRepair);
        onPuzzleSolved?.Invoke();
    }
}
