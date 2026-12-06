using System;
using Gravelight.Core;
using UnityEngine;

namespace Gravelight.Loot
{
    /// <summary>
    /// Runs one loot minigame at a time on the shared panel: reads input, ticks the game, and ends
    /// when it is solved, failed or left. The world keeps running; the owner closes it when the
    /// player is hit.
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

        /// <summary>Closes the minigame as left (the player walked away or was hit).</summary>
        public void Close() => End(PuzzleState.Working);

        private void Update()
        {
            if (_game == null) return;
            float dt = Time.deltaTime;
            MinigameInputFrame input = _input.Read();
            _view.Tick(dt);
            if (input.Cancel && Time.frameCount > _startFrame)
            {
                End(PuzzleState.Working);
                return;
            }
            _view.ClearFrame();
            _game.Tick(dt, input, _ctx, _view);
            if (_game != null && _game.State != PuzzleState.Working) End(_game.State);
        }

        private void End(PuzzleState state)
        {
            if (_game == null) return;
            _game = null;
            _view.SetVisible(false);
            Action<PuzzleState> done = _onEnd;
            _onEnd = null;
            done?.Invoke(state);
        }
    }
}
