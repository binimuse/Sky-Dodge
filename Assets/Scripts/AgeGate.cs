using System;
using UnityEngine;

/// <summary>
/// Neutral age question ("What year were you born?") asked once, on first launch.
/// Google Play's Families policy needs this because Sky Dodge targets children AND older players:
/// - Children (or anyone who hasn't answered) get child-safe ads only: no advertising ID,
///   no personalised ads, only Google's "Families Self-Certified" ad networks.
/// - Children don't use Google Play Games sign-in (online TOP SCORES), so no account data is collected.
/// The answer is saved on the device only.
/// </summary>
public static class AgeGate
{
    const string Key = "birth_year";
    const int AdultAge = 13;

    public static bool Answered => PlayerPrefs.HasKey(Key);

    public static int BirthYear => PlayerPrefs.GetInt(Key, DateTime.Now.Year);

    /// True for children under 13 and for anyone who hasn't answered yet (the safe default).
    /// Only the birth year is known, so someone who could still be 12 counts as a child.
    public static bool IsChild => !Answered || DateTime.Now.Year - BirthYear <= AdultAge;

    public static void Save(int year)
    {
        PlayerPrefs.SetInt(Key, year);
        PlayerPrefs.Save();
    }
}
