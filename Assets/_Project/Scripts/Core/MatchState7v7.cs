using System;
using System.Collections.Generic;

namespace IronReliquary.Core
{
    public sealed class MatchParticipant
    {
        public int SlotIndex { get; }
        public TeamId Team { get; }
        public bool IsPlayer { get; }
        public string Callsign { get; set; }
        public MechArchetypeId Archetype { get; set; }
        public bool IsAlive { get; set; }
        public float RespawnTimer { get; set; }
        public int Kills { get; set; }
        public int Deaths { get; set; }

        public MatchParticipant(int slotIndex, TeamId team, bool isPlayer, string callsign, MechArchetypeId archetype)
        {
            SlotIndex = slotIndex;
            Team = team;
            IsPlayer = isPlayer;
            Callsign = callsign;
            Archetype = archetype;
            IsAlive = true;
            RespawnTimer = 0f;
        }
    }

    public sealed class ReactorBeaconState
    {
        public int Index { get; }
        public string Label { get; }
        public BeaconOwner Owner { get; private set; } = BeaconOwner.Neutral;
        /// <summary>
        /// Capture progress from -1 (Red) through 0 (Neutral) to +1 (Blue).
        /// </summary>
        public float CaptureProgress { get; private set; }

        public ReactorBeaconState(int index, string label)
        {
            Index = index;
            Label = label;
        }

        public void Reset()
        {
            Owner = BeaconOwner.Neutral;
            CaptureProgress = 0f;
        }

        public void TickCapture(int blueCount, int redCount, float dt, float captureRatePerUnit = 0.22f)
        {
            if (dt <= 0f || blueCount == redCount)
                return;

            int delta = blueCount - redCount;
            int clampedDelta = Math.Max(-3, Math.Min(3, delta));
            CaptureProgress = Math.Max(-1f, Math.Min(1f, CaptureProgress + (clampedDelta * captureRatePerUnit * dt)));

            if (CaptureProgress >= 1f)
            {
                Owner = BeaconOwner.Blue;
            }
            else if (CaptureProgress <= -1f)
            {
                Owner = BeaconOwner.Red;
            }
            else if (Owner == BeaconOwner.Blue && CaptureProgress <= 0f)
            {
                Owner = BeaconOwner.Neutral;
            }
            else if (Owner == BeaconOwner.Red && CaptureProgress >= 0f)
            {
                Owner = BeaconOwner.Neutral;
            }
        }
    }

    public readonly struct KillFeedEntry
    {
        public string KillerName { get; }
        public TeamId KillerTeam { get; }
        public string VictimName { get; }
        public TeamId VictimTeam { get; }
        public string WeaponName { get; }
        public float TimestampSeconds { get; }

        public KillFeedEntry(string killerName, TeamId killerTeam, string victimName, TeamId victimTeam, string weaponName, float timestampSeconds)
        {
            KillerName = killerName;
            KillerTeam = killerTeam;
            VictimName = victimName;
            VictimTeam = victimTeam;
            WeaponName = weaponName;
            TimestampSeconds = timestampSeconds;
        }
    }

    /// <summary>
    /// Full 7v7 Iron Skirmish match state (14 colossi total: Player + 6 AI allies vs 7 AI enemies),
    /// 3 Reactor Control Beacons, respawns, score rules, and killfeed.
    /// </summary>
    public sealed class MatchState7v7
    {
        public const int TeamSize = 7;
        public const int TotalParticipants = TeamSize * 2;
        public const float DefaultMatchDurationSeconds = 360f;
        public const float DefaultScoreToWin = 450f;
        public const int DefaultKillsToWin = 35;
        public const float DefaultRespawnDelaySeconds = 5.0f;
        public const float PointsPerKill = 10f;
        public const float PointsPerBeaconPerSecond = 2.0f;

