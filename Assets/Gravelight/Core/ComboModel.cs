using System;

namespace Gravelight.Core
{
    /// <summary>
    /// Tracks which step of a melee combo comes next. Attacks started within
    /// ComboWindow seconds of the previous attack's end continue the chain;
    /// a later attack, or one after the final step, starts again at step 0.
    /// </summary>
    public sealed class ComboModel
    {
        private readonly int _stepCount;
        private readonly float _comboWindow;
        private int _nextStep;
        private float _lastEndTime = float.NegativeInfinity;

        /// <summary>Creates a combo of <paramref name="stepCount"/> steps.</summary>
        public ComboModel(int stepCount, float comboWindow)
        {
            if (stepCount < 1) throw new ArgumentOutOfRangeException(nameof(stepCount), "A combo needs at least one step.");
            _stepCount = stepCount;
            _comboWindow = Math.Max(0f, comboWindow);
        }

        /// <summary>Number of steps in the chain.</summary>
        public int StepCount => _stepCount;

        /// <summary>The step the next attack would use at time <paramref name="now"/>, without starting it.</summary>
        public int PeekStep(float now) => now - _lastEndTime > _comboWindow ? 0 : _nextStep;

        /// <summary>Starts an attack at time <paramref name="now"/> and returns its step index.</summary>
        public int BeginAttack(float now)
        {
            int step = PeekStep(now);
            _nextStep = (step + 1) % _stepCount;
            return step;
        }

        /// <summary>Records when the current attack's recovery ended (opens the combo window).</summary>
        public void EndAttack(float now) => _lastEndTime = now;

        /// <summary>Breaks the chain (staggered, cancelled): the next attack is step 0.</summary>
        public void Reset()
        {
            _nextStep = 0;
            _lastEndTime = float.NegativeInfinity;
        }
    }
}
