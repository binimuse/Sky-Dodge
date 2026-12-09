using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Three active missions (small goals) that give coins when completed.
/// A finished mission is replaced by a new, slightly harder one. Everything is saved in PlayerPrefs.
/// </summary>
public class Missions
{
    public enum Type
    {
        CoinsInRun,       // collect N coins in one run
        CloseCallsInRun,  // N close calls in one run
        SurviveSeconds,   // survive N seconds in one run
        PowerUpsTotal,    // pick up N power-ups (any runs)
        GamesPlayed,      // play N games
        CoinsTotal,       // collect N coins (any runs)
        ShieldSaves,      // get saved by a shield N times
    }

    public class Mission
    {
        public Type type;
        public int target;
        public int progress;
        public int reward;

        public bool IsPerRun => type == Type.CoinsInRun || type == Type.CloseCallsInRun || type == Type.SurviveSeconds;
        public float Fraction => Mathf.Clamp01(progress / (float)target);

        public string Description
        {
            get
            {
                switch (type)
                {
                    case Type.CoinsInRun: return Loc.T("m_coins_run", target);
                    case Type.CloseCallsInRun: return Loc.T("m_close_run", target);
                    case Type.SurviveSeconds: return Loc.T("m_survive", target);
                    case Type.PowerUpsTotal: return Loc.T("m_powerups", target);
                    case Type.GamesPlayed: return Loc.T("m_games", target);
                    case Type.CoinsTotal: return Loc.T("m_coins_total", target);
                    default: return Loc.T("m_shield", target);
                }
            }
        }
    }

    public const int Count = 3;
    public readonly Mission[] active = new Mission[Count];

    /// Called when a mission is completed: (mission, reward coins).
    public event Action<Mission> Completed;

    int completedTotal; // used to make new missions harder

    public Missions()
    {
        completedTotal = PlayerPrefs.GetInt("m_completed", 0);
        for (int i = 0; i < Count; i++)
        {
            if (PlayerPrefs.HasKey("m" + i + "_type"))
            {
                active[i] = new Mission
                {
                    type = (Type)PlayerPrefs.GetInt("m" + i + "_type"),
                    target = PlayerPrefs.GetInt("m" + i + "_target"),
                    progress = PlayerPrefs.GetInt("m" + i + "_progress"),
                    reward = PlayerPrefs.GetInt("m" + i + "_reward"),
                };
                if (active[i].target <= 0) active[i] = NewMission(); // damaged save: start fresh
            }
            else
            {
                active[i] = NewMission();
            }
        }
        SaveAll();
    }

    /// Add to a mission's progress (e.g. +1 coin).
    public void Add(Type type, int amount = 1)
    {
        for (int i = 0; i < Count; i++)
            if (active[i].type == type) SetProgress(i, active[i].progress + amount);
    }

    /// Raise progress to a value if it's higher (e.g. seconds survived).
    public void ReportMax(Type type, int value)
    {
        for (int i = 0; i < Count; i++)
            if (active[i].type == type && value > active[i].progress) SetProgress(i, value);
    }

    /// New run started: "in one run" missions start again from 0.
    public void ResetRunMissions()
    {
        for (int i = 0; i < Count; i++)
            if (active[i].IsPerRun) SetProgress(i, 0);
    }

    void SetProgress(int i, int value)
    {
        var m = active[i];
        m.progress = Mathf.Min(value, m.target);
        if (m.progress >= m.target)
        {
            completedTotal++;
            PlayerPrefs.SetInt("m_completed", completedTotal);
            Completed?.Invoke(m);
            active[i] = NewMission(); // replace with a fresh, harder one
            Save(i);
            return;
        }
        PlayerPrefs.SetInt("m" + i + "_progress", m.progress);
    }

    Mission NewMission()
    {
        // Pick a type that isn't already active
        Type type;
        int guard = 0;
        do { type = (Type)Random.Range(0, Enum.GetValues(typeof(Type)).Length); }
        while (IsActive(type) && guard++ < 50);

        int tier = completedTotal / 3; // every 3 completed missions, new ones get harder
        int target;
        switch (type)
        {
            case Type.CoinsInRun: target = Mathf.Min(5 + tier * 4, 40); break;
            case Type.CloseCallsInRun: target = Mathf.Min(3 + tier * 2, 25); break;
            case Type.SurviveSeconds: target = Mathf.Min(20 + tier * 10, 150); break;
            case Type.PowerUpsTotal: target = Mathf.Min(2 + tier * 2, 30); break;
            case Type.GamesPlayed: target = Mathf.Min(3 + tier * 2, 25); break;
            case Type.CoinsTotal: target = Mathf.Min(25 + tier * 25, 500); break;
            default: target = Mathf.Min(1 + tier, 10); break;
        }

        return new Mission { type = type, target = target, progress = 0, reward = Mathf.Min(20 + tier * 10, 120) };
    }

    bool IsActive(Type type)
    {
        for (int i = 0; i < Count; i++)
            if (active[i] != null && active[i].type == type) return true;
        return false;
    }

    void Save(int i)
    {
        var m = active[i];
        PlayerPrefs.SetInt("m" + i + "_type", (int)m.type);
        PlayerPrefs.SetInt("m" + i + "_target", m.target);
        PlayerPrefs.SetInt("m" + i + "_progress", m.progress);
        PlayerPrefs.SetInt("m" + i + "_reward", m.reward);
    }

    void SaveAll()
    {
        for (int i = 0; i < Count; i++) Save(i);
        PlayerPrefs.Save();
    }
}