        private readonly MatchParticipant[] _participants = new MatchParticipant[TotalParticipants];
        private readonly ReactorBeaconState[] _beacons =
        {
            new ReactorBeaconState(0, "ALPHA"),
            new ReactorBeaconState(1, "BRAVO"),
            new ReactorBeaconState(2, "CHARLIE")
        };
        private readonly List<KillFeedEntry> _killFeed = new List<KillFeedEntry>();

        public float MatchTimeElapsed { get; private set; }
        public float MatchDurationSeconds { get; }
        public float ScoreToWin { get; }
        public int KillsToWin { get; }
        public float RespawnDelaySeconds { get; }

        public float BlueScore { get; private set; }
        public float RedScore { get; private set; }
        public int BlueKills { get; private set; }
        public int RedKills { get; private set; }
        public bool IsMatchOver { get; private set; }
        public BeaconOwner Winner { get; private set; } = BeaconOwner.Neutral;

        public IReadOnlyList<MatchParticipant> Participants => _participants;
        public IReadOnlyList<ReactorBeaconState> Beacons => _beacons;
        public IReadOnlyList<KillFeedEntry> KillFeed => _killFeed;

        private static readonly MechArchetypeId[] DefaultBotRoster =
        {
            MechArchetypeId.Paladin,   // slot 0 (Player default, overridden by selection)
            MechArchetypeId.Jackal,    // slot 1
            MechArchetypeId.Jackal,    // slot 2
            MechArchetypeId.Paladin,   // slot 3
            MechArchetypeId.Paladin,   // slot 4
            MechArchetypeId.Cathedral, // slot 5
            MechArchetypeId.Cathedral  // slot 6
        };

        private static readonly string[] BlueNames =
        {
            "COMANDANTE",
            "VANGUARDA-02",
            "FALCÃO-03",
            "ÉGIDE-04",
            "BASTIÃO-05",
            "MARTELO-06",
            "FORJA-07"
        };

        private static readonly string[] RedNames =
        {
            "CARRASCO-01",
            "CHACAL-02",
            "CINZA-03",
            "INQUISIDOR-04",
            "TORMENTA-05",
            "COLOSSO-06",
            "OBSIDIANA-07"
        };

        public MatchState7v7(
            MechArchetypeId playerArchetype = MechArchetypeId.Paladin,
            float matchDurationSeconds = DefaultMatchDurationSeconds,
            float scoreToWin = DefaultScoreToWin,
            int killsToWin = DefaultKillsToWin,
            float respawnDelaySeconds = DefaultRespawnDelaySeconds)
        {
            MatchDurationSeconds = matchDurationSeconds;
            ScoreToWin = scoreToWin;
            KillsToWin = killsToWin;
            RespawnDelaySeconds = respawnDelaySeconds;

            for (int i = 0; i < TeamSize; i++)
            {
                bool isPlayer = i == 0;
                MechArchetypeId blueArchetype = isPlayer ? playerArchetype : DefaultBotRoster[i];
                _participants[i] = new MatchParticipant(i, TeamId.Blue, isPlayer, BlueNames[i], blueArchetype);
                _participants[TeamSize + i] = new MatchParticipant(TeamSize + i, TeamId.Red, false, RedNames[i], DefaultBotRoster[i]);
            }
        }

        public void Reset(MechArchetypeId playerArchetype)
        {
            MatchTimeElapsed = 0f;
            BlueScore = 0f;
            RedScore = 0f;
            BlueKills = 0;
            RedKills = 0;
            IsMatchOver = false;
            Winner = BeaconOwner.Neutral;
            _killFeed.Clear();

            for (int i = 0; i < _beacons.Length; i++)
                _beacons[i].Reset();

            for (int i = 0; i < TotalParticipants; i++)
            {
                MatchParticipant p = _participants[i];
                if (p.IsPlayer)
                    p.Archetype = playerArchetype;
                p.IsAlive = true;
                p.RespawnTimer = 0f;
                p.Kills = 0;
                p.Deaths = 0;
            }
        }

