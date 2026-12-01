using System;

namespace Core.Session
{
    // Interface responsavel pelo fluxo de estado de turno
    public interface ITurnContext
    {
        int CurrentTurn { get; }
        int MaxTurns { get; }
        TurnPhase CurrentPhase { get; }
        int ReadyPlayersCount { get;}
        int RequiredPlayers { get; }

        /// <summary>Permite que a UI sincronize o estado do jogador local quando
        /// o ready é marcado fora do botão (ex.: timeout do timer).</summary>
        bool IsPlayerReady(PlayerSlot slot);

        event Action<TurnPhase> OnPhaseChange;
        event Action<int, int> OnReadyPlayersChanged;
    }
}