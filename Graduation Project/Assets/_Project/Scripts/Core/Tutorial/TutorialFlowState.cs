namespace RetroFPS.Tutorial
{
    /// <summary>Proving Grounds rooms in traversal order.</summary>
    public enum TutorialRoom
    {
        /// <summary>Room 1: Movement, Slide, Dash and JumpPad.</summary>
        Movement = 0,
        /// <summary>Room 2: Repeater Arbalest and Impaler Super-Detonation.</summary>
        Arbalest = 1,
        /// <summary>Room 3: Executioner Blade Lunge, Meteor Slam combo and Ember Seal.</summary>
        Blade = 2,
        /// <summary>Room 4: Gothic Shotgun and Meat Hook gap combat.</summary>
        Shotgun = 3,
        /// <summary>Room 5: Counter-Verdict Parry and Health Orbs.</summary>
        Parry = 4,
        /// <summary>Room 6: Free Practice Sanctum and Tower Portal.</summary>
        Sanctum = 5
    }

    /// <summary>Bit positions for completed tutorial objectives.</summary>
    public enum TutorialStep
    {
        /// <summary>Slide under the low archway.</summary>
        Slide = 0,
        /// <summary>Dash across the chasm.</summary>
        Dash = 1,
        /// <summary>Launch via the Room 1 JumpPad.</summary>
        JumpPad = 2,
        /// <summary>Super-detonate an Arbalest Ember Stake.</summary>
        ArbalestSuperDetonate = 3,
        /// <summary>Execute a Blade Lunge against enemies.</summary>
        BladeLunge = 4,
        /// <summary>Land an aerial Meteor Slam.</summary>
        BladeMeteorSlam = 5,
        /// <summary>Shatter the cracked Ember Seal with Blade alt-fire.</summary>
        BladeBreakSeal = 6,
        /// <summary>Latch a Shotgun Meat Hook onto an enemy or anchor.</summary>
        ShotgunHook = 7,
        /// <summary>Clear the Parry chamber.</summary>
        ParryVictory = 8,
        /// <summary>Enter the Tower portal.</summary>
        EnterTowerPortal = 9
    }

    /// <summary>Tracks progress for one visit to the 6-room Proving Grounds.</summary>
    public sealed class TutorialFlowState
    {
        /// <summary>Practice kills/waves required to bypass a technique gate without softlocking.</summary>
        public const int ParryBypassKillThreshold = 2;

        /// <summary>Room currently occupied.</summary>
        public TutorialRoom CurrentRoom { get; private set; }
        /// <summary>Completed objective bits.</summary>
        public int CompletedStepsMask { get; private set; }
        /// <summary>Successful parries during this visit.</summary>
        public int ParrySuccessCount { get; private set; }
        /// <summary>Practice kills before a successful parry.</summary>
        public int ParryRoomNonParryKills { get; private set; }
        /// <summary>Arbalest room wave clears completed without a super-detonation.</summary>
        public int ArbalestNonSuperClears { get; private set; }
        /// <summary>Shotgun room wave clears completed without using Meat Hook.</summary>
        public int ShotgunNonHookClears { get; private set; }
        /// <summary>Whether Room 2 (Arbalest gallery) exit gate is unlocked.</summary>
        public bool IsArbalestRoomCleared { get; private set; }
        /// <summary>Whether both Blade combat techniques (Lunge + Meteor Slam) are completed.</summary>
        public bool IsBladeCombosDone => IsStepDone(TutorialStep.BladeLunge) && IsStepDone(TutorialStep.BladeMeteorSlam);
        /// <summary>Whether Room 4 (Shotgun &amp; Meat Hook bridge) exit gate is unlocked.</summary>
        public bool IsShotgunRoomCleared { get; private set; }
        /// <summary>Whether practice kills qualify for the parry bypass.</summary>
        public bool IsParryBypassUnlocked => ParryRoomNonParryKills >= ParryBypassKillThreshold;
        /// <summary>Whether the parry room exit is open.</summary>
        public bool IsParryRoomCleared => IsStepDone(TutorialStep.ParryVictory);
        /// <summary>Compatibility alias for <see cref="IsParryRoomCleared"/>.</summary>
        public bool IsRoom3Cleared => IsParryRoomCleared;
        /// <summary>Whether the player entered the Tower portal.</summary>
        public bool IsTutorialFinished => IsStepDone(TutorialStep.EnterTowerPortal);

        /// <summary>Updates the active room and reports a change.</summary>
        public bool EnterRoom(TutorialRoom room)
        {
            if ((uint)room > (uint)TutorialRoom.Sanctum || room == CurrentRoom) return false;
            CurrentRoom = room;
            return true;
        }

        /// <summary>Records a valid objective once.</summary>
        public bool MarkStep(TutorialStep step)
        {
            if ((uint)step > (uint)TutorialStep.EnterTowerPortal || IsStepDone(step)) return false;
            CompletedStepsMask |= 1 << (int)step;
            return true;
        }

        /// <summary>Checks a valid objective's completion bit.</summary>
        public bool IsStepDone(TutorialStep step) =>
            (uint)step <= (uint)TutorialStep.EnterTowerPortal && (CompletedStepsMask & (1 << (int)step)) != 0;

        /// <summary>Evaluates clearing an Arbalest room wave; returns false when one retry wave is needed.</summary>
        public bool RecordArbalestWaveClear(bool superDetonatedThisWave)
        {
            if (IsArbalestRoomCleared) return true;
            if (!superDetonatedThisWave && !IsStepDone(TutorialStep.ArbalestSuperDetonate))
            {
                ArbalestNonSuperClears++;
                if (ArbalestNonSuperClears < ParryBypassKillThreshold) return false;
            }
            MarkStep(TutorialStep.ArbalestSuperDetonate);
            IsArbalestRoomCleared = true;
            return true;
        }

        /// <summary>Evaluates clearing a Shotgun room wave; returns false when one retry wave is needed.</summary>
        public bool RecordShotgunWaveClear(bool hookedThisWave)
        {
            if (IsShotgunRoomCleared) return true;
            if (!hookedThisWave && !IsStepDone(TutorialStep.ShotgunHook))
            {
                ShotgunNonHookClears++;
                if (ShotgunNonHookClears < ParryBypassKillThreshold) return false;
            }
            MarkStep(TutorialStep.ShotgunHook);
            IsShotgunRoomCleared = true;
            return true;
        }

        /// <summary>Records a successful parry before the practice kill.</summary>
        public void RecordParrySuccess() => ParrySuccessCount++;

        /// <summary>Returns false only when another practice enemy is needed.</summary>
        public bool RecordParryRoomKill(bool parriedThisEncounter)
        {
            if (!parriedThisEncounter && ParrySuccessCount == 0)
            {
                ParryRoomNonParryKills++;
                if (!IsParryBypassUnlocked) return false;
            }
            MarkStep(TutorialStep.ParryVictory);
            return true;
        }

        /// <summary>Starts a fresh visit in the movement room.</summary>
        public void Reset()
        {
            CurrentRoom = TutorialRoom.Movement;
            CompletedStepsMask = 0;
            ParrySuccessCount = 0;
            ParryRoomNonParryKills = 0;
            ArbalestNonSuperClears = 0;
            ShotgunNonHookClears = 0;
            IsArbalestRoomCleared = false;
            IsShotgunRoomCleared = false;
        }
    }
}
