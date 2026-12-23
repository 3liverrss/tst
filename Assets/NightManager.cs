using UnityEngine;

public static class NightManager
{
    private const string NightKey = "Night";

    private static bool loaded = false;
    private static int current = 1;
    private static int selectedNight;

    public static int CurrentNight
    {
        get
        {
            if (!loaded)
                Load(0);

            return current;
        }
    }

    public static float Difficulty
    {
        get { return 1f + (CurrentNight - 1) * 0.15f; }
    }

    public static void Load(int forceNight)
    {
        int nightOverride = forceNight > 0 ? forceNight : selectedNight;
        current = nightOverride > 0 ? nightOverride : Mathf.Max(1, PlayerPrefs.GetInt(NightKey, 1));
        loaded = true;
    }

    public static void SelectNight(int night)
    {
        if (night < 1)
            throw new System.ArgumentOutOfRangeException(nameof(night));

        selectedNight = night;
    }

    public static void ClearSelection()
    {
        selectedNight = 0;
    }

    public static void CompleteNight()
    {
        if (selectedNight > 0)
        {
            // Direct menu launches progress within the session without changing the saved campaign.
            selectedNight = CurrentNight + 1;
            return;
        }

        PlayerPrefs.SetInt(NightKey, CurrentNight + 1);
        PlayerPrefs.Save();
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(NightKey);
        selectedNight = 0;
        current = 1;
        loaded = true;
    }
}
