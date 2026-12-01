namespace UI
{
    /// <summary>
    /// Saída de partida consumida pelo UI (Sys.UI) e implementada pela camada de rede.
    /// Mantém Sys.UI livre de dependências de Mirror/Network, no mesmo padrão de
    /// ISceneNavigationActions e IMenuNavigationActions.
    /// </summary>
    public interface IMatchAbortActions
    {
        /// <summary>
        /// Solicita o aborto da partida. A camada de rede valida o participante,
        /// avisa todos os clientes e devolve todo mundo ao menu.
        /// </summary>
        void RequestAbortMatch(string reason);
    }
}