        public int CountAlive(TeamId team)
        {
            int count = 0;
            for (int i = 0; i < _participants.Length; i++)
            {
                if (_participants[i].Team == team && _participants[i].IsAlive)
                    count++;
            }
            return count;
        }

        public float RemainingTimeSeconds => Math.Max(0f, MatchDurationSeconds - MatchTimeElapsed);

        public void RecordDestruction(int killerSlot, int victimSlot, string weaponName)
        {
            if (IsMatchOver)
                return;
            if (victimSlot < 0 || victimSlot >= _participants.Length)
                return;

            MatchParticipant victim = _participants[victimSlot];
            if (!victim.IsAlive)
                return;

            victim.IsAlive = false;
            victim.Deaths++;
            victim.RespawnTimer = RespawnDelaySeconds;

            string killerName = "AMBIENTE";
            TeamId killerTeam = victim.Team == TeamId.Blue ? TeamId.Red : TeamId.Blue;

            if (killerSlot >= 0 && killerSlot < _participants.Length && killerSlot != victimSlot)
            {
                MatchParticipant killer = _participants[killerSlot];
                killerName = killer.Callsign;
                killerTeam = killer.Team;

                if (killer.Team != victim.Team)
                {
                    killer.Kills++;
                    if (killer.Team == TeamId.Blue)
                    {
                        BlueKills++;
                        BlueScore += PointsPerKill;
                    }
                    else
                    {
                        RedKills++;
                        RedScore += PointsPerKill;
                    }
                }
            }

            _killFeed.Add(new KillFeedEntry(killerName, killerTeam, victim.Callsign, victim.Team, weaponName ?? "Canhão", MatchTimeElapsed));
            if (_killFeed.Count > 8)
                _killFeed.RemoveAt(0);

            EvaluateWinCondition();
        }

        /// <summary>
        /// Advances match clock, beacon score income, and respawn timers.
        /// Appends any slot indices ready to respawn into readyToRespawnSlots.
        /// </summary>
        public void Tick(float dt, List<int> readyToRespawnSlots = null)
        {
            if (dt <= 0f || IsMatchOver)
                return;

            MatchTimeElapsed += dt;

            for (int i = 0; i < _beacons.Length; i++)
            {
                if (_beacons[i].Owner == BeaconOwner.Blue)
                    BlueScore += PointsPerBeaconPerSecond * dt;
                else if (_beacons[i].Owner == BeaconOwner.Red)
                    RedScore += PointsPerBeaconPerSecond * dt;
            }

            for (int i = 0; i < _participants.Length; i++)
            {
                MatchParticipant p = _participants[i];
                if (!p.IsAlive)
                {
                    p.RespawnTimer -= dt;
                    if (p.RespawnTimer <= 0f)
                    {
                        p.RespawnTimer = 0f;
                        p.IsAlive = true;
                        readyToRespawnSlots?.Add(p.SlotIndex);
                    }
                }
            }

            EvaluateWinCondition();
        }

        private void EvaluateWinCondition()
        {
            if (BlueScore >= ScoreToWin || BlueKills >= KillsToWin)
            {
                IsMatchOver = true;
                Winner = BeaconOwner.Blue;
                return;
            }

            if (RedScore >= ScoreToWin || RedKills >= KillsToWin)
            {
                IsMatchOver = true;
                Winner = BeaconOwner.Red;
                return;
            }

            if (MatchTimeElapsed >= MatchDurationSeconds)
            {
                IsMatchOver = true;
                if (BlueScore > RedScore + 0.01f)
                    Winner = BeaconOwner.Blue;
                else if (RedScore > BlueScore + 0.01f)
                    Winner = BeaconOwner.Red;
                else if (BlueKills > RedKills)
                    Winner = BeaconOwner.Blue;
                else if (RedKills > BlueKills)
                    Winner = BeaconOwner.Red;
                else
                    Winner = BeaconOwner.Neutral;
            }
        }
    }
}
