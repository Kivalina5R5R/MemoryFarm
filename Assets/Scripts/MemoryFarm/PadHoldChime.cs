using System;
using UnityEngine;

namespace Deepspace
{
    // The sound of a player pad filling up: Bounty Hunter's marimba climb (pad_load, already in G major like the music),
    // started at the point the ring has reached, so the notes climb with the ring. Stepping off fades it out; a ring that
    // fills hands over to the PadDone hit (the climb's top note), which fades whatever is left of the climb.
    // All players share one climb, led by the fullest hold. When one player's pick lands while others are still holding,
    // the climb waits for the pick note to ring out, then picks up again where the next fullest ring is.
    public sealed class PadHoldChime
    {
        // The climb in pad_load is played for a fill this long, the same as PlayerPadSelect.HoldSeconds. Its notes are
        // timed so the next one would land at exactly 2 s; the file stops just before, and the PadDone hit (that note, G)
        // takes its place, so the pick sounds as the climb's last step.
        const float ClimbSeconds = 2f;
        // A hold that drops back from past this point was a finished pick, not a step off.
        const float FinishedProgress = .9f;
        // How long the climb stays quiet after a pick, so the pick note is heard on its own.
        const float AfterPickQuietSeconds = .45f;

        readonly MemoryFarmSfx sfx;
        readonly Func<float> holdProgress;
        float lastProgress;
        float quietUntil;
        bool climbing;

        // sfx plays the climb; holdProgress reads the furthest hold, 0..1 (PlayerPadSelect.HoldProgress).
        public PadHoldChime(MemoryFarmSfx sfx, Func<float> holdProgress)
        {
            this.sfx = sfx;
            this.holdProgress = holdProgress;
        }

        // True while the climb (or the pick note after it) is sounding; a new step note then stays quiet.
        public bool Busy => climbing || Time.unscaledTime < quietUntil;

        // Call every frame while the pads are up.
        public void Update()
        {
            float progress = holdProgress();
            bool filling = progress > lastProgress && progress < 1f;
            bool droppedBack = progress < lastProgress;
            bool finished = droppedBack && lastProgress > FinishedProgress;
            lastProgress = progress;
            if (sfx == null) return;

            if (filling && !climbing)
            {
                if (Time.unscaledTime < quietUntil) return;
                sfx.Play(MemoryFarmSound.PadLoad, startAt: progress * ClimbSeconds);
                climbing = true;
                return;
            }

            if (!climbing || !droppedBack) return;
            climbing = false;
            if (finished) quietUntil = Time.unscaledTime + AfterPickQuietSeconds;
            else sfx.FadeOut(MemoryFarmSound.PadLoad);
        }
    }
}
