namespace RetroFPS.Tutorial
{
    public enum TutorialRoom { EntranceAndBlade, Arbalest, ShotgunHook, ArenaAndCards }
    public enum TutorialStep
    {
        Slide, Jump, BladeLunge, BladeMeteorSlam, ArbalestPrimary, ArbalestSuperDetonate,
        ShotgunHook, ShotgunBlast, Parry, WaveOne, WaveTwo, Cards, EnterTowerPortal
    }

    /// <summary>The next objective also determines the only room allowed to start.</summary>
    public sealed class TutorialFlowState
    {
        public TutorialStep Next { get; private set; }
        public TutorialRoom CurrentRoom => Next <= TutorialStep.BladeMeteorSlam ? TutorialRoom.EntranceAndBlade :
            Next <= TutorialStep.ArbalestSuperDetonate ? TutorialRoom.Arbalest :
            Next <= TutorialStep.ShotgunBlast ? TutorialRoom.ShotgunHook : TutorialRoom.ArenaAndCards;
        public bool IsTutorialFinished => Next > TutorialStep.EnterTowerPortal;
        public int ArbalestNonSuperClears { get; private set; }
        public bool IsStepDone(TutorialStep step) => (uint)step < (uint)Next;

        public bool Complete(TutorialStep step)
        {
            if (IsTutorialFinished || Next != step) return false;
            Next++;
            return true;
        }

        /// <summary>Number of Watchers defeated without reflecting an orb.</summary>
        public int UnparriedKills { get; private set; }

        /// <summary>Allow one retry before opening the arena unconditionally.</summary>
        public bool RecordWatcherKill(bool reflected)
        {
            if (Next != TutorialStep.Parry) return false;
            return (reflected || ++UnparriedKills >= 2) && Complete(Next);
        }

        public bool RecordArbalestWaveClear(bool super)
        {
            if (Next != TutorialStep.ArbalestSuperDetonate) return false;
            if (!super && ++ArbalestNonSuperClears < 2) return false;
            return Complete(Next);
        }
    }
}
