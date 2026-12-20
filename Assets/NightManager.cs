using UnityEngine;

public static class NightManager
{
    private const string NightKey = "Night";

    private static bool loaded = false;
    private static int current = 1;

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
        current = forceNight > 0 ? forceNight : Mathf.Max(1, PlayerPrefs.GetInt(NightKey, 1));
        loaded = true;
    }

    public static void CompleteNight()
    {
        PlayerPrefs.SetInt(NightKey, CurrentNight + 1);
        PlayerPrefs.Save();
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(NightKey);
        current = 1;
        loaded = true;
    }
}