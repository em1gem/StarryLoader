using HarmonyLib;
using StarryLoader.Internal;

namespace StarryLoader.Host;

/// <summary>Keeps scores from modded games off the public leaderboards.</summary>
internal static class Leaderboards
{
    /// <returns>False if scores could still be sent.</returns>
    public static bool Block()
    {
        var harmony = new Harmony("StarryLoader.Leaderboards");
        var refuse = new HarmonyMethod(typeof(Leaderboards), nameof(Refuse));
        try
        {
            // The game's own function, and the two in Google's library that every score has to go through.
            var game = Type.GetType("AchievementsController, Assembly-CSharp", throwOnError: true)!;
            harmony.Patch(AccessTools.DeclaredMethod(game, "ReportLeaderboardScore"), refuse);
            var google = Type.GetType("GooglePlayGames.Android.AndroidClient, Google.Play.Games", throwOnError: true)!;
            var submit = AccessTools.GetDeclaredMethods(google).FindAll(method => method.Name == "SubmitScore");
            if (submit.Count == 0)
            {
                throw new MissingMethodException(google.FullName, "SubmitScore");
            }
            submit.ForEach(method => harmony.Patch(method, refuse));
            StarryLogger.Write(LogLevel.Info, "StarryLoader", "online scores are blocked");
            return true;
        }
        catch (Exception e)
        {
            StarryLogger.Write(LogLevel.Error, "StarryLoader", $"Online scores could not be blocked: {e}");
            return false;
        }
    }

    private static bool Refuse()
    {
        StarryLogger.Write(LogLevel.Info, "StarryLoader", "a score was not sent, because this copy is modded");
        return false;
    }
}
