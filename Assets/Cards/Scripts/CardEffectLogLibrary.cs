using System.Collections.Generic;

public static class CardEffectLogLibrary
{
    public static readonly Dictionary<string, string> LogDescriptions = new()
{
    // 🛡️ Defense Cards
    { "AntimalwareCard_1x", "{actor} installed 1 antivirus defense charge." },
    { "AntimalwareCard_2x", "{actor} installed 2 antivirus defense charges." },
    { "AntimalwareCard_3x", "{actor} installed 3 antivirus defense charges." },
    { "BaselineRestoreCard", "{actor} restored a downed device to partial health." },
    { "BotDetectionCard", "{actor} activated bot detection to block traffic floods." },
    { "EncryptionCard", "{actor} secured wireless traffic with encryption." },
    { "FirewallCard", "{actor} deployed a firewall to block incoming threats." },
    { "ForensicsConsoleCard", "{actor} analyzed recent actions on a device or player." },
    { "PasswordPolicyCard", "{actor} enforced a password policy to stop phishing." },
    { "PatchingCard", "{actor} patched vulnerabilities and extended defenses." },
    { "PenetrationTestCard", "{actor} pinged the area to reveal the nearest weak point." },


    // 🦠 Threat Cards
    { "AdwareFloodCard", "{actor} flooded the defender's hand with fake ads." },
    { "DDoSCard", "{actor} overloaded the device with fake traffic." },
    { "LogicBombCard", "{actor} set a timed explosive virus." },
    { "ManInTheMiddleCard", "{actor} intercepted and neutralized wireless defenses." },
    { "Ransomware", "{actor} deployed ransomware, locking out access to the device." },
    { "WirelessSniffingCard", "{actor} scanned the area for defended devices." },
    { "WormCard_Success", "{actor} began virus spread to nearby devices." },
    { "WormCard_Blocked", "{actor} was blocked by antivirus defenses." },
    { "ZeroDayCard", "{actor} bypassed defenses briefly." },


    // 🕵️‍♂️ Trojan impersonation pool (fake logs)
    { "FakeWorm", "{actor} began virus spread to nearby devices." },
    { "FakeRansom", "{actor} locked the device demanding ransom." },
    { "FakeLogicBomb", "{actor} detonated a destructive payload." },
    { "FakePhishing", "{actor} stole access credentials." },
    { "TrojanBlocked", "{actor} was blocked by antivirus defenses." },

    // Patching effect logs
    { "PatchingBotDetectionTimer", "{actor} extended a device's bot detection timer by 30 seconds." },
    { "PatchingLogicBombTimer", "{actor} extended a device's logic bomb detonation timer by 60 seconds." },
    { "PatchingHeal", "{actor} applied a healing patch." },
    { "PatchingDefense", "{actor} replenished antivirus defense charges." },

};


    public static string GetRandomDeceptionLog()
    {
        List<string> fakeKeys = new()
        {
            "FakeWorm",
            "FakeRansom",
            "FakeLogicBomb",
            "FakePhishing"
        };

        string key = fakeKeys[UnityEngine.Random.Range(0, fakeKeys.Count)];
        return LogDescriptions.TryGetValue(key, out string result) ? result : "caused unknown damage.";
    }


    public static string GetBlockedDeceptionLog(string actorName)
    {
        List<string> blockedKeys = new()
    {
        "TrojanBlocked"
    };

        string key = blockedKeys[UnityEngine.Random.Range(0, blockedKeys.Count)];
        if (LogDescriptions.TryGetValue(key, out string template))
        {
            return template.Replace("{actor}", actorName);
        }

        return $"{actorName} attempted a blocked attack.";
    }




    public static string GetLogDescription(string cardKey, string overrideName = null)
    {
        if (LogDescriptions.TryGetValue(cardKey, out string result))
        {
            if (!string.IsNullOrEmpty(overrideName))
                return result.Replace("{actor}", overrideName);
            else
                return result.Replace("{actor}", "Unknown");
        }

        return !string.IsNullOrEmpty(overrideName)
            ? $"{overrideName} used {cardKey}."
            : $"Unknown used {cardKey}.";
    }
}