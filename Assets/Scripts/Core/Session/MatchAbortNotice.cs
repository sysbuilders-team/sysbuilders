namespace Core.Session
{
    /// <summary>
    /// Carrega o motivo do aborto entre a GameScene (onde a partida termina) e a
    /// MenuScene (onde o aviso é exibido). Um único valor pendente, consumido uma vez.
    /// </summary>
    public static class MatchAbortNotice
    {
        private static string _reason;

        public static bool HasPending => !string.IsNullOrWhiteSpace(_reason);

        public static void Set(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason)) return;
            _reason = reason;
        }

        public static string Consume()
        {
            string reason = _reason;
            _reason = null;
            return reason;
        }
    }
}
