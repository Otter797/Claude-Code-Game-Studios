using System;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// Runs one loot minigame at a time on the shared panel: reads input, ticks the game, and ends
    /// when it is solved, failed or left. The world keeps running; the owner closes it when the
    /// player is hit. One that is played on the thing itself may still show its end once it is decided (see <see cref="IWorldGame"/>).
    /// </summary>
    public sealed class LootMinigameHost : MonoBehaviour
    {
        private MinigameView _view;
        private IMinigameInput _input = new MouseMinigameInput();
        private ILootGame _game;
        private LootContext _ctx;
        private Action<PuzzleState> _onEnd;
        private int _startFrame;

        /// <summary>True while a minigame is open.</summary>
        public bool IsActive => _game != null;
        /// <summary>The open minigame, or null.</summary>
        public ILootGame Game => _game;

        /// <summary>Builds the panel under <paramref name="root"/>.</summary>
        public void Configure(RectTransform root)
        {
            _view = new MinigameView(root);
            _view.SoundRequested += sound => SoundRequested?.Invoke(sound);
        }

        /// <summary>Raised when the open minigame asks for a sound.</summary>
        public event Action<MinigameSound> SoundRequested;

        /// <summary>Replaces the input source (tour, tests).</summary>
        public void SetInput(IMinigameInput input) => _input = input ?? new MouseMinigameInput();

        /// <summary>Opens <paramref name="game"/>; <paramref name="onEnd"/> gets Solved, Failed, or Working (left).</summary>
        public void Begin(ILootGame game, LootContext ctx, Action<PuzzleState> onEnd)
        {
            _game = game;
            _ctx = ctx;
            _onEnd = onEnd;
            _startFrame = Time.frameCount;
            _view.Begin(game.Title, game.Help);
            _view.SetVisible(true);
        }

        /// <summary>Breaks the minigame off (the player walked away or was hit): it counts as left, or as it was decided if its end is still being shown.</summary>
        public void Close() => End(thrown: true);

        private void Update()
        {
            if (_game == null) return;
            float dt = Time.deltaTime;
            MinigameInputFrame input = _input.Read();
            _view.Tick(dt);
            if (input.Cancel && Time.frameCount > _startFrame)
            {
                End(thrown: false);
                return;
            }
            _view.ClearFrame();
            _game.Tick(dt, input, _ctx, _view);
            if (_game != null && _game.State != PuzzleState.Working && !(_game is IWorldGame shown && shown.Lingers)) End(thrown: _game.State == PuzzleState.Failed);
        }

        private void End(bool thrown)
        {
            if (_game == null) return;
            PuzzleState state = _game.State;
            (_game as IWorldGame)?.End(thrown);
            _game = null;
            _view.SetVisible(false);
            Action<PuzzleState> done = _onEnd;
            _onEnd = null;
            done?.Invoke(state);
        }
    }
}
