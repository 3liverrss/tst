using UnityEngine;

[System.Serializable]
public class RosterEntry
{
    public string label;
    public GameObject target;
    public int firstNight = 1;
    public int lastNight = 0;
}

public class NightRoster : MonoBehaviour
{
    public RosterEntry[] entries;

    void Start()
    {
        int night = NightManager.CurrentNight;

        foreach (RosterEntry entry in entries)
        {
            if (entry.target == null)
                continue;

            bool active = night >= entry.firstNight && (entry.lastNight <= 0 || night <= entry.lastNight);

            entry.target.SetActive(active);
        }
    }
}