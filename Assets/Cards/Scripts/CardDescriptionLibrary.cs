using System.Collections.Generic;
public static class CardDescriptionsLibrary
{
    public static readonly Dictionary<string, string> Descriptions = new()
    {
        // 🛡️ Defense Cards
        { "BotDetectionCard", "Detects and removes DDoS Attacks. Prevents new DDoS for 30 seconds" },
        { "AntimalwareCard_1x", "Blocks up to 1 Virus type attacks (Worm, Trojan, etc) before expiring" },
        { "AntimalwareCard_2x", "Blocks up to 2 Virus type attacks (Worm, Trojan, etc) before expiring" },
        { "AntimalwareCard_3x", "Blocks up to 3 Virus type attacks (Worm, Trojan, etc) before expiring" },
        { "PatchingCard", "Restore timers or charges on one set defense action OR restores +1HP/10 seconds" },
        { "FirewallCard", "Limits attack capacity on asset to 1 attack concurrently" },
        { "EncryptionCard", "Blocks Wireless Sniffing and Man-in-the-Middle attacks for 30 seconds" },
        { "BaselineRestoreCard", "Can restore disabled devices from 0 health to 50 health" },
        { "ForensicsConsoleCard", "Reveals last 5 actions on an asset or last 2 interactions of a player. Spoofing affects results." },
        { "PasswordPolicyCard", "Player will block 1 spoof attempt." },
        { "NetworkMappingCard", "Reveals all currently infected and undefended assets to all defenders for 10 seconds" },
        { "PenetrationTestCard", "Shows direction of closest undefended device for 10s. Deleted upon use." },

        // 🦠 Threat Cards
        { "WormCard", "Infects computer, spreads to neighbor every 30s. Drains HP unless anti-malware is present." },
        { "TrojanCard", "Disguises a defender's card as a virus. Causes 10 damage when played." },
        { "DDoSCard", "Disables an asset temporarily. Previous debuffs remain active." },
        { "LogicBombCard", "Planted on asset. Deals damage after 60s, scaled to interactions. Countered by anti-malware." },
        { "RansomwareCard", "Locks asset for 45s. Players must discard hand to unlock. Defense paused." },
        { "AdwareFloodCard", "Replaces cards in hand with ads. Must discard 1–3 to use real card." },
        { "ManInTheMiddleCard", "On WAP, blocks defenses for 60s. Countered by Encryption." },
        { "ZeroDayCard", "Bypasses all defenses on one asset for 10s." },
        { "WirelessSniffingCard", "Reveals all undefended assets." },
        { "PhishingCard", "Steals a card and plays an attack using that player’s name." }
    };
}
